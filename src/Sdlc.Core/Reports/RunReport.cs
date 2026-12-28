using System.Globalization;
using System.Text;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Chain;
using Sdlc.Core.Cycles;
using Sdlc.Core.Deviations;
using Sdlc.Core.Git;
using Sdlc.Core.Runs;
using Sdlc.Core.Series;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Reports;

/// <summary>
/// The one report a run of several cycles ends on -- a wave's or a series' -- and the head of its one pull request's
/// body, after the agent's short summary.
/// </summary>
/// <remarks>
/// <para><strong>One report at the level of what ran, never one per cycle.</strong> Each cycle gets a short entry: what
/// it is, how it ended, and the facts its own report would carry -- deviations, choices, what was changed at the
/// person's request, concerns -- rendered by the same code, so a fact is said one way wherever it is said (D-181).</para>
/// <para><strong>What a run adds is what stopped.</strong> A blocked verification stops only the cycles that depend on
/// it, so each cycle that did not pass is named with what it held back: the successors that succeed it and the parked
/// cycles that wait on it, followed through each other.</para>
/// <para><strong>A series asked nobody</strong>, so every intent sentence marked <c>(inferred)</c> is listed as not
/// confirmed by anyone. And every rule, decision and successor the report names is shown with its text.</para>
/// <para><strong>A cycle is reported where it ended</strong> (D-249): passed if it passed in a later wave, under the wave
/// it ended in, with a line saying what each wave before did with it. A cycle still out is named once, with how often
/// it was taken out, why, its deviations from its own branch, and what a person must answer to carry it through.</para>
/// </remarks>
public static class RunReport
{
    /// <summary>The name a kept copy is filed under in <c>.sdlc/reports/</c>.</summary>
    public const string Kind = "run-report";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddRunReportRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Query, Response>, Handler>();
    }

    /// <summary>Asks for a run's report.</summary>
    /// <param name="Run">Which size of run.</param>
    /// <param name="Id">The run's id.</param>
    /// <param name="Changed">What the run's branch changes against the integration branch, whose cycle folders are the run's cycles.</param>
    public sealed record Query(RunKind Run, string Id, IReadOnlyList<string> Changed) : IRequest<Response>;

    /// <summary>One cycle the run carries.</summary>
    /// <param name="Id">The cycle.</param>
    /// <param name="Headline">What its intent is about, when it says.</param>
    /// <param name="Outcome">pass, blocked, escalated, abandoned, or planned, not built.</param>
    /// <param name="Lead">Its intent's <c>lead:</c>, when it has one.</param>
    /// <param name="Report">Its own report's facts, when it could be read.</param>
    /// <param name="Inferred">Every sentence of its intent marked <c>(inferred)</c>.</param>
    /// <param name="History">What each wave of a series did with it, in order, when more than one did or one took it out.</param>
    public sealed record Entry(CycleId Id, string? Headline, string Outcome, string? Lead, BuildReport.Response? Report, IReadOnlyList<string> Inferred, string? History = null);

    /// <summary>A cycle that did not pass, and what it held back.</summary>
    /// <param name="Cycle">The cycle.</param>
    /// <param name="Outcome">How it ended.</param>
    /// <param name="HeldBack">The successors and parked cycles that depend on it, directly or through each other.</param>
    public sealed record Stopped(CycleId Cycle, string Outcome, IReadOnlyList<string> HeldBack);

    /// <summary>The run's report.</summary>
    /// <param name="Run">Which size of run.</param>
    /// <param name="Id">The run's id.</param>
    /// <param name="Record">The series' record, when the run is a series and it could be read.</param>
    /// <param name="Cycles">Every cycle the run carries, oldest first.</param>
    /// <param name="Stops">Every cycle that did not pass, with what it held back.</param>
    /// <param name="Named">Every rule, decision and successor the report names, with its text.</param>
    /// <param name="Waves">The run's waves' own records: the wave itself, or each wave of a series (D-234).</param>
    /// <param name="Unverified">The cycles still taken out whose branch carries no verdict: their builds stopped before verification.</param>
    public sealed record Response(
        RunKind Run,
        string Id,
        SeriesRecord? Record,
        IReadOnlyList<Entry> Cycles,
        IReadOnlyList<Stopped> Stops,
        IReadOnlyList<IdTexts.Named> Named,
        IReadOnlyList<WaveRecord>? Waves = null,
        IReadOnlySet<string>? Unverified = null)
    {
        /// <summary>Whether any cycle's deviations have something wrong with them, which its pull request check refuses.</summary>
        public bool Unsound => Cycles.Any(cycle => cycle.Report is { } report && report.Deviations.Problems.Count > 0);
    }

    /// <summary>The report as markdown, ending with what each id it names says.</summary>
    /// <param name="report">What was read.</param>
    /// <returns>The text, ending in a newline.</returns>
    public static string Render(Response report)
    {
        ArgumentNullException.ThrowIfNull(report);

        string body = Body(report);
        string named = IdTexts.Render(report.Named);

        return named.Length == 0 ? body : body + "\n" + named;
    }

    /// <summary>The report without its <c>Named:</c> block, which is what the ids are found in.</summary>
    private static string Body(Response report)
    {
        StringBuilder text = new();
        string branch = RunBranch.NameOf(report.Run, report.Id);

        text.Append(CultureInfo.InvariantCulture, $"## {(report.Run == RunKind.Series ? "Series" : "Wave")} {report.Id}\n\n");

        IEnumerable<string> counts = report.Cycles
            .GroupBy(cycle => cycle.Outcome)
            .OrderBy(group => group.Key == "pass" ? 0 : 1)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group.Count() + " " + (group.Key == "pass" ? "passed" : group.Key));

        text.Append(CultureInfo.InvariantCulture, $"{report.Cycles.Count} cycle{(report.Cycles.Count == 1 ? string.Empty : "s")} on {branch}: {(report.Cycles.Count == 0 ? "none" : string.Join(", ", counts))}.");

        if (report.Record is { } record)
        {
            text.Append(CultureInfo.InvariantCulture, $" {record.Waves.Count} wave{(record.Waves.Count == 1 ? string.Empty : "s")}, under approval: {SolutionDocument.NameOf(record.Approval)}.");
        }

        text.Append("\n\n");

        HashSet<CycleId> shown = [];

        if (report.Record is { } series)
        {
            // Each cycle under the last wave that carried it: where it ended, merged or taken out for the last time.
            Dictionary<string, int> ended = new(StringComparer.Ordinal);

            foreach (SeriesWave wave in series.Waves)
            {
                foreach (string held in wave.Items.Select(CycleOf).OfType<string>())
                {
                    ended[held] = wave.Number;
                }
            }

            foreach (SeriesWave wave in series.Waves)
            {
                text.Append(CultureInfo.InvariantCulture, $"### Wave {wave.Number}\n\n");
                text.Append("Forecast: " + string.Join(", ", wave.Items.Select(Named)) + ".\n\n");

                List<string> never = [];

                foreach (SeriesItem item in wave.Items)
                {
                    Entry? ran = CycleOf(item) is { } id ? report.Cycles.FirstOrDefault(cycle => cycle.Id.ToString() == id) : null;

                    if (ran is null)
                    {
                        never.Add(Named(item));
                        continue;
                    }

                    if (ended.GetValueOrDefault(ran.Id.ToString()) == wave.Number && shown.Add(ran.Id))
                    {
                        Cycle(text, ran, report.Run);
                    }
                }

                if (never.Count > 0)
                {
                    text.Append("Did not run: " + string.Join(", ", never) + ".\n\n");
                }
            }

            if (report.Cycles.Any(cycle => !shown.Contains(cycle.Id)))
            {
                text.Append("### Not in a recorded wave\n\n");
            }
        }

        foreach (Entry cycle in report.Cycles.Where(cycle => !shown.Contains(cycle.Id)))
        {
            Cycle(text, cycle, report.Run);
        }

        IReadOnlyList<WaveRecord> waves = report.Waves ?? [];
        string In(WaveRecord wave) => report.Run == RunKind.Series ? " (wave " + wave.Id + ")" : string.Empty;

        if (waves.Any(wave => wave.Opened.Count > 0))
        {
            text.Append("### Blockers found\n\n");
            text.Append("Work no cycle covered, found while building: each was written as a successor and the cycle it held up was parked on it, to be built in a wave of its own first (D-235).\n\n");

            foreach (WaveRecord wave in waves)
            {
                foreach (Opened blocker in wave.Opened)
                {
                    text.Append(CultureInfo.InvariantCulture, $"- successor:{blocker.Successor}{In(wave)}: {blocker.For} waits on it.\n");
                }
            }

            text.Append('\n');
        }

        TakenOutSection(text, report, waves);

        // The series' own come first -- a push that failed, a wave whose cycles it left off the rest of the run (D-253) --
        // then each wave's.
        IReadOnlyList<RunAlert> ownAlerts = report.Record?.Alerts ?? [];

        if (ownAlerts.Count > 0 || waves.Any(wave => wave.Alerts is { Count: > 0 }))
        {
            text.Append("### Warnings and errors\n\n");
            text.Append("What went wrong while the run worked, and what it did about it (D-239).\n\n");

            foreach (RunAlert alert in ownAlerts)
            {
                text.Append(CultureInfo.InvariantCulture, $"- {WaveReport.Line(alert)}\n");
            }

            foreach (WaveRecord wave in waves)
            {
                foreach (RunAlert alert in wave.Alerts ?? [])
                {
                    text.Append(CultureInfo.InvariantCulture, $"- {WaveReport.Line(alert)}{In(wave)}\n");
                }
            }

            text.Append('\n');
        }

        if (waves.Any(wave => wave.Stopped.Count > 0))
        {
            text.Append("### Needs a person\n\n");

            foreach (WaveRecord wave in waves)
            {
                foreach (Runs.Stopped stopped in wave.Stopped)
                {
                    text.Append(CultureInfo.InvariantCulture, $"- {stopped.Item}{In(wave)}: {stopped.Reason}\n");
                }
            }

            text.Append('\n');
        }

        text.Append("### What stopped\n\n");

        if (report.Stops.Count == 0)
        {
            text.Append("Nothing: every cycle passed.\n");
        }
        else
        {
            foreach (Stopped stop in report.Stops)
            {
                text.Append(CultureInfo.InvariantCulture, $"- {stop.Cycle} ({stop.Outcome})");
                text.Append(stop.HeldBack.Count == 0 ? ": nothing waits on it.\n" : ": held back " + string.Join(", ", stop.HeldBack) + ".\n");
            }
        }

        if (report.Cycles.Any(cycle => cycle.Outcome is "pass" && cycle.Report is { } built && built.Deviations.InForce.Count + built.Deviations.Choices.Count > 0))
        {
            text.Append("\nMerging the pull request accepts every deviation and choice above. To change one, name its cycle and say what to do instead.\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// The cycles still out at the end, each once (D-249): how often and when, how it stopped, why, what a person must
    /// answer, and its branch. A cycle taken out and merged later is not here: its history line says it.
    /// </summary>
    private static void TakenOutSection(StringBuilder text, Response report, IReadOnlyList<WaveRecord> waves)
    {
        HashSet<string> passed = new(report.Cycles.Where(cycle => cycle.Outcome == "pass").Select(cycle => cycle.Id.ToString()), StringComparer.Ordinal);
        List<IGrouping<string, (WaveRecord Wave, TakenOut Taken)>> still =
        [
            .. waves
                .SelectMany(wave => wave.TakenOut.Select(taken => (Wave: wave, Taken: taken)))
                .Where(pair => !passed.Contains(pair.Taken.Cycle))
                .GroupBy(pair => pair.Taken.Cycle, StringComparer.Ordinal),
        ];

        if (still.Count == 0)
        {
            return;
        }

        text.Append("### Taken out\n\n");
        text.Append("Each is left out of this pull request rather than holding the rest back (D-235), its work on its own branch. Answer its questions -- `/sdlc:steer` on its plan branch, `/sdlc:remediate` on its build branch -- and the next series takes it again (D-250).\n\n");

        foreach (IGrouping<string, (WaveRecord Wave, TakenOut Taken)> cycle in still)
        {
            (WaveRecord lastWave, TakenOut last) = cycle.Last();
            Entry? entry = report.Cycles.FirstOrDefault(known => known.Id.ToString() == cycle.Key);
            int times = cycle.Count();
            string when = report.Run == RunKind.Series ? ", last in wave " + NumberOf(report.Record, lastWave.Id) : string.Empty;

            // A record written before builds that never reached a verdict were told apart says so in the old words. On one
            // line, as a list item must be -- a conflict's reason carries git's own lines -- and without where its work
            // is, which the branch line says.
            string reason = string.Join(' ', last.Reason.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            int whereWork = reason.IndexOf(" Its work is on ", StringComparison.Ordinal);
            reason = whereWork > 0 ? reason[..whereWork] : reason;
            reason = report.Unverified?.Contains(cycle.Key) == true
                ? reason.Replace("did not pass its verification", "stopped before its verification", StringComparison.Ordinal)
                : reason;

            text.Append(CultureInfo.InvariantCulture, $"- **{cycle.Key}**{(entry?.Headline is { } headline ? " — " + headline : string.Empty)}\n");
            text.Append(CultureInfo.InvariantCulture, $"  - Taken out {(times == 1 ? "once" : times.ToString(CultureInfo.InvariantCulture) + " times")}{when}. {reason}\n");

            if (last.Why is { } why)
            {
                text.Append("  - Why: " + why + "\n");
            }
            else if (last.Said is { } said)
            {
                text.Append("  - Its build said:\n\n");

                foreach (string line in said.ReplaceLineEndings("\n").Split('\n'))
                {
                    text.Append(line.Length == 0 ? "    >\n" : "    > " + line + "\n");
                }

                text.Append('\n');
            }

            if (last.Questions is { Count: > 0 } questions)
            {
                text.Append("  - To carry it through, a person answers:\n");

                foreach (string question in questions)
                {
                    text.Append("    - " + question + "\n");
                }
            }

            text.Append(CultureInfo.InvariantCulture, $"  - Branch: {last.Branch}{(last.Pushed ? ", pushed" : ", on this machine only")}.\n");
        }

        text.Append('\n');
    }

    /// <summary>A wave's number in its series, or its id when the series' record does not name it.</summary>
    private static string NumberOf(SeriesRecord? record, string wave) =>
        record?.Waves.FirstOrDefault(entry => entry.Wave == wave)?.Number.ToString(CultureInfo.InvariantCulture) ?? wave;

    /// <summary>The cycle an item of a wave carried: its own, or the id a cycle item goes by.</summary>
    private static string? CycleOf(SeriesItem item) => item.Cycle ?? (item.Kind == SeriesItemKind.Successor ? null : item.Ref);

    private static void Cycle(StringBuilder text, Entry cycle, RunKind run)
    {
        text.Append(CultureInfo.InvariantCulture, $"#### {cycle.Id}{(cycle.Headline is { } headline ? " — " + headline : string.Empty)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"Outcome: {cycle.Outcome}.{(cycle.Lead is { } lead ? " From " + lead + "." : string.Empty)}\n\n");

        if (cycle.History is { } history)
        {
            text.Append("History: " + history + ".\n\n");
        }

        string sections = cycle.Report is { } report ? BuildReport.Sections(report) : string.Empty;
        text.Append(sections.Length > 0 ? sections : "Nothing to report.\n\n");

        if (run == RunKind.Series && cycle.Inferred.Count > 0)
        {
            text.Append("**Not confirmed by anyone** — what its intent inferred, and nobody was asked\n\n");

            foreach (string line in cycle.Inferred)
            {
                text.Append("- " + line + "\n");
            }

            text.Append('\n');
        }
    }

    private static string Named(SeriesItem item) => item.Kind switch
    {
        SeriesItemKind.Successor => "successor:" + item.Ref,
        SeriesItemKind.Parked => item.Ref + " (parked)",
        SeriesItemKind.Planned => item.Ref + " (planned, carried)",
        SeriesItemKind.Steered => item.Ref + " (steered, taken up again)",
        _ => item.Ref + " (approved)",
    };

    /// <summary>The run's outcome for a cycle: its verify's, abandoned, or planned and not built.</summary>
    private static string OutcomeOf(Cycle cycle) => SeriesStatus.StateOf(cycle) switch
    {
        "built: pass" => "pass",
        "planned" or "being planned" or "not here" => "planned, not built",
        string other => other,
    };

    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository) : IRequestHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            SeriesRecord? record = null;

            if (request.Run == RunKind.Series && File.Exists(SeriesRecord.PathIn(root, request.Id)))
            {
                Result<SeriesRecord> read = await SeriesRecord.Read(root, request.Id, cancellationToken).ConfigureAwait(false);

                if (read.IsFailed)
                {
                    return read.ToResult<Response>();
                }

                record = read.Value;
            }

            List<WaveRecord> waves = [];

            foreach (string wave in request.Run == RunKind.Wave ? [request.Id] : (record?.Waves ?? []).Select(entry => entry.Wave).OfType<string>())
            {
                if ((await WaveRecord.Read(root, wave, cancellationToken).ConfigureAwait(false)).ValueOrDefault is { } read)
                {
                    waves.Add(read);
                }
            }

            Dictionary<string, TakenOut> leaving = new(StringComparer.Ordinal);

            foreach (TakenOut taken in waves.SelectMany(wave => wave.TakenOut))
            {
                leaving[taken.Cycle] = taken;
            }

            List<Entry> entries = [];
            HashSet<string> unverified = new(StringComparer.Ordinal);

            foreach (CycleId id in VerifyChain.ChangedCycles(request.Changed))
            {
                Cycle cycle = new(id, root);
                Result<BuildReport.Response> built = await mediator
                    .Send<BuildReport.Query, BuildReport.Response>(new BuildReport.Query(id), cancellationToken)
                    .ConfigureAwait(false);

                string intent = cycle.PathOf(ArtifactKind.Intent);
                string? text = File.Exists(intent) ? await File.ReadAllTextAsync(intent, cancellationToken).ConfigureAwait(false) : null;

                // Where it ended: a cycle taken out and merged in a later wave passed (D-249).
                string outcome = OutcomeOf(cycle);
                BuildReport.Response? facts = built.IsSuccess ? built.Value : null;

                if (outcome != "pass" && leaving.TryGetValue(id.ToString(), out TakenOut? taken))
                {
                    outcome = SeriesStatus.TakenOutState;
                    (facts, bool verdict) = FromBranch(cycle, taken.Branch, facts);

                    if (!verdict)
                    {
                        unverified.Add(id.ToString());
                    }
                }

                entries.Add(new Entry(
                    id,
                    text is null ? null : ArtifactOutlineReader.Read(text).Headline,
                    outcome,
                    text is null ? null : SeriesRecord.LeadOf(text, intent),
                    facts,
                    text is null ? [] : Inferred(text),
                    request.Run == RunKind.Series ? History(record, waves, id.ToString(), outcome == "pass") : null));
            }

            List<Stopped> stops = [];

            if (entries.Any(entry => entry.Outcome != "pass"))
            {
                ReadSuccessors.Response backlog = await Backlog(RunBranch.NameOf(request.Run, request.Id), cancellationToken).ConfigureAwait(false);

                stops.AddRange(entries
                    .Where(entry => entry.Outcome != "pass")
                    .Select(entry => new Stopped(entry.Id, entry.Outcome, HeldBack(backlog, entry.Id))));
            }

            Response report = new(request.Run, request.Id, record, entries, stops, [], waves, unverified);

            Result<IdTexts.Response> named = await mediator
                .Send<IdTexts.Query, IdTexts.Response>(new IdTexts.Query(IdTexts.Find(Body(report))), cancellationToken)
                .ConfigureAwait(false);

            return named.IsFailed
                ? named.ToResult<Response>()
                : Result.Ok(report with { Named = named.Value.Named });
        }

        /// <summary>
        /// A taken-out cycle's report as its own branch has it -- its deviations are there, never on the run's branch -- and
        /// whether that branch carries a verdict at all (D-249). The run's branch's copy stands when the branch is gone.
        /// </summary>
        private (BuildReport.Response? Report, bool Verdict) FromBranch(Cycle cycle, string branch, BuildReport.Response? here)
        {
            string root = solution.Path;

            if (!repository.IsRepository(root) || new[] { branch, "origin/" + branch }.FirstOrDefault(name => repository.RefExists(root, name)) is not { } at)
            {
                return (here, true);
            }

            string folder = string.Join('/', Cycles.Cycle.SdlcDirectoryName, Cycles.Cycle.CyclesDirectoryName, cycle.Id.ToString());
            bool verdict = repository.PathExistsAt(root, at, folder + "/" + Cycles.Cycle.FileNameOf(ArtifactKind.Verify));

            return repository.ReadAt(root, at, folder + "/" + DeviationsFile.FileName) is { } deviations
                ? (new BuildReport.Response(cycle, CycleDeviations.Parse(deviations), here?.Concerns ?? []), verdict)
                : (here, verdict);
        }

        /// <summary>
        /// What each wave of a series did with a cycle, in order, consecutive waves that did the same thing run together:
        /// <c>taken out in waves 1–3, merged in wave 4</c>. Null when one wave carried it and did not take it out.
        /// </summary>
        private static string? History(SeriesRecord? record, IReadOnlyList<WaveRecord> waves, string cycle, bool passed)
        {
            if (record is null)
            {
                return null;
            }

            List<SeriesWave> held = [.. record.Waves.Where(wave => wave.Items.Any(item => CycleOf(item) == cycle))];
            List<(int Wave, string Did)> done = [];

            foreach (SeriesWave wave in held)
            {
                WaveRecord? own = waves.FirstOrDefault(known => known.Id == wave.Wave);
                string? did = own?.TakenOut.Any(taken => taken.Cycle == cycle) == true ? "taken out"
                    : own?.Released.Contains(cycle, StringComparer.Ordinal) == true ? "released unstarted"
                    : own?.Opened.Any(opened => opened.For == cycle) == true ? "parked on a blocker it found"
                    : passed && wave == held[^1] ? "merged"
                    : null;

                if (did is not null)
                {
                    done.Add((wave.Number, did));
                }
            }

            if (done.Count == 0 || (done.Count == 1 && done[0].Did != "taken out"))
            {
                return null;
            }

            List<string> runs = [];
            int start = 0;

            for (int index = 1; index <= done.Count; index++)
            {
                if (index < done.Count && done[index].Did == done[start].Did)
                {
                    continue;
                }

                runs.Add(done[start].Did + " in " + Waves([.. done.Skip(start).Take(index - start).Select(entry => entry.Wave)]));
                start = index;
            }

            return string.Join(", ", runs);
        }

        /// <summary>Wave numbers as a person reads them: <c>wave 2</c>, <c>waves 3–8</c>, <c>waves 1, 4</c>.</summary>
        private static string Waves(List<int> numbers)
        {
            if (numbers.Count == 1)
            {
                return "wave " + numbers[0].ToString(CultureInfo.InvariantCulture);
            }

            bool unbroken = numbers.Zip(numbers.Skip(1)).All(pair => pair.Second == pair.First + 1);

            return "waves " + (unbroken
                ? numbers[0].ToString(CultureInfo.InvariantCulture) + "–" + numbers[^1].ToString(CultureInfo.InvariantCulture)
                : string.Join(", ", numbers.Select(number => number.ToString(CultureInfo.InvariantCulture))));
        }

        // Judged against the run's branch when this clone has it, else the integration branch: what depends on a cycle
        // is the same either way, and only where it stands differs.
        private async Task<ReadSuccessors.Response> Backlog(string branch, CancellationToken cancellationToken)
        {
            string? onto = repository.IsRepository(solution.Path) && (repository.RefExists(solution.Path, branch) || repository.RefExists(solution.Path, "origin/" + branch))
                ? branch
                : null;

            Result<ReadSuccessors.Response> read = await mediator
                .Send<ReadSuccessors.Query, ReadSuccessors.Response>(new ReadSuccessors.Query(onto), cancellationToken)
                .ConfigureAwait(false);

            return read.ValueOrDefault ?? new ReadSuccessors.Response([], [], [], null);
        }

        /// <summary>Every successor and parked cycle that waits on a cycle, directly or through each other.</summary>
        private static List<string> HeldBack(ReadSuccessors.Response backlog, CycleId stopped)
        {
            HashSet<string> reached = new(StringComparer.Ordinal) { stopped.ToString() };
            List<string> held = [];
            bool grew = true;

            while (grew)
            {
                grew = false;

                foreach (ReadSuccessors.Standing standing in backlog.Successors)
                {
                    string name = SuccessorReference.Prefix + standing.Successor.Slug;

                    if (!held.Contains(name, StringComparer.Ordinal) && standing.Waits.Any(wait => reached.Contains(wait.Cycle?.ToString() ?? wait.Reference.ToString())))
                    {
                        held.Add(name);
                        reached.Add(name);
                        grew = true;
                    }
                }

                foreach (ReadSuccessors.ParkedStanding parked in backlog.Waiting)
                {
                    string name = parked.Cycle + " (parked)";

                    if (!held.Contains(name, StringComparer.Ordinal) && parked.Waits.Any(wait => reached.Contains(wait.Cycle?.ToString() ?? wait.Reference.ToString())))
                    {
                        held.Add(name);
                        reached.Add(parked.Cycle.ToString());
                        grew = true;
                    }
                }
            }

            return held;
        }

        /// <summary>
        /// Every sentence of an intent's body marked <c>(inferred)</c>: what was suggested and nobody confirmed. Read as
        /// sentences, never lines: an intent wraps its paragraphs, and a wrapped line is a fragment nobody can answer.
        /// </summary>
        private static List<string> Inferred(string intent)
        {
            string body = Frontmatter.Read(intent, "intent.md") is { IsSuccess: true } split ? split.Value.Body : intent;

            return [.. Blocks(body).SelectMany(Sentences).Where(sentence => sentence.Contains("(inferred)", StringComparison.OrdinalIgnoreCase))];
        }

        /// <summary>A body's paragraphs and list items, each joined onto one line, its list marker dropped; a heading stands alone.</summary>
        private static List<string> Blocks(string body)
        {
            List<string> blocks = [];
            List<string> block = [];

            void Close()
            {
                if (block.Count > 0)
                {
                    blocks.Add(string.Join(' ', block));
                    block.Clear();
                }
            }

            foreach (string raw in body.ReplaceLineEndings("\n").Split('\n'))
            {
                string line = raw.Trim();
                bool item = line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal);

                if (line.Length == 0 || item || line.StartsWith('#'))
                {
                    Close();
                }

                if (line.StartsWith('#'))
                {
                    blocks.Add(line);
                }
                else if (line.Length > 0)
                {
                    block.Add(item ? line[2..].Trim() : line);
                }
            }

            Close();
            return blocks;
        }

        /// <summary>A paragraph's sentences: each ends at a full stop, question or exclamation mark followed by a space.</summary>
        private static List<string> Sentences(string block)
        {
            List<string> sentences = [];
            int start = 0;

            for (int index = 0; index < block.Length - 1; index++)
            {
                if (block[index] is '.' or '?' or '!' && block[index + 1] == ' ' && !Abbreviated(block, index))
                {
                    sentences.Add(block[start..(index + 1)].Trim());
                    start = index + 2;
                }
            }

            if (block[start..].Trim() is { Length: > 0 } rest)
            {
                sentences.Add(rest);
            }

            return sentences;
        }

        /// <summary>Whether a full stop ends an abbreviation -- e.g., i.e., vs., etc. -- rather than a sentence.</summary>
        private static bool Abbreviated(string block, int stop)
        {
            string word = block[(block.LastIndexOf(' ', stop) + 1)..(stop + 1)];
            return word is "e.g." or "i.e." or "vs." or "etc." or "cf.";
        }
    }
}
