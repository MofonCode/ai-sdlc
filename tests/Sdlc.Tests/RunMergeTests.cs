using System.Diagnostics;
using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Reports;
using Sdlc.Core.Runs;
using Sdlc.Core.Series;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Tests;

/// <summary>
/// Three levels, each doing one job (D-234): a merge into a run, tested where it lands; a wave carrying its own cycles
/// to its branch, taking out what cannot be saved and closing on a blocker it finds (D-235, D-236); a series starting
/// waves and merging what each carried.
/// </summary>
/// <remarks>
/// <strong>Real git, a stand-in suite and stand-in processes.</strong> The merges, their undoing and the worktrees are
/// what is under test, so they run for real; what a build writes and what a suite reports are told to them. The series
/// is tested against a stand-in wave, because the series never runs a wave's logic itself.
/// </remarks>
[TestClass]
public sealed class RunMergeTests
{
    private const string Run = "20261121_0930_15";
    private const string First = "20261121_1000_00";
    private const string Second = "20261121_1000_01";
    private const string Third = "20261121_1000_02";
    private const string Baseline = ".sdlc/" + Coverage.BaselineFileName;

    [TestMethod]
    public async Task A_cycle_merged_with_the_suite_green_on_the_result_keeps_the_merge_and_its_evidence()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Cycle(First, "src/First.cs");

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(), First);

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome, merged.Detail);
        Assert.IsTrue(File.Exists(Path.Combine(scratch.Root, "src", "First.cs")), "The cycle's change is on the run's branch.");

        MergeRun? evidence = (await MergeEvidence.Read(scratch.Root, RunKind.Series, Run, CancellationToken.None)).Value;
        Assert.IsNotNull(evidence);
        Assert.AreEqual(merged.Head, evidence.Head, "The evidence names the merge commit the suite ran on.");
        Assert.AreEqual(2, evidence.Summary.Passed);
        Assert.AreEqual(string.Empty, scratch.Git("status --porcelain").Trim(), "The evidence is committed on top of the merge.");
        CollectionAssert.AreEquivalent(
            new[] { RecordEvidence.HeadFileName, RecordEvidence.SummaryFileName },
            Directory.EnumerateFiles(MergeEvidence.DirectoryIn(scratch.Root, RunKind.Series, Run)).Select(Path.GetFileName).ToArray(),
            "D-243: the commit and the summary, never the runner's own results files, which a solution may refuse in its tree.");
    }

    [TestMethod]
    public async Task A_results_file_an_earlier_release_kept_in_the_merge_evidence_goes_with_the_next_merge()
    {
        using var scratch = Scratch.Create("series/" + Run);
        string kept = MergeEvidence.RelativeDirectory(RunKind.Series, Run) + "/" + RecordEvidence.TrxFileNameAt(1);
        scratch.Commit(kept, Trx(null));
        scratch.Cycle(First, "src/First.cs");

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(), First);

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome, merged.Detail);
        Assert.AreEqual(string.Empty, scratch.Git("ls-files -- \"" + kept + "\"").Trim(), "D-243: the folder is replaced whole, and the removal committed.");
        Assert.AreEqual(string.Empty, scratch.Git("status --porcelain").Trim());
    }

    [TestMethod]
    public async Task A_merge_the_suite_fails_on_is_undone_and_the_failing_tests_named()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Cycle(First, "src/First.cs");
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(failing: "Thing.Tests.Totals_add_up"), First);

        Assert.AreEqual(MergeIntoRun.Outcome.Red, merged.Outcome);
        CollectionAssert.Contains(merged.Files.ToList(), "Thing.Tests.Totals_add_up");
        StringAssert.Contains(merged.Detail, "the merge was undone");
        Assert.AreEqual(before, scratch.Head(), "Two cycles passing alone and failing together leave the branch where it was.");
    }

    [TestMethod]
    public async Task A_merge_that_conflicts_is_abandoned_and_its_files_named()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Cycle(First, "README.md");
        scratch.Commit("README.md", "# the run's own\n");
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(), First);

        Assert.AreEqual(MergeIntoRun.Outcome.Conflict, merged.Outcome);
        CollectionAssert.Contains(merged.Files.ToList(), "README.md");
        Assert.AreEqual(before, scratch.Head());
        Assert.AreEqual(string.Empty, scratch.Git("status --porcelain").Trim(), "Nothing is left half merged.");
    }

    [TestMethod]
    public async Task Two_cycles_that_both_moved_the_coverage_baseline_both_merge_and_the_lower_rate_stands()
    {
        // A real series took out a cycle that passed every criterion, over this file alone: both cycles' evidence runs had
        // written the baseline, and the first to merge won (D-256).
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Commit(Baseline, Coverage.WriteBaseline(0.80));
        Build(scratch, First, ("src/First.cs", "// first\n"), (Baseline, Coverage.WriteBaseline(0.85)));
        Build(scratch, Second, ("src/Second.cs", "// second\n"), (Baseline, Coverage.WriteBaseline(0.82)));
        var suite = new Suite();

        MergeIntoRun.Response first = await Merge(scratch, suite, First, RunKind.Wave);
        MergeIntoRun.Response second = await Merge(scratch, suite, Second, RunKind.Wave);

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, first.Outcome, first.Detail);
        Assert.AreEqual(MergeIntoRun.Outcome.Merged, second.Outcome, second.Detail);
        Assert.AreEqual(0.82, Coverage.ReadBaseline(scratch.Git("show HEAD:" + Baseline)), "Neither side measured the two together, so the lower rate is the one the tree is known to reach.");
        Assert.AreEqual(2, suite.Runs, "Code changed, so the suite still ran on the second merge.");
        StringAssert.Contains(second.Detail, "keeps the lower rate, 0.8200", "The run's log says the baseline was settled.");
        Assert.AreEqual(second.Head, scratch.Git("rev-parse HEAD^").Trim(), "The settled merge is the commit the suite ran on, its evidence on top.");
        Assert.AreEqual(2, scratch.Git("rev-list --parents -n 1 " + second.Head).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length - 1, "It is concluded as a merge, not flattened.");
        Assert.IsTrue(File.Exists(Path.Combine(scratch.Root, "src", "Second.cs")));
    }

    [TestMethod]
    public async Task A_conflict_in_the_coverage_baseline_and_in_code_is_still_a_conflict()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Commit(Baseline, Coverage.WriteBaseline(0.80));
        Build(scratch, First, ("src/Shared.cs", "// the cycle's\n"), (Baseline, Coverage.WriteBaseline(0.85)));
        Build(scratch, Second, ("src/Shared.cs", "// the wave's\n"), (Baseline, Coverage.WriteBaseline(0.82)));
        Assert.AreEqual(MergeIntoRun.Outcome.Merged, (await Merge(scratch, new Suite(), Second, RunKind.Wave)).Outcome);
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(), First, RunKind.Wave);

        Assert.AreEqual(MergeIntoRun.Outcome.Conflict, merged.Outcome, merged.Detail);
        CollectionAssert.AreEquivalent(new[] { "src/Shared.cs", Baseline }, merged.Files.ToArray(), "Only the baseline alone is the binary's to settle.");
        Assert.AreEqual(before, scratch.Head());
        Assert.AreEqual(string.Empty, scratch.Git("status --porcelain").Trim(), "Nothing is left half merged.");
    }

    [TestMethod]
    [DataRow("not json at all\n", "{\"line_rate\": 0.8400}\n", 0.84)]
    [DataRow("{\"line_rate\": 0.8100}\n", "{\"rate\": 0.9}\n", 0.81)]
    public async Task A_baseline_side_that_holds_no_rate_gives_way_to_the_one_that_does(string wave, string cycle, double kept)
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Commit(Baseline, Coverage.WriteBaseline(0.80));
        Build(scratch, First, ("src/First.cs", "// first\n"), (Baseline, cycle));
        scratch.Commit(Baseline, wave);

        MergeIntoRun.Response merged = await Merge(scratch, new Suite(), First, RunKind.Wave);

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome, merged.Detail);
        Assert.AreEqual(kept, Coverage.ReadBaseline(scratch.Git("show HEAD:" + Baseline)));
    }

    [TestMethod]
    public async Task A_run_behind_an_integration_branch_that_moved_the_baseline_still_takes_it_in()
    {
        // The merge a run's pull request does first, when main took a merged cycle meanwhile.
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Commit(Baseline, Coverage.WriteBaseline(0.83));
        scratch.Commit("src/Run.cs", "// the run's\n");
        scratch.Git("switch development");
        scratch.Commit(Baseline, Coverage.WriteBaseline(0.79));
        scratch.Commit("src/Main.cs", "// main's\n");
        scratch.Git("switch series/" + Run);

        using var gate = Gate.For(scratch.Root, services => services.AddSingleton<ISuiteRunner>(new Suite()));
        MergeIntoRun.Response merged = (await gate.Send<MergeIntoRun.Command, MergeIntoRun.Response>(
            new MergeIntoRun.Command(RunKind.Series, Run, "development", "the integration branch development"))).Value;

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome, merged.Detail);
        Assert.AreEqual(0.79, Coverage.ReadBaseline(scratch.Git("show HEAD:" + Baseline)));
    }

    [TestMethod]
    public void A_settled_baseline_is_the_lower_rate_or_whichever_side_holds_one()
    {
        Assert.AreEqual(0.81, Coverage.Settled(0.81, 0.86));
        Assert.AreEqual(0.81, Coverage.Settled(0.86, 0.81));
        Assert.AreEqual(0.86, Coverage.Settled(null, 0.86));
        Assert.AreEqual(0.81, Coverage.Settled(0.81, null));
        Assert.IsNull(Coverage.Settled(null, null));
    }

    /// <summary>A cycle's build branch from the run's branch, writing the given files.</summary>
    private static void Build(Scratch scratch, string id, params (string Path, string Content)[] files)
    {
        string run = scratch.Git("branch --show-current").Trim();
        scratch.Git("switch -c cycle/" + id + "/build-unattended");

        foreach ((string path, string content) in files)
        {
            Scratch.Write(scratch.Root, path, content);
        }

        scratch.Git("add -A");
        scratch.Git("commit -m \"Build " + id + "\"");
        scratch.Git("switch " + run);
    }

    [TestMethod]
    public async Task A_merge_of_records_alone_runs_no_suite()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Git("switch -c records");
        scratch.Commit(".sdlc/cycles/" + First + "/plan.md", "# plan\n");
        scratch.Git("switch series/" + Run);
        var suite = new Suite();

        using var gate = Gate.For(scratch.Root, services => services.AddSingleton<ISuiteRunner>(suite));
        MergeIntoRun.Response merged = (await gate.Send<MergeIntoRun.Command, MergeIntoRun.Response>(new MergeIntoRun.Command(RunKind.Series, Run, "records", "a plan"))).Value;

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome);
        StringAssert.Contains(merged.Detail, "records only");
        Assert.AreEqual(0, suite.Runs, "A planning document changes nothing a suite runs.");
    }

    [TestMethod]
    public async Task A_solution_that_names_its_suite_command_is_checked_by_it_on_the_committed_merge()
    {
        // D-242: a real process, started without a shell from the working copy, finding where to write in its environment.
        using var scratch = Scratch.Create("series/" + Run);
        string record = scratch.Beside("record");
        scratch.Suite(
            "suite",
            $"!cp '{scratch.Fixture("green.trx", Trx(null))}' \"$SDLC_SUITE_RESULTS/\" && git status --porcelain > '{record}.status' && echo \"$SDLC_SUITE_COMMIT\" > '{record}.commit'");
        scratch.Cycle(First, "src/First.cs");

        MergeIntoRun.Response merged = await Merge(scratch, null, First);

        Assert.AreEqual(MergeIntoRun.Outcome.Merged, merged.Outcome, merged.Detail);
        Assert.AreEqual(merged.Head, (await File.ReadAllTextAsync(record + ".commit")).Trim(), "The command is told the merge commit it checks.");
        Assert.AreEqual(string.Empty, (await File.ReadAllTextAsync(record + ".status")).Trim(), "The merge is committed before the command runs, so a clone of the commit is what is merged.");

        MergeRun? evidence = (await MergeEvidence.Read(scratch.Root, RunKind.Series, Run, CancellationToken.None)).Value;
        Assert.IsNotNull(evidence);
        Assert.AreEqual(2, evidence.Summary.Passed, "Its results are read from the directory the variable named.");
        StringAssert.Contains(evidence.Summary.Platform, "suite_command 'git suite'", "The evidence says the solution's command ran the suite, not this machine.");
    }

    [TestMethod]
    public async Task A_suite_command_that_writes_no_results_did_not_run_and_the_refusal_quotes_what_it_said()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Suite("suite", "!echo the container could not start; exit 0");
        scratch.Cycle(First, "src/First.cs");
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, null, First);

        Assert.AreEqual(MergeIntoRun.Outcome.Red, merged.Outcome, "An exit code of 0 with nothing written is never a clean run.");
        StringAssert.Contains(merged.Detail, "wrote no results file");
        StringAssert.Contains(merged.Detail, "the container could not start");
        Assert.AreEqual(before, scratch.Head(), "The merge is undone as a build that failed is.");
    }

    [TestMethod]
    public async Task A_test_the_suite_command_reports_failing_undoes_the_merge_whatever_its_exit_code()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Suite("suite", $"!cp '{scratch.Fixture("red.trx", Trx("Thing.Tests.Totals_add_up"))}' \"$SDLC_SUITE_RESULTS/\"");
        scratch.Cycle(First, "src/First.cs");
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, null, First);

        Assert.AreEqual(MergeIntoRun.Outcome.Red, merged.Outcome, merged.Detail);
        CollectionAssert.Contains(merged.Files.ToList(), "Thing.Tests.Totals_add_up");
        Assert.AreEqual(before, scratch.Head());
    }

    [TestMethod]
    public async Task A_solution_document_the_merge_cannot_read_runs_no_suite_rather_than_the_native_one()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Commit(".sdlc/solution.md", "---\norigin: scaffolded\nsuite_command: docker *\n---\n\n# a solution\n");
        scratch.Cycle(First, "src/First.cs");
        string before = scratch.Head();

        MergeIntoRun.Response merged = await Merge(scratch, null, First);

        Assert.AreEqual(MergeIntoRun.Outcome.Red, merged.Outcome);
        StringAssert.Contains(merged.Detail, "could not be read, so no suite ran");
        StringAssert.Contains(merged.Detail, "suite_command is 'docker *'");
        Assert.AreEqual(before, scratch.Head());
    }

    [TestMethod]
    public async Task A_wave_builds_its_cycles_side_by_side_merges_each_that_passes_and_takes_out_one_that_does_not()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First, Second, Third);
        var processes = new Processes(blocked: Second);

        RunWave.Response ran = await RunTheWave(scratch, processes);

        Assert.IsNotNull(ran.Record.Closed);
        CollectionAssert.AreEquivalent(new[] { First, Third }, ran.Items.Where(item => item.State == RunWave.MergedState).Select(item => item.Item).ToArray(), string.Join("; ", ran.Items.Select(item => item.Item + "=" + item.State)) + " | " + string.Join("; ", ran.Record.TakenOut.Select(t => t.Cycle + ": " + t.Reason)) + " | " + string.Join(", ", processes.Prompts));
        TakenOut taken = ran.Record.TakenOut.Single();
        Assert.AreEqual(Second, taken.Cycle);
        Assert.AreEqual("cycle/" + Second + "/build-unattended", taken.Branch);
        StringAssert.Contains(taken.Reason, "did not pass its verification");
        Assert.AreEqual(2, processes.Most, "Two built at once, never more than the buffer.");
        Assert.IsTrue(File.Exists(Path.Combine(scratch.Root, "src", First + ".cs")));
        Assert.IsFalse(File.Exists(Path.Combine(scratch.Root, "src", Second + ".cs")), "A cycle that did not pass is not merged.");
        Assert.IsFalse(processes.Prompts.Any(prompt => prompt.Contains("--step stops", StringComparison.Ordinal)), "Under approval: required nothing judges a stop: it is taken out.");
    }

    [TestMethod]
    public async Task A_wave_builds_the_successor_it_planned_and_merges_it()
    {
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Successors("chart");
        var processes = new Processes(planAs: First);

        RunWave.Response ran = await RunTheWave(scratch, processes);

        RunWave.ItemState chart = ran.Items.Single();
        Assert.AreEqual(First, chart.Cycle, "Its planning opened the cycle the wave builds.");
        Assert.AreEqual(1, processes.Builds, "A plan the wave wrote is built in the same wave, never left planned: " + string.Join(", ", processes.Prompts));
        Assert.AreEqual(RunWave.MergedState, chart.State, string.Join("; ", ran.Record.TakenOut.Select(t => t.Cycle + ": " + t.Reason)));
        Assert.IsTrue(File.Exists(Path.Combine(scratch.Root, "src", First + ".cs")));
    }

    [TestMethod]
    public async Task A_planning_step_that_ends_after_the_intent_is_started_again_on_its_cycle_and_the_cycle_is_built()
    {
        // In a real factory run, four of six planning steps ended at the intent's hand-back, the plan never started (D-251).
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Successors("chart");
        var processes = new Processes(planAs: First, stopPlanning: true, planOnRestart: true);

        RunWave.Response ran = await RunTheWave(scratch, processes);

        Assert.IsTrue(processes.Prompts.Any(prompt => prompt.EndsWith("--step plan --item " + First, StringComparison.Ordinal)), "Started again on the cycle it opened: " + string.Join(", ", processes.Prompts));
        Assert.AreEqual(RunWave.MergedState, ran.Items.Single().State, string.Join("; ", ran.Record.TakenOut.Select(t => t.Cycle + ": " + t.Reason)));
    }

    [TestMethod]
    public async Task A_cycle_the_wave_could_not_plan_leaves_its_branch_for_a_plan_branch_of_its_own()
    {
        // D-246: a cycle stopped in planning waits for a person. Left on the run's branch it holds the run's pull request
        // shut, because a cycle there with no plan has nothing to be admitted as.
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Successors("chart");
        string integration = scratch.Git("rev-parse development").Trim();
        var processes = new Processes(planAs: First, stopPlanning: true);

        RunWave.Response ran = await RunTheWave(scratch, processes);

        string plan = "cycle/" + First + "/plan";
        Assert.AreEqual(RunWave.StoppedState, ran.Items.Single().State);
        StringAssert.Contains(ran.Record.Stopped.Single().Reason, "moved to " + plan);
        Assert.AreEqual(0, processes.Builds, "Nothing it could not plan is built.");
        Assert.IsFalse(Directory.Exists(Path.Combine(scratch.Root, ".sdlc", "cycles", First)), "The wave's working copy no longer holds it.");
        Assert.AreEqual(string.Empty, scratch.Git("ls-tree -r --name-only wave/" + Run + " -- .sdlc/cycles/" + First).Trim(), "The wave's branch no longer holds it.");
        StringAssert.Contains(scratch.Git("show " + plan + ":.sdlc/cycles/" + First + "/intent.md"), "lead: successor:chart", "Its plan branch holds what was planned.");
        Assert.AreEqual(integration, scratch.Git("rev-parse " + plan + "~1").Trim(), "Its plan branch is cut from the integration branch, carrying nothing of the run's.");

        // What succeeds it still finds it, on its plan branch, rather than naming a slug that is nowhere.
        scratch.Commit(".sdlc/successors/after.md", "---\nsucceeds: successor:chart\n---\n\n# After\n\n## Outcome\n\nAfter.\n\n## Why\n\nIt follows.\n");
        using var gate = Gate.For(scratch.Root);
        Result<ReadSuccessors.Response> read = await gate.Send<ReadSuccessors.Query, ReadSuccessors.Response>(new ReadSuccessors.Query());
        Assert.IsTrue(read.IsSuccess, string.Join("; ", read.Errors.Select(e => e.Message)));
        ReadSuccessors.Wait wait = read.Value.Successors.Single(s => s.Successor.Slug == "after").Waits.Single();
        Assert.AreEqual(First, wait.Cycle?.ToString());
        Assert.AreEqual(WaitState.Open, wait.State);
    }

    [TestMethod]
    public async Task A_cycle_that_passed_on_its_branch_before_the_wave_stopped_is_merged_without_building_again()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First);
        scratch.Cycle(First, "src/First.cs", verified: true);
        var processes = new Processes();

        RunWave.Response ran = await RunTheWave(scratch, processes);

        Assert.AreEqual(RunWave.MergedState, ran.Items.Single().State);
        Assert.AreEqual(0, processes.Builds, "Its build's process was never started again.");
    }

    [TestMethod]
    public async Task A_judge_of_a_stop_is_told_where_the_build_ran()
    {
        // A real judge called a person's Docker Desktop "the agent's rootless Docker" and asked how to rewire networking
        // that already passed on the factory: it is told the machine and the engine rather than left to guess.
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First);
        var processes = new Processes(blocked: First, noVerdict: true, noteWhy: "Its cache could not be reached.");
        const string Facts = "## Where it ran\n\n- Machine: Windows, a person's machine, not a pipeline.\n- Container engine: Docker Desktop 28.5.1, on Docker Desktop (linux containers), not rootless.\n";

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<ISuiteRunner>(new Suite());
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<IHostFacts>(new FixedHostFacts(Facts));
        });

        Result<RunWave.Response> ran = await gate.Send<RunWave.Command, RunWave.Response>(new RunWave.Command(Run, "/plugin"));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(e => e.Message)));
        StringAssert.Contains(processes.Stops.Single(), Facts);
    }

    [TestMethod]
    [DataRow("Docker Desktop|28.5.1|linux|[\"name=seccomp,profile=builtin\"]", "Docker Desktop 28.5.1, on Docker Desktop (linux containers), not rootless.")]
    [DataRow("Ubuntu 24.04.5 LTS|29.1.0|linux|[\"name=seccomp,profile=builtin\",\"name=rootless\",\"name=cgroupns\"]", "Docker Engine 29.1.0, on Ubuntu 24.04.5 LTS (linux containers), rootless.")]
    [DataRow("something else", "`docker info` answered `something else`.")]
    public void The_engine_is_described_from_docker_info_desktop_or_engine_and_rootless_or_not(string info, string described) =>
        Assert.AreEqual(described, LocalHostFacts.Described(info));

    [TestMethod]
    public async Task A_build_branch_an_earlier_run_left_takes_the_waves_planning_records_keeps_its_code_and_drops_its_stale_verdict()
    {
        // A real series took a cycle out in seconds, twice: its build branch, from a run before its plan was steered,
        // overlapped the wave in every planning record, and only there (D-254).
        using var scratch = Scratch.Create("wave/" + Run);
        StaleBuild(scratch, First, ("src/Old" + First + ".cs", "// kept\n"), (".sdlc/cycles/" + First + "/plan.md", "# the plan before it was steered\n"), (".sdlc/cycles/" + Second + "/findings/intent.json", "{\"old\":true}\n"));
        scratch.Commit(".sdlc/cycles/" + Second + "/findings/intent.json", "{\"new\":true}\n");
        scratch.Wave(First);
        var processes = new Processes();

        RunWave.Response ran = await RunTheWave(scratch, processes);

        Assert.AreEqual(RunWave.MergedState, ran.Items.Single().State, string.Join("; ", ran.Record.TakenOut.Select(t => t.Cycle + ": " + t.Reason)));
        string build = "cycle/" + First + "/build-unattended";
        Assert.AreEqual("# plan\n", scratch.Git("show " + build + ":.sdlc/cycles/" + First + "/plan.md"), "The wave's steered plan stands.");
        Assert.AreEqual("{\"new\":true}\n", scratch.Git("show " + build + ":.sdlc/cycles/" + Second + "/findings/intent.json"), "So does every other record the wave holds.");
        Assert.AreEqual("// kept\n", scratch.Git("show " + build + ":src/Old" + First + ".cs"), "The earlier build's code is kept, for the build to reconcile with the plan.");
        StringAssert.Contains(scratch.Git("log --format=%s " + build), "drop the verdict judged against documents the wave has replaced", "A verdict on the old plan never names the build's next step.");
    }

    [TestMethod]
    public async Task A_build_branch_that_overlaps_the_wave_in_its_own_deviations_or_in_code_is_still_taken_out()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        StaleBuild(scratch, First, (".sdlc/cycles/" + First + "/deviations.md", "# the build's own\n"));
        StaleBuild(scratch, Second, ("src/Shared.cs", "// the build's\n"));
        scratch.Commit(".sdlc/cycles/" + First + "/deviations.md", "# another\n");
        scratch.Commit("src/Shared.cs", "// the wave's\n");
        scratch.Wave(First, Second);

        RunWave.Response ran = await RunTheWave(scratch, new Processes());

        CollectionAssert.AreEquivalent(new[] { First, Second }, ran.Record.TakenOut.Select(taken => taken.Cycle).ToArray(), "Neither the build's own records nor its code are ever chosen for it.");
        Assert.IsTrue(ran.Record.TakenOut.All(taken => taken.Reason.Contains("cannot take", StringComparison.Ordinal)), string.Join("; ", ran.Record.TakenOut.Select(t => t.Reason)));
    }

    /// <summary>A build branch an earlier run left, cut from where the wave started: its files, and a verdict that did not pass.</summary>
    private static void StaleBuild(Scratch scratch, string id, params (string Path, string Content)[] files)
    {
        string wave = scratch.Git("branch --show-current").Trim();
        scratch.Git("switch -c cycle/" + id + "/build-unattended");

        foreach ((string path, string content) in files)
        {
            Scratch.Write(scratch.Root, path, content);
        }

        Scratch.Write(scratch.Root, ".sdlc/cycles/" + id + "/verify.md", Verify("fail"));
        scratch.Git("add -A");
        scratch.Git("commit -m \"Build " + id + " in an earlier run\"");
        scratch.Git("switch " + wave);
    }

    [TestMethod]
    public async Task A_wave_that_finds_a_blocker_parks_what_it_holds_up_finishes_what_runs_and_releases_the_rest()
    {
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second, Third);
        var processes = new Processes(blocked: Second, deferTo: "price-feed-retry");

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.AreEqual(RunWave.MergedState, ran.Items.Single(item => item.Item == First).State);
        Assert.AreEqual(SeriesStatus.ParkedState, ran.Items.Single(item => item.Item == Second).State, "Parked on the blocker, its plan kept.");
        Assert.AreEqual(new Opened("price-feed-retry", Second), ran.Record.Opened.Single());
        CollectionAssert.AreEqual(new[] { Third }, ran.Record.Released.ToArray(), "Nothing starts after a blocker is found: the blocker gets a wave of its own first.");
        Assert.IsEmpty(ran.Record.TakenOut);
        Assert.IsTrue(ran.MadeProgress);
    }

    [TestMethod]
    public async Task A_cycle_taken_out_with_no_verdict_says_so_and_keeps_why_what_to_answer_and_what_its_build_said()
    {
        // A real series took two cycles out 19 times between them as "did not pass its verification": neither build ever
        // reached a verdict, and each said exactly what a person had to decide, which nothing kept (D-249).
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(
            blocked: Second,
            noVerdict: true,
            said: "Cycle did not finish. Two spec cases describe behaviour the page does not have.",
            noteWhy: "Two spec cases describe behaviour the page does not have.",
            noteAsks: ["Drop criterion 1's unrouted-path case, or add a not-found page to the plan?"]);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        TakenOut taken = ran.Record.TakenOut.Single();
        StringAssert.Contains(taken.Reason, "Cycle " + Second + "'s build stopped before its verification, so it was not merged.");
        Assert.AreEqual("Two spec cases describe behaviour the page does not have.", taken.Why);
        CollectionAssert.AreEqual(new[] { "Drop criterion 1's unrouted-path case, or add a not-found page to the plan?" }, taken.Questions!.ToArray());
        StringAssert.Contains(taken.Said, "Cycle did not finish.");
        StringAssert.Contains(processes.Prompts.Single(prompt => prompt.Contains("--step stops", StringComparison.Ordinal)), "--note \"");

        WaveRecord reread = (await WaveRecord.Read(scratch.Root, Run, CancellationToken.None)).Value!;
        Assert.AreEqual(taken.Why, reread.TakenOut.Single().Why, "Kept in the wave's record, so a series' report reads it later.");

        string status = await WaveReport.Render(reread, scratch.Root, CancellationToken.None);
        StringAssert.Contains(status, "  Why: Two spec cases describe behaviour the page does not have.");
        StringAssert.Contains(status, "  A person answers: Drop criterion 1's unrouted-path case, or add a not-found page to the plan?");
    }

    [TestMethod]
    public async Task A_build_that_ends_with_its_evidence_current_and_no_verdict_is_started_again_and_merges()
    {
        // Every factory build of two real runs that recorded green evidence ended in the same minute and was taken out as
        // never reaching its verification (D-251).
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(blocked: Second, stopAtEvidence: true);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.IsEmpty(ran.Record.TakenOut);
        Assert.AreEqual(RunWave.MergedState, ran.Items.Single(item => item.Item == Second).State);
        Assert.AreEqual(2, processes.Prompts.Count(prompt => prompt.StartsWith("/sdlc:build " + Second, StringComparison.Ordinal)), "Started again, and not after it passed.");
    }

    [TestMethod]
    public async Task A_verdict_a_build_left_uncommitted_is_committed_and_the_cycle_merges()
    {
        // The wave reads the verdict from the branch, and a factory build that verified left verify.md uncommitted (D-251).
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(blocked: Second, verdictUncommitted: true);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.IsEmpty(ran.Record.TakenOut);
        Assert.AreEqual(RunWave.MergedState, ran.Items.Single(item => item.Item == Second).State);
        Assert.AreEqual(1, processes.Prompts.Count(prompt => prompt.StartsWith("/sdlc:build " + Second, StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task A_build_that_ends_on_a_blocked_verdict_remediation_still_works_is_started_again_and_merges()
    {
        // A factory build started again at verify adjudicated, found the verdict blocked, and ended before remediate (D-251).
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(blocked: Second, blockedThenPass: true);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.IsEmpty(ran.Record.TakenOut);
        Assert.AreEqual(RunWave.MergedState, ran.Items.Single(item => item.Item == Second).State);
        Assert.AreEqual(2, processes.Prompts.Count(prompt => prompt.StartsWith("/sdlc:build " + Second, StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task A_build_started_again_that_changes_nothing_is_not_started_a_third_time()
    {
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(blocked: Second, blockedThenIdle: true);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.AreEqual(Second, ran.Record.TakenOut.Single().Cycle);
        Assert.AreEqual(2, processes.Prompts.Count(prompt => prompt.StartsWith("/sdlc:build " + Second, StringComparison.Ordinal)), "A process that moved nothing ends the restarts.");
    }

    [TestMethod]
    public async Task A_build_that_ends_with_no_evidence_is_not_started_again()
    {
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        scratch.Wave(First, Second);
        var processes = new Processes(blocked: Second, noVerdict: true);

        RunWave.Response ran = await RunTheWave(scratch, processes, buffer: 1);

        Assert.AreEqual(Second, ran.Record.TakenOut.Single().Cycle);
        Assert.AreEqual(1, processes.Prompts.Count(prompt => prompt.StartsWith("/sdlc:build " + Second, StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task A_cycle_a_run_left_out_and_a_person_steered_since_is_taken_from_its_plan_branch_read_again_once_and_built()
    {
        // Series, steer, series (D-250): the cycle an earlier wave took out with questions comes back once a person changed
        // it on its plan branch, with what they changed, and nobody builds it by hand.
        const string Earlier = "20261121_0900_00";
        using var scratch = Scratch.Create("wave/" + Run, approval: "none");
        Scratch.Write(scratch.Root, ".sdlc/cycles/" + First + "/intent.md", "---\ncycle: " + First + "\n---\n\n# Totals\n");
        Scratch.Write(scratch.Root, ".sdlc/cycles/" + First + "/plan.md", "# plan\n");
        await (WaveRecord.Start(Earlier) with
        {
            Closed = TimeProvider.System.GetUtcNow().AddHours(-1),
            TakenOut = [new TakenOut(First, "Cycle stopped before its verification.", "cycle/" + First + "/build-unattended", false) { Questions = ["Drop the case?"] }],
        }).Write(scratch.Root, CancellationToken.None);
        scratch.Git("add -A");
        scratch.Git("commit -m \"Left out\"");

        RunWave.Response waiting = await RunTheWave(scratch, new Processes(), pool: [First]);
        Assert.IsEmpty(waiting.Record.Items, "Nobody answered: a wave never spends itself on it.");
        scratch.Git("rm -q -r .sdlc/waves/" + Run);
        scratch.Git("commit -q -m \"A fresh wave\"");

        scratch.Git("switch -c cycle/" + First + "/plan");
        scratch.Commit(".sdlc/cycles/" + First + "/plan.md", "# plan, the case dropped\n");
        scratch.Git("switch wave/" + Run);
        var processes = new Processes();

        RunWave.Response ran = await RunTheWave(scratch, processes, pool: [First]);

        Assert.AreEqual(SeriesItemKind.Steered, ran.Record.Items.Single().Kind);
        Assert.AreEqual(RunWave.MergedState, ran.Items.Single().State, string.Join(", ", processes.Prompts));
        string built = await File.ReadAllTextAsync(Path.Combine(scratch.Root, ".sdlc", "cycles", First, "plan.md"));
        Assert.AreEqual("# plan, the case dropped\n", built.ReplaceLineEndings("\n"), "What the person changed is what was built.");
        Assert.AreEqual(1, processes.Prompts.Count(prompt => prompt.Contains("--step plan --item " + First, StringComparison.Ordinal)), "Read again once, then built.");
        Assert.AreEqual(1, processes.Builds);
    }

    [TestMethod]
    public void A_wave_takes_only_the_ready_blockers_when_there_are_any_most_waited_on_first()
    {
        RunWave.PoolItem retry = new(SeriesItemKind.Successor, "retry", true, []);
        RunWave.PoolItem cache = new(SeriesItemKind.Successor, "cache", true, []);
        RunWave.PoolItem chart = new(SeriesItemKind.Successor, "chart", true, []);
        RunWave.PoolItem prices = new(SeriesItemKind.Successor, "prices", false, ["successor:retry"]);
        RunWave.PoolItem alerts = new(SeriesItemKind.Successor, "alerts", false, ["successor:prices"]);
        RunWave.PoolItem summary = new(SeriesItemKind.Successor, "summary", false, ["successor:cache"]);

        (WaveKind kind, IReadOnlyList<SeriesItem> items) = RunWave.Pick([retry, cache, chart, prices, alerts, summary], null);

        Assert.AreEqual(WaveKind.Blocker, kind);
        CollectionAssert.AreEqual(new[] { "retry", "cache" }, items.Select(item => item.Ref).ToArray(), "Retry unblocks two, cache one; chart blocks nothing and waits for a work wave.");
    }

    [TestMethod]
    public void A_wave_with_no_blocker_ready_takes_everything_ready_and_never_two_that_depend_on_each_other()
    {
        RunWave.PoolItem chart = new(SeriesItemKind.Successor, "chart", true, []);
        RunWave.PoolItem legend = new(SeriesItemKind.Parked, First, true, []);
        RunWave.PoolItem outside = new(SeriesItemKind.Successor, "outside", true, []);

        (WaveKind kind, IReadOnlyList<SeriesItem> items) = RunWave.Pick([chart, legend, outside], new HashSet<string>(["successor:chart", First], StringComparer.Ordinal));

        Assert.AreEqual(WaveKind.Work, kind);
        CollectionAssert.AreEqual(new[] { "chart", First }, items.Select(item => item.Ref).ToArray(), "Only what is in its pool.");
        Assert.IsEmpty(RunWave.Pick([new(SeriesItemKind.Successor, "later", false, ["successor:chart"])], null).Items, "Nothing ready takes nothing: a series ends there.");
    }

    [TestMethod]
    public void A_cycle_a_wave_took_out_reads_as_taken_out_though_its_files_still_read_as_planned()
    {
        using var workspace = CycleWorkspace.Create(First);
        workspace.WritePlan(proofs: 1);
        WaveRecord record = WaveRecord.Start(Run) with
        {
            Items = [new SeriesItem(SeriesItemKind.Approved, First, First)],
            TakenOut = [new TakenOut(First, "Cycle did not pass its verification.", "cycle/" + First + "/build-unattended", Pushed: true)],
        };

        Assert.AreEqual(SeriesStatus.TakenOutState, RunWave.StateOf(record, record.Items[0], workspace.Root));
        Assert.AreEqual(SeriesStatus.Planned, RunWave.StateOf(record with { TakenOut = [] }, record.Items[0], workspace.Root));
    }

    [TestMethod]
    public void A_series_wave_carries_the_cycles_of_its_list_planned_and_never_merged()
    {
        // A real series left 13 builds taken out on one shared cause, and 6 planned cycles no later wave would take: a
        // cycle already started is not a successor and, not parked, was on no list a wave picked from.
        using var workspace = CycleWorkspace.Create(First);
        workspace.WritePlan(proofs: 1);

        IReadOnlyList<RunWave.PoolItem> carried = RunWave.Carried([First, Second, "successor:chart"], workspace.Root);

        Assert.AreEqual(new RunWave.PoolItem(SeriesItemKind.Planned, First, true, []).Key, carried.Single().Key, "Planned and never merged; the cycle not here and the successor are not carried.");
        Assert.IsTrue(carried.Single().Ready);

        (WaveKind _, IReadOnlyList<SeriesItem> items) = RunWave.Pick(carried, new HashSet<string>([First], StringComparer.Ordinal));
        Assert.AreEqual(First, items.Single().Cycle, "Taken as its cycle, so the wave builds it rather than plans it.");
        Assert.AreEqual(SeriesStatus.Planned, RunWave.StateOf(WaveRecord.Start(Run), items.Single(), workspace.Root));
    }

    [TestMethod]
    public void The_runs_report_names_what_its_waves_took_out_found_and_could_not_plan()
    {
        WaveRecord wave = WaveRecord.Start(Run) with
        {
            TakenOut = [new TakenOut(Second, "Cycle " + Second + " conflicts with wave/" + Run + " in src/Totals.cs.", "cycle/" + Second + "/build-unattended", Pushed: true)],
            Opened = [new Opened("price-feed-retry", Third)],
            Stopped = [new Sdlc.Core.Runs.Stopped("successor:alerts", "a question only a person can answer")],
        };

        string text = RunReport.Render(new RunReport.Response(RunKind.Wave, Run, null, [], [], [], [wave]));

        StringAssert.Contains(text, "### Taken out");
        StringAssert.Contains(text, "- **" + Second + "**\n  - Taken out once. Cycle " + Second + " conflicts with wave/" + Run + " in src/Totals.cs.\n  - Branch: cycle/" + Second + "/build-unattended, pushed.\n");
        StringAssert.Contains(text, "### Blockers found");
        StringAssert.Contains(text, "- successor:price-feed-retry: " + Third + " waits on it.");
        StringAssert.Contains(text, "### Needs a person");
    }

    [TestMethod]
    public async Task A_wave_record_reads_back_and_a_new_wave_has_two_cycles_in_progress_at_once()
    {
        using var scratch = Scratch.Create("wave/" + Run);

        Assert.IsNull((await WaveRecord.Read(scratch.Root, Run, CancellationToken.None)).Value);
        Assert.AreEqual(2, WaveRecord.Start(Run).Buffer);

        await (WaveRecord.Start(Run, 1) with { Kind = WaveKind.Blocker, Released = ["successor:chart"] }).Write(scratch.Root, CancellationToken.None);
        WaveRecord read = (await WaveRecord.Read(scratch.Root, Run, CancellationToken.None)).Value!;

        Assert.AreEqual(1, read.Buffer);
        Assert.AreEqual(WaveKind.Blocker, read.Kind);
        Assert.AreEqual("successor:chart", read.Released.Single());
    }

    [TestMethod]
    public async Task A_note_says_why_in_one_line_asks_at_most_five_questions_and_is_read_back_only_for_its_cycle()
    {
        using var workspace = CycleWorkspace.Create(First);
        string note = Path.Combine(workspace.Root, "note.json");
        using var gate = Gate.For(workspace.Root);

        Result<WaveNote.Response> bare = await gate.Send<WaveNote.Command, WaveNote.Response>(new WaveNote.Command(workspace.Cycle.Id, note, "  ", []));
        Result<WaveNote.Response> many = await gate.Send<WaveNote.Command, WaveNote.Response>(
            new WaveNote.Command(workspace.Cycle.Id, note, "Why.", [.. Enumerable.Range(1, WaveNote.MostQuestions + 1).Select(n => "Question " + n + "?")]));

        StringAssert.Contains(bare.Errors[0].Message, "Why could it not pass?");
        StringAssert.Contains(many.Errors[0].Message, "at most 5");
        Assert.IsFalse(File.Exists(note), "Nothing written on a refusal.");

        Result<WaveNote.Response> written = await gate.Send<WaveNote.Command, WaveNote.Response>(
            new WaveNote.Command(workspace.Cycle.Id, note, "Two spec cases\n  describe what the page does not do.", ["Drop the case, or plan the page?", " "]));

        Assert.IsTrue(written.IsSuccess, string.Join("; ", written.Errors.Select(e => e.Message)));
        WaveNote.Response read = (await WaveNote.Read(note, workspace.Cycle.Id, CancellationToken.None))!;
        Assert.AreEqual("Two spec cases describe what the page does not do.", read.Why, "One line.");
        CollectionAssert.AreEqual(new[] { "Drop the case, or plan the page?" }, read.Questions.ToArray(), "An empty question is no question.");
        Assert.IsTrue(CycleId.TryParse(Second, out CycleId? other));
        Assert.IsNull(await WaveNote.Read(note, other.Value, CancellationToken.None), "A note for another cycle is not this one's.");
    }

    [TestMethod]
    public async Task A_blocker_a_wave_finds_is_a_successor_that_blocks_its_cycle_parked_on_it_once()
    {
        using var workspace = CycleWorkspace.Create(First);
        workspace.WritePlan(proofs: 1);
        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<Sdlc.Core.Git.IRepository>(new FakeRepository()));

        Result<WaveDefer.Response> deferred = await gate.Send<WaveDefer.Command, WaveDefer.Response>(
            new WaveDefer.Command(workspace.Cycle.Id, "price-feed-retry", "Retry a failed call to the price feed", "The chart cannot load prices while the feed drops one call in five."));

        Assert.IsTrue(deferred.IsSuccess, string.Join("; ", deferred.Errors.Select(e => e.Message)));
        Successor blocker = Successor.Parse("price-feed-retry", await File.ReadAllTextAsync(Path.Combine(workspace.Root, deferred.Value.Successor))).Value;
        CollectionAssert.AreEqual(new[] { workspace.Cycle.Id }, blocker.Blocks!.ToArray());
        Assert.IsEmpty(blocker.Succeeds, "It waits on nothing, so it is ready at once.");
        StringAssert.Contains(await File.ReadAllTextAsync(Parked.PathOf(workspace.Cycle)), "waits_on: successor:price-feed-retry");

        File.Delete(Parked.PathOf(workspace.Cycle));
        Result<WaveDefer.Response> again = await gate.Send<WaveDefer.Command, WaveDefer.Response>(
            new WaveDefer.Command(workspace.Cycle.Id, "another", "Something else", "Why"));

        Assert.IsTrue(again.IsFailed, "A cycle gets one new blocker; a second needs a person.");
        StringAssert.Contains(again.Errors[0].Message, "a second needs a person");
    }

    [TestMethod]
    public async Task A_series_starts_a_wave_merges_what_it_carried_keeps_its_test_run_and_ends_when_a_wave_takes_nothing()
    {
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None).Write());
        var waves = new StandInWaves();
        var processes = new Processes();

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));

        Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));
        Assert.IsNull(driven.Value.Stopped, driven.Value.Stopped);
        Assert.AreEqual(2, waves.Started, "One wave that carried work, then one that found nothing to take.");

        SeriesWave wave = driven.Value.Record.Waves.Single();
        Assert.IsNotNull(wave.Done);
        Assert.AreEqual(First, wave.Items.Single().Cycle, "What the wave carried is copied into the series' record.");
        Assert.IsTrue(File.Exists(Path.Combine(scratch.Root, "src", "Wave.cs")), "The wave merged into the series' branch.");

        MergeRun? evidence = (await MergeEvidence.Read(scratch.Root, RunKind.Series, Run, CancellationToken.None)).Value;
        Assert.IsNotNull(evidence, "The series had not moved, so the wave's last test run stands for it.");
        Assert.AreEqual(scratch.Git("log --merges -1 --format=%H").Trim(), evidence.Head, "Named for the series' own merge commit.");
        Assert.AreEqual(RunPullRequest.Prompt, processes.Prompts.Single(), "Then one pull request.");
    }

    [TestMethod]
    public async Task A_wave_past_its_time_limit_starts_nothing_and_pauses_open_and_running_it_again_takes_it_up()
    {
        // D-252: a run out of time pauses rather than release what it never started, so the series stays open and a rerun
        // continues it.
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First, Second);
        var processes = new Processes();

        RunWave.Response paused = await RunTheWave(scratch, processes, until: TimeProvider.System.GetUtcNow());

        Assert.IsNull(paused.Record.Closed, "Paused, not closed.");
        Assert.IsNotNull(paused.Record.Paused);
        Assert.AreEqual(0, processes.Builds, "Nothing starts once the time is up.");
        Assert.IsEmpty(paused.Record.Released, "Nothing is released: the wave takes it up when it runs again.");
        Assert.IsNotNull((await WaveRecord.Read(scratch.Root, Run, CancellationToken.None)).Value!.Paused, "The pause is in its record.");

        RunWave.Response again = await RunTheWave(scratch, processes);

        Assert.IsNotNull(again.Record.Closed);
        Assert.IsNull(again.Record.Paused, "Taken up, the pause is over.");
        Assert.AreEqual(2, again.Merged);
    }

    [TestMethod]
    public async Task A_build_running_through_the_runs_wind_down_is_stopped_at_the_last_margin_and_the_wave_pauses()
    {
        // A real factory run was killed at its limit with a build in hand: the wave started before the wind-down and only
        // looked at the clock when a step landed, and its one build ran past the end (D-257).
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First);
        var processes = new Processes(hangs: First);
        var clock = new SkippingClock(processes.Building);
        List<RunEvent> heard = [];

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<ISuiteRunner>(new Suite());
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<TimeProvider>(clock);
        });

        Task<Result<RunWave.Response>> running = gate.Send<RunWave.Command, RunWave.Response>(
            new RunWave.Command(Run, "/plugin", null, null, new Heard(heard), Until: clock.GetUtcNow().AddHours(6)));
        Assert.AreSame(running, await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(60))), "The wave never heard the time limit while its build ran.");
        Result<RunWave.Response> ran = await running;

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(e => e.Message)));
        Assert.AreEqual(1, processes.Builds, "The build started before the wind-down.");
        Assert.IsNotNull(ran.Value.Record.Paused, "Out of time with a build in hand, the wave pauses to be run again.");
        Assert.IsNull(ran.Value.Record.Closed);
        Assert.IsTrue(heard.Any(e => e.Message.Contains("time limit is near", StringComparison.Ordinal)), "The wind-down is told as it passes.");
        Assert.IsTrue(heard.Any(e => e.Message.Contains("stopping cycle " + First, StringComparison.Ordinal)), "The build is stopped at the last margin, and said so.");
    }

    [TestMethod]
    public async Task Finishing_a_wave_closes_it_where_it_stands_releasing_what_was_never_built_and_leaving_a_build_on_its_branch()
    {
        // D-252: cut short, nothing new starts; a cycle never built goes back to the list, and one whose build reached no
        // merge is taken out with nothing to ask, so the next series takes it up where it stopped (D-250).
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First, Second);
        scratch.Git("branch cycle/" + Second + "/build-unattended");
        var processes = new Processes();

        RunWave.Response finished = await RunTheWave(scratch, processes, finish: true);

        Assert.IsNotNull(finished.Record.Closed);
        Assert.AreEqual(0, processes.Builds, "Finishing starts nothing.");
        CollectionAssert.AreEqual(new[] { First }, finished.Record.Released.ToArray());
        TakenOut left = finished.Record.TakenOut.Single();
        Assert.AreEqual(Second, left.Cycle);
        StringAssert.Contains(left.Reason, "finished before");
        Assert.IsNull(left.Questions, "Nothing to ask: the next series takes it.");
    }

    [TestMethod]
    public async Task A_series_out_of_time_pauses_open_blocks_a_second_series_and_finishing_it_opens_its_pull_request()
    {
        // D-252: paused, it is open until it is continued or finished; a second series would build the same work.
        using var scratch = Scratch.Create("series/" + Run);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None).Write());
        var waves = new StandInWaves();
        var processes = new Processes();

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        DriveSeries.Response paused = (await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin", Until: TimeProvider.System.GetUtcNow()))).Value;

        Assert.IsTrue(paused.Paused);
        Assert.IsNull(paused.Stopped, "A pause is not a stop.");
        Assert.AreEqual(0, waves.Started, "No wave starts once the time is up.");
        Assert.IsEmpty(processes.Prompts, "No pull request: the series is still open.");
        Assert.IsNotNull((await SeriesRecord.Read(scratch.Root, Run, CancellationToken.None)).Value.Paused);

        Result<StartSeries.Response> second = await gate.Send<StartSeries.Command, StartSeries.Response>(new StartSeries.Command());
        Assert.IsTrue(second.IsFailed, "One open series at a time.");
        StringAssert.Contains(second.Errors[0].Message, "'sdlc series finish " + Run + "'");

        DriveSeries.Response finished = (await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin", Finish: true))).Value;

        Assert.IsFalse(finished.Paused);
        Assert.IsNull(finished.Record.Paused, "Finished, it is no longer open.");
        Assert.AreEqual(0, waves.Started, "Finishing starts no wave.");
        Assert.AreEqual(RunPullRequest.Prompt, processes.Prompts.Single(), "It opens the pull request for what it has.");
    }

    [TestMethod]
    public async Task A_build_a_usage_limit_stopped_is_built_again_once_the_limit_resets_and_the_wait_is_recorded()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First, Second);
        var processes = new HostOut(limited: 1);
        List<RunEvent> heard = [];

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<ISuiteRunner>(new Suite());
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<TimeProvider>(new SkippingClock());
        });

        Result<RunWave.Response> ran = await gate.Send<RunWave.Command, RunWave.Response>(new RunWave.Command(Run, "/plugin", null, null, new Heard(heard)));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(e => e.Message)));
        Assert.IsNotNull(ran.Value.Record.Closed, "A limit waited out is not a stop.");
        Assert.AreEqual(2, ran.Value.Merged, string.Join("; ", ran.Value.Items.Select(item => item.Item + "=" + item.State)));
        Assert.AreEqual(0, ran.Value.Record.TakenOut.Count, "A build the host would not run is never taken out on its account.");
        Assert.AreEqual(0, ran.Value.Record.Stopped.Count);
        Assert.AreEqual(3, processes.Builds, "The build the limit stopped ran again.");
        RunAlert alert = ran.Value.Record.Alerts!.Single();
        Assert.AreEqual(RunEventLevel.Error, alert.Level);
        StringAssert.Contains(alert.Message, "usage limit");
        StringAssert.Contains(alert.Message, "Waiting until");
        Assert.IsTrue(heard.Any(e => e.Level == RunEventLevel.Error && e.Message.Contains("usage limit", StringComparison.Ordinal)), "The person hears it as it happens.");
    }

    [TestMethod]
    public async Task A_host_no_wait_mends_stops_the_wave_partway_and_says_why()
    {
        using var scratch = Scratch.Create("wave/" + Run);
        scratch.Wave(First);
        var processes = new HostOut(limited: 0, signedOut: true);

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<ISuiteRunner>(new Suite());
            services.AddSingleton<IAgentProcess>(processes);
            services.AddSingleton<TimeProvider>(new SkippingClock());
        });

        Result<RunWave.Response> ran = await gate.Send<RunWave.Command, RunWave.Response>(new RunWave.Command(Run, "/plugin"));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(e => e.Message)));
        Assert.IsNull(ran.Value.Record.Closed, "Stopped partway, so running it again takes up what was left.");
        Assert.AreEqual(0, ran.Value.Record.TakenOut.Count);
        StringAssert.Contains(ran.Value.Record.Alerts![^1].Message, "stopped partway");
        StringAssert.Contains(ran.Value.Record.Alerts![^1].Message, "Please run /login");
    }

    [TestMethod]
    public async Task A_series_hands_no_later_wave_an_item_an_earlier_wave_could_not_plan()
    {
        using var scratch = Scratch.Create("series/" + Run);
        SeriesRecord series = SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Successor, "stuck", 1)]);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, series.Write());
        var waves = new StoppingWaves();

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(new Processes());
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));

        Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));
        Assert.AreEqual(2, waves.Pools.Count, "One wave stopped the item; the next was not handed it, took nothing, and the series ended.");
        CollectionAssert.Contains(waves.Pools[0].ToList(), "successor:stuck");
        CollectionAssert.DoesNotContain(waves.Pools[1].ToList(), "successor:stuck", "An item stops once in a series: it waits for a person.");
    }

    [TestMethod]
    public async Task A_series_takes_a_cycle_back_once_after_a_wave_took_it_out_and_not_again()
    {
        using var scratch = Scratch.Create("series/" + Run);
        SeriesRecord series = SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Planned, First, 1)]);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, series.Write());

        // Its build was judged: a verdict that did not pass is on its branch.
        Scratch.Run(scratch.Root, "switch -c cycle/" + First + "/build-unattended");
        scratch.Commit(".sdlc/cycles/" + First + "/verify.md", Verify("blocked"));
        Scratch.Run(scratch.Root, "switch series/" + Run);
        var waves = new TakingOutWaves();

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(new Processes());
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));

        Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));
        Assert.AreEqual(3, waves.Pools.Count, "Taken out, taken back once and taken out again, then left out: the third wave took nothing.");
        CollectionAssert.Contains(waves.Pools[1].ToList(), First, "What stopped it may have been mended since: one more try.");
        CollectionAssert.DoesNotContain(waves.Pools[2].ToList(), First, "Taken out twice, it stays out, so no series takes it back for ever.");
    }

    [TestMethod]
    public async Task A_build_that_never_reached_a_verdict_spends_no_try_and_a_wave_of_only_those_ends_the_series()
    {
        // A real series' builds all stopped once Docker would not start: each was taken out with no verdict, twice over.
        using var scratch = Scratch.Create("series/" + Run);
        SeriesRecord series = SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Planned, First, 1)]);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, series.Write());
        var waves = new TakingOutWaves();

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(new Processes());
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        for (int run = 1; run <= 3; run++)
        {
            Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));
            Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));

            // Each run: the wave that judged nothing, then one that finds the cycle left off and nothing else to take.
            Assert.AreEqual(run * 2, waves.Pools.Count, "A wave that judged nothing moved nothing on: the run never takes it back again.");
            CollectionAssert.Contains(waves.Pools[^2].ToList(), First, "Run again once what stopped it is mended, it is tried again.");
            CollectionAssert.DoesNotContain(waves.Pools[^1].ToList(), First, "Left off the rest of the run that took it out unjudged (D-253).");
        }
    }

    [TestMethod]
    public async Task A_wave_that_moved_nothing_on_leaves_its_cycles_off_and_the_series_goes_on_to_what_else_is_ready()
    {
        // A real series' blocker wave took out its three cycles unjudged and ended there, never taking 22 ready items.
        using var scratch = Scratch.Create("series/" + Run);
        SeriesRecord series = SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Planned, First, 1), new SeriesScopeItem(SeriesItemKind.Planned, Second, 2)]);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, series.Write());
        var waves = new OneAtATimeWaves(passing: [Second]);

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(new Processes());
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));

        Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));
        Assert.AreEqual(3, waves.Pools.Count, "The wave that got nowhere, the one that merged, and one that found nothing more.");
        CollectionAssert.DoesNotContain(waves.Pools[1].ToList(), First, "Its cycle is left off the rest of the run.");
        CollectionAssert.Contains(waves.Pools[1].ToList(), Second, "The series goes on to what else is ready.");
        RunAlert alert = driven.Value.Record.Alerts!.Single();
        Assert.AreEqual(RunEventLevel.Warning, alert.Level);
        StringAssert.Contains(alert.Message, First, "The report names what was left off, so its absence never reads as never listed.");
    }

    [TestMethod]
    public async Task Two_waves_in_a_row_that_moved_nothing_on_end_the_series()
    {
        // The host D-248 met: Docker gone, every build stops at once. The series must still end, not grind its list.
        using var scratch = Scratch.Create("series/" + Run);
        SeriesRecord series = SeriesRecord.Start(Run, DateTimeOffset.UnixEpoch, ApprovalRequirement.None)
            .WithScope([new SeriesScopeItem(SeriesItemKind.Planned, First, 1), new SeriesScopeItem(SeriesItemKind.Planned, Second, 2), new SeriesScopeItem(SeriesItemKind.Planned, Third, 3)]);
        scratch.Commit(SeriesRecord.RelativeDirectory(Run) + "/" + SeriesRecord.FileName, series.Write());
        var waves = new OneAtATimeWaves(passing: []);

        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<IWaveRunner>(waves);
            services.AddSingleton<IAgentProcess>(new Processes());
            services.AddSingleton<ISuiteRunner>(new Suite());
        });

        Result<DriveSeries.Response> driven = await gate.Send<DriveSeries.Command, DriveSeries.Response>(new DriveSeries.Command(Run, "/plugin"));

        Assert.IsTrue(driven.IsSuccess, string.Join("; ", driven.Errors.Select(e => e.Message)));
        Assert.AreEqual(2, waves.Pools.Count, "The second wave in a row that judged nothing ends it, with the third item never started.");
    }

    private static async Task<MergeIntoRun.Response> Merge(Scratch scratch, Suite? suite, string cycle, RunKind kind = RunKind.Series)
    {
        // No stand-in is the runner every solution is given: its own suite_command, or the native build and runner.
        using var gate = Gate.For(scratch.Root, suite is null ? null : services => services.AddSingleton<ISuiteRunner>(suite));

        Result<MergeIntoRun.Response> merged = await gate.Send<MergeIntoRun.Command, MergeIntoRun.Response>(
            new MergeIntoRun.Command(kind, Run, "cycle/" + cycle + "/build-unattended", "cycle " + cycle));

        Assert.IsTrue(merged.IsSuccess, string.Join("; ", merged.Errors.Select(e => e.Message)));
        return merged.Value;
    }

    private static async Task<RunWave.Response> RunTheWave(Scratch scratch, Processes processes, int? buffer = null, IReadOnlyList<string>? pool = null, DateTimeOffset? until = null, bool finish = false)
    {
        using var gate = Gate.For(scratch.Root, services =>
        {
            services.AddSingleton<ISuiteRunner>(new Suite());
            services.AddSingleton<IAgentProcess>(processes);
        });

        Result<RunWave.Response> ran = await gate.Send<RunWave.Command, RunWave.Response>(new RunWave.Command(Run, "/plugin", pool, buffer, Until: until, Finish: finish));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(e => e.Message)));
        return ran.Value;
    }

    private static string Verify(string outcome) => "---\ncycle: x\noutcome: " + outcome + "\n---\n\n## Criteria\n\n1. Met.\n";

    /// <summary>A verify round with one blocking finding standing, as an unmet criterion leaves it.</summary>
    private static string VerifyRound(string id) =>
        "{\"cycle\":\"" + id + "\",\"artifact\":\"verify.md\",\"interrogated_at\":\"2026-12-20T05:33:30Z\",\"round\":1,\"findings\":[{\"id\":\"F_01\",\"severity\":\"blocking\",\"disposition\":\"open\",\"cites\":{\"id\":\"CON_06\",\"heading\":\"a criterion is proven\"},\"statement\":\"criterion 2 is not proven.\",\"locus\":\"criterion 2\",\"remedy\":\"assert the position.\"}]}\n";

    /// <summary>A results file reporting two tests, passing unless named as failing.</summary>
    private static string Trx(string? failing) => $"""
        <?xml version="1.0" encoding="utf-8"?>
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testName="Thing.Tests.Rolls_within_range" outcome="Passed" />
            <UnitTestResult testName="Thing.Tests.Totals_add_up" outcome="{(failing == "Thing.Tests.Totals_add_up" ? "Failed" : "Passed")}" />
          </Results>
        </TestRun>
        """;

    /// <summary>A suite that reports two tests, passing unless named as failing, in a results file of its own.</summary>
    private sealed class Suite(string? failing = null) : ISuiteRunner
    {
        private int runs;

        public int Runs => runs;

        public async Task<SuiteRun> Run(string workingDirectory, string resultsDirectory, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref runs);
            Directory.CreateDirectory(resultsDirectory);
            string file = Path.Combine(resultsDirectory, "run.trx");
            await File.WriteAllTextAsync(file, Trx(failing), cancellationToken);

            return new SuiteRun(true, [file], string.Empty);
        }
    }

    /// <summary>
    /// Every process a wave starts: a cycle's build writes a file and a verdict on its branch; judging a stop parks the
    /// cycle on a blocker, as <c>sdlc wave defer</c> would, when told to; planning a successor opens its cycle and writes
    /// its plan, when told which cycle; anything else does nothing.
    /// </summary>
    private sealed class Processes(string? blocked = null, string? deferTo = null, string? planAs = null, bool stopPlanning = false, bool noVerdict = false, string? said = null, string? noteWhy = null, IReadOnlyList<string>? noteAsks = null, bool stopAtEvidence = false, bool verdictUncommitted = false, bool blockedThenPass = false, bool blockedThenIdle = false, bool planOnRestart = false, string? hangs = null) : IAgentProcess
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> prompts = new();
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> stops = new();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> started = new();
        private int running;
        private int most;
        private int builds;
        private readonly TaskCompletionSource building = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Most => most;

        public int Builds => builds;

        /// <summary>Done once the first build has started.</summary>
        public Task Building => building.Task;

        public IReadOnlyList<string> Prompts => [.. prompts];

        /// <summary>What each judge of a stop was handed to read.</summary>
        public IReadOnlyList<string> Stops => [.. stops];

        public async Task<AgentExit> Run(AgentLaunch launch, CancellationToken cancellationToken)
        {
            string prompt = launch.Arguments[launch.Arguments.ToList().IndexOf("-p") + 1];
            prompts.Enqueue(prompt);

            if (prompt.Contains("--step stops", StringComparison.Ordinal))
            {
                int from = prompt.IndexOf("--stops \"", StringComparison.Ordinal) + "--stops \"".Length;
                stops.Enqueue(await File.ReadAllTextAsync(prompt[from..prompt.IndexOf('"', from)], cancellationToken));
            }

            // A judge that leaves the cycle to be taken out writes the note the wave named, as sdlc wave note does.
            if (prompt.Contains("--step stops", StringComparison.Ordinal) && noteWhy is not null)
            {
                string cycle = prompt.Split(' ')[prompt.Split(' ').ToList().IndexOf("--cycle") + 1];
                string note = prompt[(prompt.IndexOf("--note \"", StringComparison.Ordinal) + "--note \"".Length)..].TrimEnd('"');
                await File.WriteAllTextAsync(note, System.Text.Json.JsonSerializer.Serialize(new { cycle, why = noteWhy, questions = noteAsks ?? [] }), cancellationToken);
                return new AgentExit(0, false, null);
            }

            if (prompt.Contains("--step stops", StringComparison.Ordinal) && deferTo is not null)
            {
                string cycle = prompt.Split(' ')[prompt.Split(' ').ToList().IndexOf("--cycle") + 1];
                Scratch.Write(launch.WorkingDirectory, ".sdlc/successors/" + deferTo + ".md", "---\nblocks: " + cycle + "\n---\n\n# Retry\n\n## Outcome\n\nRetry.\n\n## Why\n\nThe feed drops calls.\n");
                Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + cycle + "/parked.md", new Parked([new SuccessorReference(null, deferTo)], null, "Needs the retry first.").Text());
                return new AgentExit(0, false, null);
            }

            if (prompt.Contains("--step plan --item successor:", StringComparison.Ordinal) && planAs is not null)
            {
                string slug = prompt[(prompt.IndexOf("--item successor:", StringComparison.Ordinal) + "--item successor:".Length)..].Trim();
                Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + planAs + "/intent.md", "---\nlead: successor:" + slug + "\n---\n\n# intent\n");

                if (!stopPlanning)
                {
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + planAs + "/plan.md", "# plan\n");
                }

                return new AgentExit(0, false, null);
            }

            // Started again on the cycle a planning step opened, to-plan writes its plan.
            if (planOnRestart && planAs is not null && prompt.EndsWith("--step plan --item " + planAs, StringComparison.Ordinal))
            {
                Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + planAs + "/plan.md", "# plan\n");
                return new AgentExit(0, false, null);
            }

            if (!prompt.StartsWith("/sdlc:build ", StringComparison.Ordinal))
            {
                return new AgentExit(0, false, null);
            }

            Interlocked.Increment(ref builds);
            building.TrySetResult();
            int now = Interlocked.Increment(ref running);
            InterlockedMax(ref most, now);

            try
            {
                string id = prompt.Split(' ')[1];

                await Task.Delay(300, cancellationToken);

                // A build longer than the run has left, as one ran past a factory run's limit: it ends only when stopped.
                if (id == hangs)
                {
                    Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
                    Scratch.Run(launch.WorkingDirectory, "add -A");
                    Scratch.Run(launch.WorkingDirectory, "commit -m \"Code " + id + "\"");
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                }

                int run = id == blocked ? started.AddOrUpdate(id, 1, (_, count) => count + 1) : 1;

                // A build that records its evidence for the code it wrote and ends there, as a factory build did; started
                // again, it verifies.
                if (stopAtEvidence && id == blocked && run == 1)
                {
                    Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
                    Scratch.Run(launch.WorkingDirectory, "add -A");
                    Scratch.Run(launch.WorkingDirectory, "commit -m \"Code " + id + "\"");
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/evidence/head.sha", Scratch.Run(launch.WorkingDirectory, "rev-parse HEAD").Trim() + "\n");
                    Scratch.Run(launch.WorkingDirectory, "add -A");
                    Scratch.Run(launch.WorkingDirectory, "commit -m \"Evidence " + id + "\"");
                    return new AgentExit(0, false, null) { Said = "Evidence recorded." };
                }

                // A build that verifies and ends with its verdict uncommitted, as a factory build did.
                if (verdictUncommitted && id == blocked)
                {
                    Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
                    Scratch.Run(launch.WorkingDirectory, "add -A");
                    Scratch.Run(launch.WorkingDirectory, "commit -m \"Code " + id + "\"");
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/verify.md", Verify("pass"));
                    return new AgentExit(0, false, null) { Said = "Verified." };
                }

                // A build whose verdict is blocked with a finding standing, ending before remediate as a factory build did;
                // started again, it remediates and passes, or does nothing at all.
                if ((blockedThenPass || blockedThenIdle) && id == blocked)
                {
                    if (run > 1 && blockedThenIdle)
                    {
                        return new AgentExit(0, false, null) { Said = "Remediate runs next." };
                    }

                    Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/verify.md", Verify(run == 1 ? "blocked" : "pass"));
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/findings/verify.r1.json", VerifyRound(id));
                    Scratch.Run(launch.WorkingDirectory, "add -A");
                    Scratch.Run(launch.WorkingDirectory, "commit -m \"Verdict " + id + "\"");
                    return new AgentExit(0, false, null) { Said = "Remediate runs next." };
                }

                Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
                if (!(noVerdict && id == blocked))
                {
                    Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/verify.md", Verify(id == blocked && !stopAtEvidence ? "blocked" : "pass"));
                }

                Scratch.Run(launch.WorkingDirectory, "add -A");
                Scratch.Run(launch.WorkingDirectory, "commit -m \"Build " + id + "\"");

                return new AgentExit(0, false, null) { Said = id == blocked ? said : null };
            }
            finally
            {
                Interlocked.Decrement(ref running);
            }
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int seen;

            do
            {
                seen = target;

                if (value <= seen)
                {
                    return;
                }
            }
            while (Interlocked.CompareExchange(ref target, value, seen) != seen);
        }
    }

    /// <summary>
    /// A wave as the series sees it: the first carries one cycle's code and its merge evidence on its branch and closes;
    /// the next takes nothing.
    /// </summary>
    private sealed class StandInWaves : IWaveRunner
    {
        private int started;

        public int Started => started;

        public async Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken)
        {
            int number = Interlocked.Increment(ref started);
            WaveRecord record = WaveRecord.Start(command.Id) with { Closed = DateTimeOffset.UnixEpoch };

            if (number == 1)
            {
                record = record with { Items = [new SeriesItem(SeriesItemKind.Successor, "wave-work", null)] };
                Scratch.Write(worktree, "src/Wave.cs", "public static class Wave { }\n");
                Scratch.Write(worktree, MergeEvidence.RelativeDirectory(RunKind.Wave, command.Id) + "/head.sha", "0000000000000000000000000000000000000000\n");
                Scratch.Write(worktree, MergeEvidence.RelativeDirectory(RunKind.Wave, command.Id) + "/tests.json", "{\"cycle\":null,\"ran_at\":null,\"tests\":[]}\n");
            }

            await record.Write(worktree, cancellationToken);
            Scratch.Run(worktree, "add -A");
            Scratch.Run(worktree, "commit -m \"Wave\"");

            return Result.Ok(new RunWave.Response(
                record,
                [.. record.Items.Select(item => new RunWave.ItemState(WaveRecord.KeyOf(item), First, RunWave.MergedState))]));
        }
    }

    /// <summary>
    /// A host that is out: the first builds it is asked for end on a usage limit having done nothing, or every one ends
    /// signed out; the rest build and pass as <see cref="Processes"/> does.
    /// </summary>
    private sealed class HostOut(int limited, bool signedOut = false) : IAgentProcess
    {
        private int calls;
        private int builds;

        public int Builds => builds;

        public async Task<AgentExit> Run(AgentLaunch launch, CancellationToken cancellationToken)
        {
            string prompt = launch.Arguments[launch.Arguments.ToList().IndexOf("-p") + 1];

            if (!prompt.StartsWith("/sdlc:build ", StringComparison.Ordinal))
            {
                return new AgentExit(0, false, null);
            }

            Interlocked.Increment(ref builds);

            if (signedOut)
            {
                return new AgentExit(1, false, "claude exited 1 and said nothing.") { Said = "Invalid API key · Please run /login" };
            }

            if (Interlocked.Increment(ref calls) <= limited)
            {
                return new AgentExit(1, false, "claude exited 1 and said nothing.") { Said = "You've hit your limit · resets 3am (UTC)" };
            }

            string id = prompt.Split(' ')[1];
            await Task.Delay(50, cancellationToken);
            Scratch.Write(launch.WorkingDirectory, "src/" + id + ".cs", "public static class C" + id + " { }\n");
            Scratch.Write(launch.WorkingDirectory, ".sdlc/cycles/" + id + "/verify.md", Verify("pass"));
            Scratch.Run(launch.WorkingDirectory, "add -A");
            Scratch.Run(launch.WorkingDirectory, "commit -m \"Build " + id + "\"");
            return new AgentExit(0, false, null);
        }
    }

    /// <summary>
    /// A clock whose waits end at once, moving its time on by each wait, so a limit is waited out in no time -- or, given a
    /// task, once that task is done, so time only passes after what the test needs to have started.
    /// </summary>
    private sealed class SkippingClock(Task? from = null) : TimeProvider
    {
        private readonly DateTimeOffset start = new(2026, 11, 29, 2, 54, 0, TimeSpan.Zero);
        private long skipped;

        public override DateTimeOffset GetUtcNow() => start.AddTicks(Interlocked.Read(ref skipped));

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (from is { IsCompleted: false } && dueTime > TimeSpan.Zero && dueTime != Timeout.InfiniteTimeSpan)
            {
                ITimer held = System.CreateTimer(callback, state, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                from.ContinueWith(_ => Skip(held, dueTime), TaskScheduler.Default);
                return held;
            }

            if (dueTime > TimeSpan.Zero && dueTime != Timeout.InfiniteTimeSpan)
            {
                Interlocked.Add(ref skipped, dueTime.Ticks);
            }

            return System.CreateTimer(callback, state, dueTime == Timeout.InfiniteTimeSpan ? dueTime : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }

        private void Skip(ITimer held, TimeSpan dueTime)
        {
            Interlocked.Add(ref skipped, dueTime.Ticks);
            held.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
    }

    private sealed class Heard(List<RunEvent> heard) : IProgress<RunEvent>
    {
        public void Report(RunEvent value)
        {
            lock (heard)
            {
                heard.Add(value);
            }
        }
    }

    /// <summary>
    /// Waves that take everything in their pool and could plan none of it, as when a host is out and every planning ends
    /// at once; each pool it was handed is kept.
    /// </summary>
    private sealed class StoppingWaves : IWaveRunner
    {
        public List<IReadOnlyList<string>> Pools { get; } = [];

        public async Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken)
        {
            Pools.Add(command.Pool ?? []);

            if (Pools.Count > 5)
            {
                return Result.Fail<RunWave.Response>("The series kept starting waves.");
            }

            List<SeriesItem> items = [.. (command.Pool ?? []).Select(key => new SeriesItem(SeriesItemKind.Successor, key["successor:".Length..], null))];
            WaveRecord record = WaveRecord.Start(command.Id) with
            {
                Closed = DateTimeOffset.UnixEpoch,
                Items = items,
                Stopped = [.. items.Select(item => new Stopped(WaveRecord.KeyOf(item), "claude exited 1 and said nothing."))],
            };

            await record.Write(worktree, cancellationToken);
            Scratch.Run(worktree, "add -A");
            Scratch.Run(worktree, "commit -m \"Wave\"");

            return Result.Ok(new RunWave.Response(record, [.. items.Select(item => new RunWave.ItemState(WaveRecord.KeyOf(item), null, RunWave.StoppedState))]));
        }
    }

    /// <summary>A wave that takes every cycle in its pool and takes each one out.</summary>
    private sealed class TakingOutWaves : IWaveRunner
    {
        public List<IReadOnlyList<string>> Pools { get; } = [];

        public async Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken)
        {
            Pools.Add(command.Pool ?? []);

            if (Pools.Count > 5)
            {
                return Result.Fail<RunWave.Response>("The series kept starting waves.");
            }

            List<SeriesItem> items = [.. (command.Pool ?? []).Where(key => CycleId.TryParse(key, out _)).Select(key => new SeriesItem(SeriesItemKind.Planned, key, key))];
            WaveRecord record = WaveRecord.Start(command.Id) with
            {
                Closed = DateTimeOffset.UnixEpoch,
                Items = items,
                TakenOut = [.. items.Select(item => new TakenOut(item.Ref, "Cycle did not pass its verification.", "cycle/" + item.Ref + "/build-unattended", Pushed: false))],
            };

            await record.Write(worktree, cancellationToken);
            Scratch.Run(worktree, "add -A");
            Scratch.Run(worktree, "commit --allow-empty -m \"Wave\"");

            return Result.Ok(new RunWave.Response(record, [.. items.Select(item => new RunWave.ItemState(item.Ref, item.Ref, SeriesStatus.TakenOutState))]));
        }
    }

    /// <summary>
    /// A wave that takes one cycle from its pool it has not taken before: merged when it is named as passing, else taken
    /// out with no verdict on its branch, as a build that never reached verification is. Nothing new left, it takes nothing.
    /// </summary>
    private sealed class OneAtATimeWaves(IReadOnlyCollection<string> passing) : IWaveRunner
    {
        private readonly HashSet<string> taken = new(StringComparer.Ordinal);

        public List<IReadOnlyList<string>> Pools { get; } = [];

        public async Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken)
        {
            Pools.Add(command.Pool ?? []);

            if (Pools.Count > 5)
            {
                return Result.Fail<RunWave.Response>("The series kept starting waves.");
            }

            string? next = (command.Pool ?? []).FirstOrDefault(key => CycleId.TryParse(key, out _) && taken.Add(key));
            List<SeriesItem> items = next is null ? [] : [new SeriesItem(SeriesItemKind.Planned, next, next)];
            bool passes = next is not null && passing.Contains(next);
            WaveRecord record = WaveRecord.Start(command.Id) with
            {
                Closed = DateTimeOffset.UnixEpoch,
                Items = items,
                TakenOut = passes ? [] : [.. items.Select(item => new TakenOut(item.Ref, "Cycle's build stopped before its verification.", "cycle/" + item.Ref + "/build-unattended", Pushed: false))],
            };

            await record.Write(worktree, cancellationToken);
            Scratch.Run(worktree, "add -A");
            Scratch.Run(worktree, "commit --allow-empty -m \"Wave\"");

            return Result.Ok(new RunWave.Response(record, [.. items.Select(item => new RunWave.ItemState(item.Ref, item.Ref, passes ? RunWave.MergedState : SeriesStatus.TakenOutState))]));
        }
    }

    /// <summary>A repository on a run's branch, inside a folder of its own so worktrees land beside it.</summary>
    private sealed class Scratch : IDisposable
    {
        private readonly string folder;
        private readonly string branch;

        private Scratch(string folder, string branch)
        {
            this.folder = folder;
            this.branch = branch;
            Root = Path.Combine(folder, "shop");
        }

        public string Root { get; }

        public static Scratch Create(string branch, string? approval = null)
        {
            var scratch = new Scratch(Path.Combine(Path.GetTempPath(), "sdlc-runs", Guid.NewGuid().ToString("N")), branch);
            Directory.CreateDirectory(scratch.Root);
            scratch.Git("init -b development");
            scratch.Git("config user.email suite@example.invalid");
            scratch.Git("config user.name Suite");
            scratch.Git("config core.autocrlf false");
            Write(scratch.Root, ".sdlc/solution.md", "---\norigin: scaffolded\n" + (approval is null ? string.Empty : "approval: " + approval + "\n") + "---\n\n# a solution\n");
            scratch.Commit("README.md", "# scratch\n");
            scratch.Git("switch -c " + branch);
            return scratch;
        }

        /// <summary>A wave's record taking the given cycles, each planned, as a person's wave hands them.</summary>
        public void Wave(params string[] cycles)
        {
            foreach (string id in cycles)
            {
                Write(Root, ".sdlc/cycles/" + id + "/plan.md", "# plan\n");
            }

            (WaveRecord.Start(RunMergeTests.Run) with
            {
                Kind = WaveKind.Given,
                Items = [.. cycles.Select(id => new SeriesItem(SeriesItemKind.Approved, id, id))],
            }).Write(Root, CancellationToken.None).Wait();

            Git("add -A");
            Git("commit -m \"Wave\"");
        }

        /// <summary>A wave's record taking the given successors, none of them planned yet, as a series hands them.</summary>
        public void Successors(params string[] slugs)
        {
            (WaveRecord.Start(RunMergeTests.Run) with
            {
                Kind = WaveKind.Work,
                Items = [.. slugs.Select(slug => new SeriesItem(SeriesItemKind.Successor, slug, null))],
            }).Write(Root, CancellationToken.None).Wait();

            Git("add -A");
            Git("commit -m \"Wave\"");
        }

        /// <summary>A cycle's build branch from the run's branch, changing one file, optionally verified.</summary>
        public void Cycle(string id, string path, bool verified = false)
        {
            Git("switch -c cycle/" + id + "/build-unattended");
            Write(Root, path, "// " + id + "\n");

            if (verified)
            {
                Write(Root, ".sdlc/cycles/" + id + "/verify.md", Verify("pass"));
            }

            Git("add -A");
            Git("commit -m \"Build " + id + "\"");
            Git("switch " + branch);
        }

        public void Commit(string path, string content)
        {
            Write(Root, path, content);
            Git("add -A");
            Git("commit -m \"" + path + "\"");
        }

        public string Head() => Git("rev-parse HEAD").Trim();

        /// <summary>A path in the scratch folder beside the repository, in the forward slashes a shell alias reads.</summary>
        public string Beside(string name) => Path.Combine(folder, name).Replace('\\', '/');

        /// <summary>A file beside the repository holding the given text, for a command to copy.</summary>
        public string Fixture(string name, string content)
        {
            string path = Beside(name);
            File.WriteAllText(path, content);
            return path;
        }

        /// <summary>
        /// Names <c>git &lt;alias&gt;</c> as the solution's suite command, committed, with the alias a shell command in the
        /// repository's own configuration: a real process every machine the suite runs on can start without a shell.
        /// </summary>
        public void Suite(string alias, string command)
        {
            using Process process = Process.Start(new ProcessStartInfo("git") { WorkingDirectory = Root, UseShellExecute = false, ArgumentList = { "config", "alias." + alias, command } })!;
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, "git config alias." + alias);
            Commit(".sdlc/solution.md", "---\norigin: scaffolded\nsuite_command: git " + alias + "\n---\n\n# a solution\n");
        }

        public string Git(string arguments) => Run(Root, arguments);

        public static void Write(string root, string path, string content)
        {
            string full = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }

        public static string Run(string workingDirectory, string arguments)
        {
            using Process process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            })!;

            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            process.WaitForExit();

            Assert.AreEqual(0, process.ExitCode, string.Create(CultureInfo.InvariantCulture, $"git {arguments}: {error.Result}"));
            return output.Result;
        }

        public void Dispose()
        {
            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(folder, recursive: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
