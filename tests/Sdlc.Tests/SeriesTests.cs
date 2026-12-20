using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Chain;
using Sdlc.Core.Cycles;
using Sdlc.Core.Drafts;
using Sdlc.Core.Git;
using Sdlc.Core.Harvest;
using Sdlc.Core.Leads;
using Sdlc.Core.Reports;
using Sdlc.Core.Runs;
using Sdlc.Core.Series;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Tests;

/// <summary>
/// A series: wave after wave into <c>series/&lt;id&gt;</c>, its record, the one report a run ends on, and a rejected
/// series abandoned in one step.
/// </summary>
[TestClass]
public sealed class SeriesTests
{
    private const string Run = "20261121_0930_15";
    private const string Branch = "series/" + Run;
    private const string First = "20261121_1000_00";
    private const string Second = "20261121_1000_01";
    private const string Third = "20261121_1000_02";
    private static readonly DateTimeOffset _now = new(2026, 11, 21, 9, 30, 15, TimeSpan.Zero);

    [TestMethod]
    public void A_record_reads_back_what_it_wrote_and_an_older_one_without_its_lists_still_reads()
    {
        SeriesRecord record = SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", null), new SeriesItem(SeriesItemKind.Parked, Second, Second)]);

        string json = record.Write();
        StringAssert.Contains(json, "\"ref\": \"totals\"");
        StringAssert.Contains(json, "\"kind\": \"successor\"");
        StringAssert.Contains(json, "\"approval\": \"none\"");
        StringAssert.Contains(json, "\"cycle\": null", "An unresolved item says so rather than leaving the key out.");

        SeriesRecord read = SeriesRecord.Parse(json, "series.json").Value;
        Assert.AreEqual(json, read.Write());
        Assert.AreEqual(1, read.Waves.Single().Number);

        Result<SeriesRecord> old = SeriesRecord.Parse("{ \"id\": \"" + Run + "\", \"limit\": 2, \"wave_size\": 3, \"approval\": \"required\" }", "series.json");
        Assert.IsTrue(old.IsSuccess, string.Join("; ", old.Errors.Select(e => e.Message)));
        Assert.AreEqual(0, old.Value.Waves.Count);
        Assert.AreEqual(ApprovalRequirement.Required, old.Value.Approval);
        Assert.AreEqual(2, old.Value.Buffer, "A record from before the buffer, keys an older release wrote left unread, reads as the default (D-236).");
        StringAssert.Contains(json, "\"buffer\": 2");

        Assert.IsTrue(SeriesRecord.Parse("{ not json", "series.json").IsFailed);
    }

    [TestMethod]
    public void A_slug_lists_only_a_cycle_opened_once_its_wave_was_taken_and_only_while_the_item_names_no_cycle()
    {
        CycleId older = Parse("20261121_0800_00");
        CycleId newer = Parse(Second);
        CycleId other = Parse(Third);
        SeriesRecord unresolved = SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", null)]);

        Assert.IsTrue(unresolved.Lists(newer, "successor:totals"));
        Assert.IsFalse(unresolved.Lists(older, "successor:totals"), "An older start of the same successor is not the one the series ran.");

        SeriesRecord resolved = SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", Second)]);

        Assert.IsTrue(resolved.Lists(newer, "successor:totals"));
        Assert.IsFalse(resolved.Lists(other, "successor:totals"), "Once the item names its cycle, another start of the slug is not listed.");

        // Resolving skips the older start for the one opened once the wave was taken.
        SeriesRecord read = unresolved.Resolved(new Dictionary<string, IReadOnlyList<CycleId>>(StringComparer.Ordinal) { ["totals"] = [older, newer] });
        Assert.AreEqual(Second, read.Waves[0].Items[0].Cycle);
        Assert.IsNull(unresolved.Resolved(new Dictionary<string, IReadOnlyList<CycleId>>(StringComparer.Ordinal) { ["totals"] = [older] }).Waves[0].Items[0].Cycle);
    }

    [TestMethod]
    public void A_wave_recorded_built_reads_back_and_an_older_one_reads_as_open()
    {
        SeriesRecord record = SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", null)])
            .Merged(_now);

        string json = record.Write();
        StringAssert.Contains(json, "\"done\": \"2026-11-21T09:30:15+00:00\"");
        Assert.AreEqual(json, SeriesRecord.Parse(json, "series.json").Value.Write());
        Assert.AreSame(record, record.Merged(_now.AddHours(1)), "A wave already done keeps its time.");

        string older = System.Text.RegularExpressions.Regex.Replace(json, ",\\s*\"done\": \"[^\"]*\"", string.Empty);
        Assert.AreNotEqual(json, older);
        Assert.IsNull(SeriesRecord.Parse(older, "series.json").Value.Waves[0].Done);
    }

    [TestMethod]
    public async Task A_series_list_holds_everything_it_can_reach_forecast_in_dependency_levels_and_is_frozen_once()
    {
        // Three successors ready now, one waiting on one of them, and one waiting on a cycle open outside the series,
        // which can never pass on the series branch (D-231). The waves forecast are the dependency levels (D-236).
        using CycleWorkspace workspace = Solution();
        Opened(workspace, First);
        Opened(workspace, Third);
        SuccessorTests.Write(workspace, "extra", First);
        SuccessorTests.Write(workspace, "notes", First);
        SuccessorTests.Write(workspace, "totals", First);
        SuccessorTests.Write(workspace, "chart", "successor:totals");
        SuccessorTests.Write(workspace, "audit", Third);
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None));
        FakeRepository git = OnSeries();
        git.Files[Branch + ":" + Folder(First) + "verify.md"] = "---\ncycle: " + First + "\noutcome: pass\n---\n\n# v\n";

        SeriesScope.Response frozen = await Freeze(workspace, git);

        CollectionAssert.AreEqual(
            new[] { "successor:extra@1", "successor:notes@1", "successor:totals@1", "successor:chart@2" },
            frozen.Record.Scope!.Select(item => SeriesRecord.KeyOf(item.Kind, item.Ref) + "@" + item.Wave).ToArray(),
            "Ready now in the first; chart once totals merged. No size limit: the list is what the series takes on.");
        Assert.AreEqual(0, frozen.Left, "Nothing reachable is ever left past a limit.");
        Assert.AreEqual(1, frozen.Outside, "audit waits on a cycle the series does not carry.");
        Assert.AreEqual(1, git.Commits.Count, "The list is committed on the series branch.");

        string text = SeriesScope.Render(frozen);
        StringAssert.Contains(text, "Its list: 4 items");
        StringAssert.Contains(text, "  wave 2: successor:chart");
        StringAssert.Contains(text, "1 waits on work this series does not carry");

        SeriesScope.Response again = await Freeze(workspace, git);
        Assert.IsTrue(again.Already, "Frozen once: freezing again leaves it as it was.");
        Assert.AreEqual(1, git.Commits.Count);
    }

    [TestMethod]
    public async Task The_status_shows_the_list_and_each_items_steps_from_its_own_files()
    {
        using CycleWorkspace workspace = Solution();
        Lead(workspace, Third, "totals");
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Successor, "totals", 1), new SeriesScopeItem(SeriesItemKind.Successor, "chart", 2)])
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", null)]));

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(OnSeries()));
        Result<SeriesStatus.Response> status = await gate.Send<SeriesStatus.Query, SeriesStatus.Response>(new SeriesStatus.Query());

        Assert.IsTrue(status.IsSuccess, string.Join("; ", status.Errors.Select(e => e.Message)));
        string text = SeriesStatus.Render(status.Value);
        StringAssert.Contains(text, "1 wave, one running or stopped partway; 1 of the 2 items on its list taken");
        StringAssert.Contains(text, "  wave 1: successor:totals -- taken in wave 1");
        StringAssert.Contains(text, "  wave 2: successor:chart -- not taken yet");
        StringAssert.Contains(text, "successor:totals, cycle " + Third + " -- being planned (intent written; spec next)");
        StringAssert.Contains(text, "not merged yet");

        Assert.AreEqual("nothing written; intent next", SeriesStatus.StepsOf(null));
    }

    [TestMethod]
    public async Task Starting_a_series_refuses_a_buffer_below_one_and_otherwise_opens_its_worktree_and_commits_its_record()
    {
        using CycleWorkspace workspace = Solution();
        FakeRepository git = new() { Branch = "development" };
        git.Refs.Add("origin/development");

        using var gate = Gate.For(workspace.Root, services => services
            .AddSingleton<IRepository>(git)
            .AddSingleton<TimeProvider>(new FakeClock(_now)));

        Result<StartSeries.Response> none = await gate.Send<StartSeries.Command, StartSeries.Response>(new StartSeries.Command(0));

        Assert.IsTrue(none.IsFailed);
        StringAssert.Contains(none.Errors[0].Message, "at least one cycle in progress");
        Assert.AreEqual(0, git.Ran.Count, "Nothing was opened.");

        Result<StartSeries.Response> started = await gate.Send<StartSeries.Command, StartSeries.Response>(new StartSeries.Command());

        Assert.IsTrue(started.IsSuccess, string.Join("; ", started.Errors.Select(e => e.Message)));
        Assert.AreEqual(Branch, started.Value.Branch);
        StringAssert.Contains(git.Ran.Single(ran => ran.Arguments.StartsWith("worktree", StringComparison.Ordinal)).Arguments, "worktree add --no-track -b " + Branch);
        StringAssert.EndsWith(git.Ran.Single(ran => ran.Arguments.StartsWith("worktree", StringComparison.Ordinal)).Arguments, " origin/development");
        StringAssert.Contains(started.Value.Worktree.Replace('\\', '/'), ".series/" + Run);
        Assert.AreEqual(".sdlc/series/" + Run + "/series.json", git.Commits.Single().Single());

        SeriesRecord record = (await SeriesRecord.Read(started.Value.Worktree, Run, CancellationToken.None)).Value;
        Assert.AreEqual(2, record.Buffer, "Given no buffer, each wave has two cycles in progress at once.");
        Assert.AreEqual(ApprovalRequirement.Required, record.Approval, "Read from solution.md, whose default is required.");
        StringAssert.Contains(StartSeries.Render(started.Value), "until nothing on its list can be worked unattended, each wave with at most 2 cycles in progress at once");
        StringAssert.Contains(StartSeries.Render(started.Value), "builds only cycles a person has already approved");

        // The worktree's folder beside the scratch solution, <root>.series, and nothing above it.
        string series = Path.GetDirectoryName(started.Value.Worktree)!;
        Assert.AreEqual(Path.GetFullPath(workspace.Root) + ".series", series);
        Directory.Delete(series, recursive: true);
    }

    [TestMethod]
    public async Task What_runs_left_out_is_ready_again_when_nothing_was_asked_or_a_person_changed_it_since()
    {
        // The life cycle is series, steer or remediate, series: a real series left two cycles taken out and one stopped in
        // planning, and no later series would ever take them, because a started cycle is neither a successor nor parked.
        const string Closing = "20261121_0940_00";
        const string Fourth = "20261121_1000_03";
        const string Fifth = "20261121_1000_04";
        const string Sixth = "20261121_1000_05";
        DateTimeOffset after = _now.AddHours(1);

        using CycleWorkspace workspace = Solution();

        foreach (string id in new[] { First, Second, Third, Fourth })
        {
            Lead(workspace, id, "slug-" + id[^1]);
            CycleWorkspace.WriteRaw(new Cycle(Parse(id), workspace.Root).PathOf(ArtifactKind.Plan), "# plan\n");
        }

        await (WaveRecord.Start(Closing) with
        {
            Closed = _now,
            TakenOut =
            [
                new TakenOut(Second, "Cycle stopped before its verification.", "cycle/" + Second + "/build-unattended", true) { Questions = ["Drop the case?"] },
                new TakenOut(Third, "Cycle stopped before its verification.", "cycle/" + Third + "/build-unattended", true) { Questions = ["Which side stands?"] },
                new TakenOut(Fourth, "Cycle's branch cannot take the wave's latest.", "cycle/" + Fourth + "/build-unattended", true),
            ],
            Stopped = [new Sdlc.Core.Runs.Stopped("successor:sign-in", "Two blockers need a person.")],
        }).Write(workspace.Root, CancellationToken.None);

        FakeRepository git = new() { Branch = Branch };
        string signIn = "origin/cycle/" + Fifth + "/plan";
        string own = "origin/cycle/" + Sixth + "/plan";
        git.Refs.UnionWith([signIn, own, "origin/cycle/" + Second + "/plan", "cycle/" + Third + "/build-unattended"]);
        git.Files[signIn + ":" + Folder(Fifth) + "intent.md"] = "---\ncycle: " + Fifth + "\nlead: successor:sign-in\n---\n\n# Traders sign in\n";
        git.Files[own + ":" + Folder(Sixth) + "intent.md"] = "---\ncycle: " + Sixth + "\n---\n\n# A person's own planning\n";
        git.Touched["origin/cycle/" + Second + "/plan:" + Folder(Second).TrimEnd('/')] = ("steer", after);
        git.Touched["cycle/" + Third + "/build-unattended:."] = ("remediate", after);
        git.Touched[signIn + ":" + Folder(Fifth).TrimEnd('/')] = ("carried off", _now.AddMinutes(-5));

        IReadOnlyList<LeftOut.Standing> found = await LeftOut.Find(workspace.Root, git, CancellationToken.None);
        LeftOut.Standing Of(string id) => found.Single(standing => standing.Cycle.ToString() == id);

        Assert.IsTrue(Of(First).Ready, "Left planned and never taken out: ready.");
        Assert.IsTrue(Of(Second).Ready && Of(Second).Steered, "Taken out with questions, then steered on its plan branch.");
        Assert.IsTrue(Of(Third).Ready && !Of(Third).Steered, "Taken out with questions, then remediated on its build branch.");
        Assert.IsTrue(Of(Fourth).Ready, "Taken out with nothing to ask: it gets a try.");
        Assert.IsFalse(Of(Fifth).Ready, "Stopped in planning, and nobody steered it since: it waits.");
        StringAssert.Contains(Of(Fifth).Why, "waits for a person: steer it on cycle/" + Fifth + "/plan");
        Assert.IsFalse(found.Any(standing => standing.Cycle.ToString() == Sixth), "A plan branch no run left out is a person's own.");

        git.Touched[signIn + ":" + Folder(Fifth).TrimEnd('/')] = ("answered", after);
        Assert.IsTrue((await LeftOut.Find(workspace.Root, git, CancellationToken.None)).Single(standing => standing.Cycle.ToString() == Fifth).Steered, "Answered on its plan branch: taken from there.");
    }

    [TestMethod]
    public async Task A_series_report_tells_each_cycle_where_it_ended_and_one_still_out_once_with_why_and_what_to_answer()
    {
        // A real series of 11 waves reported 1 passed and 6 taken out when 5 had merged: each cycle read as its first
        // take-out, one line per take-out, every reason "did not pass its verification" though no build had reached a
        // verdict, the stuck cycles' deviations missing, and the inferred lines cut where the intent wrapped (D-249).
        const string FirstWave = "20261121_0940_00";
        const string SecondWave = "20261121_0950_00";
        string build = "cycle/" + Second + "/build-unattended";

        using CycleWorkspace workspace = Solution();
        Lead(workspace, First, "totals");
        Verify(workspace, First, "pass");
        Lead(workspace, Second, "chart-data", "## Why\n\nA trader reads the chart's\ndata as live today (inferred). Nobody asked.\n");
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None) with
        {
            Waves =
            [
                new SeriesWave(1, _now, [new SeriesItem(SeriesItemKind.Successor, "totals", First), new SeriesItem(SeriesItemKind.Successor, "chart-data", Second)], _now, FirstWave),
                new SeriesWave(2, _now, [new SeriesItem(SeriesItemKind.Planned, First, First), new SeriesItem(SeriesItemKind.Planned, Second, Second)], _now, SecondWave),
            ],
        });

        string stopped = "Cycle " + Second + " did not pass its verification, so it was not merged. Its work is on " + build + ", pushed.";
        await (WaveRecord.Start(FirstWave) with
        {
            TakenOut = [new TakenOut(First, "Cycle " + First + " did not pass its verification, so it was not merged.", "cycle/" + First + "/build-unattended", true), new TakenOut(Second, stopped, build, true)],
        }).Write(workspace.Root, CancellationToken.None);
        await (WaveRecord.Start(SecondWave) with
        {
            TakenOut =
            [
                new TakenOut(Second, stopped, build, true)
                {
                    Why = "Two spec cases describe behaviour the page does not have.",
                    Questions = ["Drop criterion 1's unrouted-path case, or add a not-found page to the plan?"],
                },
            ],
        }).Write(workspace.Root, CancellationToken.None);

        FakeRepository git = new() { Branch = Branch };
        git.Refs.Add(build);
        git.Files[build + ":" + Folder(Second) + "deviations.md"] = "# Deviations\n\n## DEV_01 — Polly for retries\n\nKind: choice\nDeviation: Polly\nInstead of: a loop\nWhy: tested.\n";

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(git));
        Result<RunReport.Response> read = await gate.Send<RunReport.Query, RunReport.Response>(
            new RunReport.Query(RunKind.Series, Run, [Folder(First) + "verify.md", Folder(Second) + "intent.md"]));

        Assert.IsTrue(read.IsSuccess, string.Join("; ", read.Errors.Select(e => e.Message)));
        string text = RunReport.Render(read.Value);
        string takenOut = text[text.IndexOf("### Taken out", StringComparison.Ordinal)..];

        StringAssert.Contains(text, "2 cycles on " + Branch + ": 1 passed, 1 taken out.");
        StringAssert.Contains(text, "History: taken out in wave 1, merged in wave 2.");
        StringAssert.Contains(text, "History: taken out in waves 1–2.");
        Assert.IsTrue(text.IndexOf("### Wave 2", StringComparison.Ordinal) < text.IndexOf("#### " + First, StringComparison.Ordinal), "Under the wave it ended in.");
        StringAssert.Contains(text, "**DEV_01** — Polly for retries", "Read from the cycle's own branch.");
        StringAssert.Contains(text, "- A trader reads the chart's data as live today (inferred).\n", "The whole sentence, across the wrap, and not the next.");

        Assert.IsFalse(takenOut.Contains("**" + First + "**", StringComparison.Ordinal), "A cycle merged later is not still out.");
        StringAssert.Contains(takenOut, "- **" + Second + "** — Finance sees the totals\n");
        StringAssert.Contains(takenOut, "  - Taken out 2 times, last in wave 2. Cycle " + Second + " stopped before its verification, so it was not merged.\n");
        StringAssert.Contains(takenOut, "  - Why: Two spec cases describe behaviour the page does not have.\n");
        StringAssert.Contains(takenOut, "    - Drop criterion 1's unrouted-path case, or add a not-found page to the plan?\n");
        StringAssert.Contains(takenOut, "  - Branch: " + build + ", pushed.\n");
        Assert.IsFalse(takenOut.Contains("Its work is on", StringComparison.Ordinal), "Where its work is, said once, on the branch line.");
        StringAssert.Contains(text, "- " + Second + " (taken out)");
    }

    [TestMethod]
    public async Task A_series_report_has_a_section_per_wave_an_entry_per_cycle_what_stopped_and_what_each_id_says()
    {
        using CycleWorkspace workspace = Solution();
        Lead(workspace, First, "totals", "## Why\n\nFinance adds it up by hand (inferred).\n");
        Verify(workspace, First, "pass");
        Lead(workspace, Second, "chart-data");
        Verify(workspace, Second, "blocked");
        SuccessorTests.Write(workspace, "chart", Second);
        Lead(workspace, Third, "chart-axes");
        Park(workspace, Third, "successor:chart");
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", First), new SeriesItem(SeriesItemKind.Successor, "export", null)])
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Approved, Second, Second)]));

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(new FakeRepository { Branch = Branch }));
        Result<RunReport.Response> read = await gate.Send<RunReport.Query, RunReport.Response>(
            new RunReport.Query(RunKind.Series, Run, ["src/Thing.cs", Folder(First) + "verify.md", Folder(Second) + "verify.md"]));

        Assert.IsTrue(read.IsSuccess, string.Join("; ", read.Errors.Select(e => e.Message)));
        string text = RunReport.Render(read.Value);

        StringAssert.StartsWith(text, "## Series " + Run);
        StringAssert.Contains(text, "2 cycles on " + Branch + ": 1 passed, 1 blocked.");
        StringAssert.Contains(text, "### Wave 1");
        StringAssert.Contains(text, "Forecast: successor:totals, successor:export.");
        StringAssert.Contains(text, "Did not run: successor:export.");
        StringAssert.Contains(text, "### Wave 2");
        StringAssert.Contains(text, "#### " + First);
        StringAssert.Contains(text, "Outcome: pass. From successor:totals.");
        StringAssert.Contains(text, "**Not confirmed by anyone**");
        StringAssert.Contains(text, "Finance adds it up by hand (inferred).");
        StringAssert.Contains(text, "### What stopped");
        StringAssert.Contains(text, "- " + Second + " (blocked): held back successor:chart, " + Third + " (parked).");
        StringAssert.Contains(text, "Named:");
        StringAssert.Contains(text, "successor:chart — Finance sees the month's totals beside the export.");
        Assert.IsTrue(text.IndexOf("### Wave 1", StringComparison.Ordinal) < text.IndexOf("#### " + First, StringComparison.Ordinal));
        Assert.IsTrue(text.IndexOf("### Wave 2", StringComparison.Ordinal) < text.IndexOf("#### " + Second, StringComparison.Ordinal));
        Assert.IsFalse(text.Contains("## Report", StringComparison.Ordinal), "No cycle's own report is printed.");
        Assert.IsFalse(read.Value.Unsound);
    }

    [TestMethod]
    public async Task A_rejected_series_abandons_every_cycle_its_record_lists_and_they_are_completed_for_harvest()
    {
        using CycleWorkspace workspace = Solution();
        Opened(workspace, First);
        Lead(workspace, Third, "totals");
        Opened(workspace, Second);
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Parked, First, First), new SeriesItem(SeriesItemKind.Successor, "totals", null)]));

        Cycle first = new(Parse(First), workspace.Root);
        Cycle second = new(Parse(Second), workspace.Root);
        Cycle third = new(Parse(Third), workspace.Root);

        Assert.IsFalse(first.IsAbandoned, "Not until a person places the abandonment.");

        CycleWorkspace.WriteRaw(SeriesRecord.AbandonedPathIn(workspace.Root, Run), "---\nseries: " + Run + "\nby: Peter Almanzar\nat: 2026-11-21T12:00:00Z\n---\n\n# Why this series stopped\n\nThe chart was the wrong shape.\n");

        Assert.IsTrue(first.IsAbandoned, "Named by id.");
        Assert.IsTrue(third.IsAbandoned, "Named as the successor its intent records as its lead.");
        Assert.IsFalse(second.IsAbandoned, "The series never listed it.");
        Assert.AreEqual(SeriesRecord.AbandonedPathIn(workspace.Root, Run), first.AbandonmentPath);
        Assert.IsTrue(await Completion.IsFinished(third, CancellationToken.None));
        Assert.IsFalse(await Completion.IsFinished(second, CancellationToken.None));
    }

    [TestMethod]
    public async Task A_rejected_series_does_not_abandon_a_cycle_it_took_from_the_integration_branch()
    {
        // Approved before the series started, so it came from the integration branch: it stays as it stands there,
        // to be built again, even in a working copy that holds the rejected series' folder beside it.
        const string Before = "20261120_0900_00";
        using CycleWorkspace workspace = Solution();
        Opened(workspace, Before);
        Opened(workspace, First);
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.Required)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Approved, Before, Before), new SeriesItem(SeriesItemKind.Parked, First, First)]));
        CycleWorkspace.WriteRaw(SeriesRecord.AbandonedPathIn(workspace.Root, Run), "---\nseries: " + Run + "\nby: Peter Almanzar\nat: 2026-11-21T12:00:00Z\n---\n\n# Why this series stopped\n\nThe chart was the wrong shape.\n");

        Assert.IsFalse(new Cycle(Parse(Before), workspace.Root).IsAbandoned);
        Assert.IsTrue(new Cycle(Parse(First), workspace.Root).IsAbandoned);
        Assert.IsTrue(new Cycle(Parse(Before), workspace.Root).InSeries, "It is still one the series ran.");
        Assert.IsFalse(await Completion.IsFinished(new Cycle(Parse(Before), workspace.Root), CancellationToken.None), "Nor is it completed for a harvest.");
    }

    [TestMethod]
    public async Task A_series_abandonment_draft_lists_only_the_cycles_it_covers_and_names_the_rest()
    {
        const string Before = "20261120_0900_00";
        const string Merged = "20261121_1000_05";
        using CycleWorkspace workspace = Solution();
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.Required)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Approved, Before, Before), new SeriesItem(SeriesItemKind.Parked, First, First), new SeriesItem(SeriesItemKind.Approved, Merged, Merged)]));
        FakeRepository git = OnSeries();
        git.Refs.Add("development");
        git.PathsAt.Add("development:.sdlc/cycles/" + Merged);

        using var gate = Gate.For(workspace.Root, services => services
            .AddSingleton<IRepository>(git)
            .AddSingleton<TimeProvider>(new FakeClock(_now)));
        Result<DraftResult> drafted = await gate.Send<AbandonText.SeriesQuery, DraftResult>(new AbandonText.SeriesQuery(Run, "Peter Almanzar"));

        Assert.IsTrue(drafted.IsSuccess && drafted.Value.MayDraft, drafted.ValueOrDefault?.Instructions);
        StringAssert.Contains(drafted.Value.Entry, "  - " + First);
        Assert.IsFalse(drafted.Value.Entry!.Contains(Before, StringComparison.Ordinal), "Opened before the series started.");
        Assert.IsFalse(drafted.Value.Entry.Contains(Merged, StringComparison.Ordinal), "Its folder is on the integration branch.");
        StringAssert.Contains(drafted.Value.Instructions, Before + ", " + Merged + " came from the integration branch and are not stopped");
    }

    [TestMethod]
    public async Task A_series_abandonment_at_a_ref_skips_a_cycle_on_the_integration_branch_and_lists_the_series_once_per_request()
    {
        const string Merged = "20261121_1000_05";
        using CycleWorkspace workspace = Solution();
        FakeRepository git = new();
        git.Refs.Add("development");
        git.Refs.Add(Branch);
        git.PathsAt.Add(Branch + ":.sdlc/series/" + Run + "/abandoned.md");
        git.Files[Branch + ":.sdlc/series/" + Run + "/series.json"] = SeriesRecord.Start(Run, _now, ApprovalRequirement.None)
            .Carrying(_now, [new SeriesItem(SeriesItemKind.Parked, First, First), new SeriesItem(SeriesItemKind.Parked, Merged, Merged)])
            .Write();
        git.PathsAt.Add("development:.sdlc/cycles/" + Merged);

        Assert.AreEqual(Branch, Completion.AbandonedOn(git, workspace.Root, "development", Parse(First)));
        Assert.IsNull(Completion.AbandonedOn(git, workspace.Root, "development", Parse(Merged)), "Its folder is on the integration branch, so the series does not abandon it.");

        // A harvest asks it of every cycle a branch names: the series branches are listed for the request, not per cycle.
        foreach (string id in new[] { Second, Third, "20261121_1000_03", "20261121_1000_04" })
        {
            git.Refs.Add("cycle/" + id + "/build");
        }

        git.ListedBy.Clear();
        Result<GatherAbandoned.Response> gathered = await Send<GatherAbandoned.Command, GatherAbandoned.Response>(workspace, git, new GatherAbandoned.Command());

        Assert.IsTrue(gathered.IsSuccess, string.Join("; ", gathered.Errors.Select(e => e.Message)));
        Assert.IsTrue(git.ListedBy.GetValueOrDefault(RunBranch.SeriesPrefix) <= 2, "Listed " + git.ListedBy.GetValueOrDefault(RunBranch.SeriesPrefix) + " times.");
    }

    [TestMethod]
    public async Task A_series_abandonment_drafted_for_a_person_reads_back_once_they_write_a_reason()
    {
        using CycleWorkspace workspace = Solution();
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None).Carrying(_now, [new SeriesItem(SeriesItemKind.Parked, First, First)]));

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<TimeProvider>(new FakeClock(_now)));
        Result<DraftResult> drafted = await gate.Send<AbandonText.SeriesQuery, DraftResult>(new AbandonText.SeriesQuery(Run, "Peter Almanzar"));

        Assert.IsTrue(drafted.IsSuccess && drafted.Value.MayDraft, drafted.ValueOrDefault?.Instructions);
        string entry = drafted.Value.Entry!;
        StringAssert.Contains(entry, "series: " + Run);
        StringAssert.Contains(entry, "  - " + First);
        StringAssert.Contains(entry, "# Why this series stopped");
        StringAssert.Contains(drafted.Value.Instructions, ".sdlc");

        Assert.IsTrue(AbandonRecord.Read(entry, "abandoned.md").IsFailed, "Placed as drafted, it says nothing about why.");

        Result<AbandonRecord> placed = AbandonRecord.Read(entry + "\nThe chart was the wrong shape.\n", "abandoned.md");
        Assert.IsTrue(placed.IsSuccess, string.Join("; ", placed.Errors.Select(e => e.Message)));
        Assert.AreEqual(Run, placed.Value.Series);
        Assert.AreEqual("Peter Almanzar", placed.Value.By);

        // Placed, a second draft is refused.
        CycleWorkspace.WriteRaw(SeriesRecord.AbandonedPathIn(workspace.Root, Run), entry + "\nThe chart was the wrong shape.\n");
        Assert.IsFalse((await gate.Send<AbandonText.SeriesQuery, DraftResult>(new AbandonText.SeriesQuery(Run, "Peter Almanzar"))).Value.MayDraft);
    }

    [TestMethod]
    public void A_waves_branch_opens_from_its_sandbox_beside_the_repository()
    {
        CycleId sandbox = Parse(First);
        string root = Path.Combine(Path.GetTempPath(), "shop");

        Assert.AreEqual("git worktree add --no-track -b wave/" + First + " ../shop.waves/" + First + " sandbox/" + First, RunBranch.OpenWave(root, sandbox, exists: false));
        Assert.AreEqual("git worktree add ../shop.waves/" + First + " wave/" + First, RunBranch.OpenWave(root, sandbox, exists: true));
    }

    [TestMethod]
    public async Task An_intent_a_series_lists_keeps_its_inferred_marks_and_any_other_intent_is_still_refused_them()
    {
        // A series asks nobody, so the marks stay for the run's report. The chain reads shape the way the status
        // panel does, so both let them stand for a cycle a series lists and for no other.
        using var workspace = CycleWorkspace.Create(First);
        workspace.WriteArtifact(ArtifactKind.Intent, "The totals reach finance by noon. (inferred)");
        string text = await File.ReadAllTextAsync(workspace.Cycle.PathOf(ArtifactKind.Intent));

        Assert.IsFalse(workspace.Cycle.InSeries);
        Assert.IsFalse(ArtifactSchema.Validate(ArtifactKind.Intent, text, workspace.Cycle.Id, unasked: workspace.Cycle.InSeries).IsValid);
        Assert.IsFalse(Shape(await Chain(workspace)).Passed, "Outside a series a mark left behind is refused.");

        // Listed by a series as a successor it took: the intent's lead names the slug.
        CycleWorkspace.WriteRaw(workspace.Cycle.PathOf(ArtifactKind.Intent), text.Replace("type: feature addition", "type: feature addition\nlead: successor:totals", StringComparison.Ordinal));
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None).Carrying(_now, [new SeriesItem(SeriesItemKind.Successor, "totals", null)]));

        Assert.IsTrue(workspace.Cycle.InSeries);
        VerifyChain.ChainCheck shape = Shape(await Chain(workspace));
        Assert.IsTrue(shape.Passed, shape.Detail);

        // Another cycle in the same working copy is still held to it.
        Assert.IsFalse(new Cycle(Parse(Second), workspace.Root).InSeries);
    }

    [TestMethod]
    public async Task An_intent_the_series_open_wave_planned_keeps_its_inferred_marks_before_the_wave_closes()
    {
        // A wave's items reach the series' record only when it closes, so while it ran its own cycles were refused their
        // marks, in the chain and on the status panel a planning step reads (D-251).
        const string Wave = "20261215_2336_37";
        using var workspace = CycleWorkspace.Create(First);
        workspace.WriteArtifact(ArtifactKind.Intent, "The totals reach finance by noon. (inferred)");
        string text = await File.ReadAllTextAsync(workspace.Cycle.PathOf(ArtifactKind.Intent));
        CycleWorkspace.WriteRaw(workspace.Cycle.PathOf(ArtifactKind.Intent), text.Replace("type: feature addition", "type: feature addition\nlead: successor:totals", StringComparison.Ordinal));
        Record(workspace, SeriesRecord.Start(Run, _now, ApprovalRequirement.None).WithWave(_now, Wave));

        Assert.IsFalse(workspace.Cycle.InSeries, "No wave has said it carries the cycle yet.");

        await (WaveRecord.Start(Wave) with { Items = [new SeriesItem(SeriesItemKind.Successor, "totals", First)] }).Write(workspace.Root, CancellationToken.None);

        Assert.IsTrue(workspace.Cycle.InSeries);
        VerifyChain.ChainCheck shape = Shape(await Chain(workspace));
        Assert.IsTrue(shape.Passed, shape.Detail);
        Assert.IsFalse(new Cycle(Parse(Second), workspace.Root).InSeries, "Another cycle in the same working copy is still held to it.");
    }

    [TestMethod]
    public async Task A_successor_whose_predecessor_passed_only_on_the_run_branch_is_ready_there_or_onto_it_and_nowhere_else()
    {
        using CycleWorkspace workspace = Solution();
        Opened(workspace, First);
        Opened(workspace, Second);
        SuccessorTests.Write(workspace, "totals", First);
        FakeRepository onSeries = OnSeries();
        onSeries.Files[Branch + ":" + Folder(First) + "verify.md"] = "---\ncycle: " + First + "\noutcome: pass\n---\n\n# v\n";

        FakeRepository elsewhere = new();
        elsewhere.Refs.Add(Branch);
        foreach (KeyValuePair<string, string> file in onSeries.Files)
        {
            elsewhere.Files[file.Key] = file.Value;
        }

        LeadReference totals = new(LeadSource.Successor, "totals");

        Assert.IsTrue((await Send<ReadLead.Query, ReadLead.Response>(workspace, elsewhere, new ReadLead.Query(totals))).IsFailed, "Off the run branch, the integration branch judges, and it has not merged there.");
        Result<ReadLead.Response> shown = await Send<ReadLead.Query, ReadLead.Response>(workspace, onSeries, new ReadLead.Query(totals));
        Assert.IsTrue(shown.IsSuccess, string.Join("; ", shown.Errors.Select(e => e.Message)));
        Result<ReadLead.Response> named = await Send<ReadLead.Query, ReadLead.Response>(workspace, elsewhere, new ReadLead.Query(totals, Branch));
        Assert.IsTrue(named.IsSuccess, string.Join("; ", named.Errors.Select(e => e.Message)));

        Assert.IsTrue((await Send<StartSuccessor.Command, StartSuccessor.Response>(workspace, elsewhere, new StartSuccessor.Command("totals", Parse(Second)))).IsFailed);
        Result<StartSuccessor.Response> started = await Send<StartSuccessor.Command, StartSuccessor.Response>(workspace, onSeries, new StartSuccessor.Command("totals", Parse(Second)));
        Assert.IsTrue(started.IsSuccess, string.Join("; ", started.Errors.Select(e => e.Message)));
    }

    [TestMethod]
    public async Task On_a_run_branch_the_cycles_ready_to_build_are_the_approved_unbuilt_ones_it_carries()
    {
        // The wave skill under approval: required, and the build skill's run form, ask this on wave/<id> and take
        // what it lists; a cycle already on the integration branch is not the run's.
        using CycleWorkspace workspace = Approved();
        Opened(workspace, Second);
        Cycle merged = new(Parse(Third), workspace.Root);
        Directory.CreateDirectory(merged.Directory);
        CycleWorkspace.WriteRaw(merged.PathOf(ArtifactKind.Intent), await File.ReadAllTextAsync(workspace.Cycle.PathOf(ArtifactKind.Intent)));

        FakeRepository git = new() { Branch = "wave/" + First };
        git.Refs.Add("origin/development");
        git.PathsAt.Add("origin/development:" + Folder(Third) + "intent.md");

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(git));
        Result<ResolveCycle.Response> resolved = await gate.Send<ResolveCycle.Query, ResolveCycle.Response>(new ResolveCycle.Query(NextStep.Build));

        Assert.IsTrue(resolved.IsSuccess, string.Join("; ", resolved.Errors.Select(e => e.Message)));
        CollectionAssert.AreEquivalent(new[] { First, Second }, resolved.Value.Carried.Select(candidate => candidate.Id.ToString()).ToArray(), "What the integration branch already holds is not carried.");
        Assert.AreEqual(Parse(First), resolved.Value.Only, "Only the approved cycle is ready to build; the unplanned one is not.");
    }

    private static async Task<Result<TResponse>> Send<TRequest, TResponse>(CycleWorkspace workspace, FakeRepository git, TRequest request)
        where TRequest : MofonCode.Core.IRequest<TResponse>
    {
        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(git));
        return await gate.Send<TRequest, TResponse>(request);
    }

    private static async Task<VerifyChain.Response> Chain(CycleWorkspace workspace)
    {
        using var gate = Gate.For(workspace.Root);
        Result<VerifyChain.Response> result = await gate.Send<VerifyChain.Query, VerifyChain.Response>(new VerifyChain.Query(workspace.Cycle.Id));

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private static VerifyChain.ChainCheck Shape(VerifyChain.Response verdict) =>
        verdict.Checks.Single(check => check.Name == "every artifact's shape is sound");

    private static CycleWorkspace Solution() => CycleWorkspace.Create("20261120_0800_00");

    private static CycleWorkspace Approved()
    {
        var workspace = CycleWorkspace.Create(First);
        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.WriteSpec(criteria: 3);
        workspace.WritePlan(proofs: 3);

        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            workspace.WriteCleanRound(kind);
        }

        workspace.WriteApproval();
        return workspace;
    }

    private static void Opened(CycleWorkspace workspace, string id) =>
        Directory.CreateDirectory(new Cycle(Parse(id), workspace.Root).Directory);

    private static void Park(CycleWorkspace workspace, string id, string waitsOn) =>
        CycleWorkspace.WriteRaw(Parked.PathOf(new Cycle(Parse(id), workspace.Root)), "---\nwaits_on: " + waitsOn + "\n---\n\nIt needs what " + waitsOn + " creates.\n");

    /// <summary>A cycle started from a successor: its intent records the slug as its lead.</summary>
    private static void Lead(CycleWorkspace workspace, string id, string slug, string body = "") =>
        CycleWorkspace.WriteRaw(
            new Cycle(Parse(id), workspace.Root).PathOf(ArtifactKind.Intent),
            "---\ncycle: " + id + "\ntype: feature addition\nlead: successor:" + slug + "\n---\n\n# Finance sees the totals\n\n" + body);

    private static void Verify(CycleWorkspace workspace, string id, string outcome) =>
        CycleWorkspace.WriteRaw(
            new Cycle(Parse(id), workspace.Root).PathOf(ArtifactKind.Verify),
            "---\ncycle: " + id + "\noutcome: " + outcome + "\n---\n\n# v\n");

    private static void Record(CycleWorkspace workspace, SeriesRecord record) =>
        CycleWorkspace.WriteRaw(SeriesRecord.PathIn(workspace.Root, record.Id), record.Write());

    private static FakeRepository OnSeries()
    {
        FakeRepository git = new() { Branch = Branch };
        git.Refs.Add(Branch);
        return git;
    }

    private static async Task<SeriesScope.Response> Freeze(CycleWorkspace workspace, FakeRepository git)
    {
        Result<SeriesScope.Response> result = await Send<SeriesScope.Command, SeriesScope.Response>(workspace, git, new SeriesScope.Command());

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private static string Folder(string id) => ".sdlc/cycles/" + id + "/";

    private static CycleId Parse(string id)
    {
        Assert.IsTrue(CycleId.TryParse(id, out CycleId? parsed));
        return parsed.Value;
    }
}
