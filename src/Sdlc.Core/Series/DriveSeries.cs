using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Git;
using Sdlc.Core.Runs;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Series;

/// <summary>
/// Runs a series to its end: starts a wave, waits for it, merges it into the series' branch and tests the result,
/// and starts the next, until a wave finds nothing it can take; then one pull request (D-234).
/// </summary>
/// <remarks>
/// <para><strong>Waves, never cycles.</strong> The series hands each wave its list as the pool, and the wave chooses
/// what to take, plans it, builds it and says how each item ended. The series reads the wave's record when it closes,
/// and copies what it carried into its own, which is the series' summary of it.</para>
/// <para><strong>A merge it can prove it need not test is not tested twice.</strong> The series' branch never moves
/// while a wave runs, so merging the wave lands exactly the tree the wave's last merge was tested on, and that run is kept
/// as the series' own. Had the branch moved, the merge is tested as any merge is.</para>
/// <para><strong>It stops when nothing on its list can be worked unattended</strong>: a wave that takes nothing, or
/// the second wave in a row that settles nothing, ends it. One that settles nothing leaves its cycles off the rest of the
/// run, so a blocker wave that got nowhere never keeps the series from the work that waits on nothing (D-253). A wave stopped partway -- a usage limit, a process killed -- is picked up where it
/// stopped the next time it runs.</para>
/// <para><strong>An item stops once in a series</strong> (D-239). One a wave could not plan waits for a person, so it
/// leaves the pool every later wave is handed. Otherwise each wave takes it again, stops it again and counts that as
/// settling something, and the series never ends -- what a real series did for 143 waves, while its host was out.</para>
/// <para><strong>Nothing goes wrong unseen.</strong> Each warning and error is reported as it happens, and the ones of
/// its own -- a push that failed, a wave that could not run -- are kept in its record as well.</para>
/// </remarks>
public static class DriveSeries
{
    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddDriveSeriesRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Runs the series checked out here to its end.</summary>
    /// <param name="Id">The series.</param>
    /// <param name="PluginDirectory">This release's skills, which every process its waves start loads.</param>
    /// <param name="Progress">Told one line at each step, for the person waiting.</param>
    /// <param name="Until">
    /// The run's time limit, or null for none: before it no new wave starts, the open wave pauses with everything pushed,
    /// and the series pauses, open, to be continued (D-252).
    /// </param>
    /// <param name="Finish">
    /// True to cut it short: no new wave, the open wave closed where it stands, merged, and the pull request opened for what
    /// the series has; everything else is left for the next series (D-252).
    /// </param>
    public sealed record Command(string Id, string PluginDirectory, IProgress<RunEvent>? Progress = null, DateTimeOffset? Until = null, bool Finish = false) : IRequest<Response>;

    /// <summary>How the run ended.</summary>
    /// <param name="Record">The series' record, as last written.</param>
    /// <param name="Stopped">Why it stopped before its pull request, or null when it opened it or paused.</param>
    /// <param name="Said">What the pull request's process handed back, when it ran.</param>
    /// <param name="Paused">True when it paused at its run's time limit, open, everything pushed (D-252).</param>
    public sealed record Response(SeriesRecord Record, string? Stopped, string? Said, bool Paused = false);

    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository, IWaveRunner waves, TimeProvider clock)
        : IRequestHandler<Command, Response>
    {
        // Each wave takes or settles something, or the series ends; this bounds the loop well past any real list.
        private const int MostWaves = 500;

        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            string branch = RunBranch.NameOf(RunKind.Series, request.Id);
            Result<SeriesRecord> read = await SeriesRecord.Read(root, request.Id, cancellationToken).ConfigureAwait(false);

            if (read.IsFailed)
            {
                return read.ToResult<Response>();
            }

            SeriesRecord record = read.Value;

            // Continued or finished after a pause: the pause is over either way (D-252).
            if (record.Paused is not null)
            {
                record = record with { Paused = null };
                await Write(record, Said($"Series {request.Id}: taken up after its pause"), cancellationToken).ConfigureAwait(false);
            }

            // The cycles a wave that moved nothing on took out: left off the rest of this run, so the series goes on to what
            // else is ready rather than ending or taking them straight back; a later run tries them again (D-253).
            HashSet<string> leftOff = new(StringComparer.Ordinal);
            bool stalled = false;

            for (int started = 0; started < MostWaves; started++)
            {
                if (record.Waves.Count == 0 || record.Waves[^1] is not { Done: null, Wave: not null })
                {
                    // Cut short: no new wave, only the pull request for what it has.
                    if (request.Finish)
                    {
                        break;
                    }

                    // Out of time: no new wave starts; the series pauses, open, to be continued (D-252).
                    if (request.Until is { } until && clock.GetUtcNow() >= RunDeadline.StopStarting(until))
                    {
                        return await Pause(record, branch, request, cancellationToken).ConfigureAwait(false);
                    }

                    Result<SeriesRecord> fresh = await Start(record, branch, cancellationToken).ConfigureAwait(false);

                    if (fresh.IsFailed)
                    {
                        return Stop(record, string.Join("; ", fresh.Errors.Select(error => error.Message)), request);
                    }

                    // Pushed at once, so the remote's record names the open wave and a run continued elsewhere finds it.
                    record = await Pushed(fresh.Value, branch, request, cancellationToken).ConfigureAwait(false);
                }

                SeriesWave wave = record.Waves[^1];
                string id = wave.Wave!;
                Result<string> place = await Worktree(root, id, cancellationToken).ConfigureAwait(false);

                if (place.IsFailed)
                {
                    return Stop(record, string.Join("; ", place.Errors.Select(error => error.Message)), request);
                }

                request.Progress.Info(Said($"Wave {wave.Number} ({id}) starts."));
                IReadOnlySet<string> stopped = await StoppedBefore(root, record, id, cancellationToken).ConfigureAwait(false);
                IReadOnlySet<string> spent = await TakenOutTwice(root, record, id, cancellationToken).ConfigureAwait(false);

                // A cycle left out with questions waits for a person, and a wave never spends itself on it again: the
                // waves go on to what is ready (D-250).
                List<LeftOut.Standing> waiting = [.. (await LeftOut.Find(root, repository, cancellationToken).ConfigureAwait(false)).Where(standing => !standing.Ready)];
                HashSet<string> asked = new(waiting.Select(standing => standing.Cycle.ToString()), StringComparer.Ordinal);
                IReadOnlyList<string> pool = [.. record.Pool(await Blockers(branch, cancellationToken).ConfigureAwait(false), record.Cycles.Select(cycle => cycle.ToString())).Where(key => !stopped.Contains(key) && !spent.Contains(key) && !asked.Contains(key) && !leftOff.Contains(key))];

                if (stopped.Count > 0)
                {
                    request.Progress.Info(Said($"Off the list, each waiting for a person after an earlier wave could not plan it: {string.Join(", ", stopped.Order(StringComparer.Ordinal))}."));
                }

                if (waiting.Count > 0)
                {
                    request.Progress.Info(Said($"Not taken again, each waiting for a person's answers: {string.Join(", ", asked.Order(StringComparer.Ordinal))}."));
                }
                Result<RunWave.Response> ran = await waves
                    .Run(place.Value, new RunWave.Command(id, request.PluginDirectory, pool, record.Buffer, request.Progress, request.Until, request.Finish), cancellationToken)
                    .ConfigureAwait(false);

                if (ran.IsFailed)
                {
                    return Stop(record, Said($"Wave {wave.Number} could not run: {string.Join("; ", ran.Errors.Select(error => error.Message))}"), request);
                }

                if (ran.Value.Record is { Closed: null, Paused: not null })
                {
                    return await Pause(record, branch, request, cancellationToken).ConfigureAwait(false);
                }

                if (ran.Value.Record.Closed is null)
                {
                    string why = ran.Value.Record.Alerts?.LastOrDefault(alert => alert.Level == RunEventLevel.Error)?.Message is { } last ? " " + last : string.Empty;
                    return Stop(record, Said($"Wave {wave.Number} stopped partway.{why} Running the series again picks it up where it stopped."), request);
                }

                // Nothing on the list could be taken: the series has worked everything it can unattended.
                if (ran.Value.Record.Items.Count == 0)
                {
                    record = record with { Waves = [.. record.Waves.Take(record.Waves.Count - 1)] };
                    await Write(record, Said($"Series {request.Id}: nothing left it can work"), cancellationToken).ConfigureAwait(false);
                    await Discard(root, id, place.Value, cancellationToken).ConfigureAwait(false);
                    request.Progress.Info("Nothing left on the list can be worked unattended.");
                    break;
                }

                Result<string> merged = await MergeWave(root, request.Id, branch, id, wave.Number, cancellationToken).ConfigureAwait(false);

                if (merged.IsFailed)
                {
                    return Stop(record, string.Join("; ", merged.Errors.Select(error => error.Message)), request);
                }

                request.Progress.Info(merged.Value);
                record = record.WithWaveDone(
                    clock.GetUtcNow(),
                    [.. ran.Value.Record.Items.Select(item => item with { Cycle = ran.Value.Items.FirstOrDefault(state => state.Item == WaveRecord.KeyOf(item))?.Cycle ?? item.Cycle })]);
                await Write(record, Said($"Series {request.Id}: wave {wave.Number} merged"), cancellationToken).ConfigureAwait(false);
                record = await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
                await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", place.Value).ConfigureAwait(false);

                if (request.Finish)
                {
                    break;
                }

                if (Progressed(ran.Value, root))
                {
                    stalled = false;
                    continue;
                }

                // Two in a row moved nothing on: whatever stops them is not one cycle's, so the series ends (D-248).
                if (stalled)
                {
                    request.Progress.Info(Said($"Wave {wave.Number} merged nothing and settled nothing either, the second in a row, so nothing more can be worked unattended."));
                    break;
                }

                stalled = true;
                leftOff.UnionWith(ran.Value.Record.TakenOut.Select(taken => taken.Cycle));
                record = await Alerted(
                    record,
                    Said($"Wave {wave.Number} merged nothing and settled nothing. Its cycles are left off the rest of this run -- {string.Join(", ", ran.Value.Record.TakenOut.Select(taken => taken.Cycle).Distinct(StringComparer.Ordinal))} -- and the series goes on to what else is ready; a later run tries them again."),
                    request,
                    cancellationToken).ConfigureAwait(false);
            }

            request.Progress.Info("Opening the series' pull request.");
            Result<RunPullRequest.Response> opened = await mediator
                .Send<RunPullRequest.Command, RunPullRequest.Response>(new RunPullRequest.Command(RunKind.Series, request.Id, request.PluginDirectory), cancellationToken)
                .ConfigureAwait(false);

            if (opened.IsFailed)
            {
                request.Progress.Error("The series' pull request could not be opened: " + string.Join("; ", opened.Errors.Select(error => error.Message)));
                return opened.ToResult<Response>();
            }

            if (opened.Value.Stopped is { } unopened)
            {
                request.Progress.Error("The series' pull request was not opened: " + unopened);
            }

            return Result.Ok(new Response(record, opened.Value.Stopped, opened.Value.Said));
        }

        /// <summary>
        /// Every item a wave of this series could not plan, before the one now starting: each waits for a person, so no
        /// later wave takes it again (D-239).
        /// </summary>
        private static async Task<IReadOnlySet<string>> StoppedBefore(string root, SeriesRecord record, string current, CancellationToken cancellationToken)
        {
            HashSet<string> ours = new(record.Waves.Select(wave => wave.Wave).OfType<string>().Where(wave => wave != current), StringComparer.Ordinal);

            return new HashSet<string>(
                (await WaveRecord.All(root, cancellationToken).ConfigureAwait(false))
                    .Where(wave => ours.Contains(wave.Id))
                    .SelectMany(wave => wave.Stopped)
                    .Select(stopped => stopped.Item),
                StringComparer.Ordinal);
        }

        /// <summary>
        /// Every cycle waves of this series took out twice, before the one now starting, and whose build reached a verdict:
        /// a cycle taken out once is carried into a later wave and given one more try, since what stopped it may have been
        /// mended since; judged and taken out again, it stays out, so no series takes the same cycle back for ever (D-247).
        /// </summary>
        /// <remarks>
        /// A build with no verdict on its branch was never judged -- a toolchain that would not start, a merge that would
        /// not take -- so it spends no try (D-248). What ends its retries is a wave that judged nothing: see
        /// <see cref="Progressed"/>.
        /// </remarks>
        private async Task<IReadOnlySet<string>> TakenOutTwice(string root, SeriesRecord record, string current, CancellationToken cancellationToken)
        {
            HashSet<string> ours = new(record.Waves.Select(wave => wave.Wave).OfType<string>().Where(wave => wave != current), StringComparer.Ordinal);

            return new HashSet<string>(
                (await WaveRecord.All(root, cancellationToken).ConfigureAwait(false))
                    .Where(wave => ours.Contains(wave.Id))
                    .SelectMany(wave => wave.TakenOut.Where(taken => Judged(root, taken)).Select(taken => taken.Cycle).Distinct(StringComparer.Ordinal))
                    .GroupBy(cycle => cycle, StringComparer.Ordinal)
                    .Where(times => times.Count() > 1)
                    .Select(times => times.Key),
                StringComparer.Ordinal);
        }

        /// <summary>
        /// Whether a wave moved anything on: merged or parked a cycle, settled why something cannot go on, or took out a
        /// cycle its build judged. A wave that only took out builds that never reached a verdict did not (D-248): its
        /// cycles are left off the rest of the run and the series goes on to what else is ready, and a second such wave in
        /// a row -- a toolchain that will run nothing -- ends it (D-253).
        /// </summary>
        private bool Progressed(RunWave.Response ran, string root) =>
            ran.Merged > 0
            || ran.Parked > 0
            || ran.Record.Stopped.Count > 0
            || ran.Record.Opened.Count > 0
            || ran.Record.TakenOut.Any(taken => Judged(root, taken));

        /// <summary>Whether a taken-out cycle's build reached a verdict: a verify with an outcome on its branch.</summary>
        private bool Judged(string root, TakenOut taken)
        {
            string verify = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, taken.Cycle, Cycle.FileNameOf(ArtifactKind.Verify));

            return repository.ReadAt(root, taken.Branch, verify) is { } text
                && Frontmatter.Read(text, verify) is { IsSuccess: true } split
                && Frontmatter.Key(split.Value.Yaml, "outcome") is { Length: > 0 };
        }

        /// <summary>
        /// Pauses the series at its run's time limit (D-252): recorded, pushed, and told as a warning with the two ways on,
        /// never as an error, because nothing went wrong and nothing is lost.
        /// </summary>
        private async Task<Response> Pause(SeriesRecord record, string branch, Command request, CancellationToken cancellationToken)
        {
            record = record with { Paused = clock.GetUtcNow() };
            await Write(record, Said($"Series {record.Id}: paused at its run's time limit"), cancellationToken).ConfigureAwait(false);
            record = await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
            request.Progress.Warning(Said($"Series {record.Id} paused at its run's time limit, everything it did pushed. Continue it with 'sdlc series run {record.Id}' -- a rerun of the same pipeline run does -- or cut it short with 'sdlc series finish {record.Id}', which opens the pull request for what it has."));
            return new Response(record, null, null, Paused: true);
        }

        /// <summary>Stops the series before its pull request, telling whoever is listening, as an error.</summary>
        private static Result<Response> Stop(SeriesRecord record, string why, Command request)
        {
            request.Progress.Error("The series stopped before its pull request: " + why);
            return Result.Ok(new Response(record, why, null));
        }

        /// <summary>Pushes the series' branch, and records a push that failed rather than letting it pass unseen.</summary>
        private async Task<SeriesRecord> Pushed(SeriesRecord record, string branch, Command request, CancellationToken cancellationToken)
        {
            string? failed = await RunGit.TryPush(solution.Path, branch, cancellationToken).ConfigureAwait(false);

            if (failed is null)
            {
                return record;
            }

            string message = failed + " The series' work is on this machine only until it is pushed.";
            request.Progress.Warning(message);
            record = record.WithAlert(new RunAlert(clock.GetUtcNow(), RunEventLevel.Warning, message));
            await Write(record, Said($"Series {record.Id}: warning"), cancellationToken).ConfigureAwait(false);
            await RunGit.TryPush(solution.Path, branch, cancellationToken).ConfigureAwait(false);
            return record;
        }

        /// <summary>Tells a warning of the series' own and keeps it in its record, so its report says it too (D-239).</summary>
        private async Task<SeriesRecord> Alerted(SeriesRecord record, string message, Command request, CancellationToken cancellationToken)
        {
            request.Progress.Warning(message);
            record = record.WithAlert(new RunAlert(clock.GetUtcNow(), RunEventLevel.Warning, message));
            await Write(record, Said($"Series {record.Id}: warning"), cancellationToken).ConfigureAwait(false);
            return record;
        }

        /// <summary>Records the next wave started, then opens its branch from the series' latest, which carries that record.</summary>
        private async Task<Result<SeriesRecord>> Start(SeriesRecord record, string branch, CancellationToken cancellationToken)
        {
            string id = RunBranch.Allocate(clock);

            // Ids are to the second: one taken in the same second as the last waits for the next.
            while (repository.RefExists(solution.Path, RunBranch.NameOf(RunKind.Wave, id)) || record.Waves.Any(wave => wave.Wave == id))
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
                id = RunBranch.Allocate(clock);
            }

            SeriesRecord started = record.WithWave(clock.GetUtcNow(), id);
            await Write(started, Said($"Series {record.Id}: wave {started.Waves.Count} started"), cancellationToken).ConfigureAwait(false);
            (int made, string said) = await LongProcess.Git(solution.Path, cancellationToken, "branch", RunBranch.NameOf(RunKind.Wave, id), branch).ConfigureAwait(false);

            return made == 0
                ? Result.Ok(started)
                : Result.Fail<SeriesRecord>(Said($"Wave {id}'s branch could not be opened from {branch}: {said.Trim()}"));
        }

        /// <summary>The wave's worktree beside the repository, opened when it is not there.</summary>
        private async Task<Result<string>> Worktree(string root, string id, CancellationToken cancellationToken)
        {
            string wave = RunBranch.NameOf(RunKind.Wave, id);

            if (repository.Worktrees(root).FirstOrDefault(tree => string.Equals(tree.Branch, wave, StringComparison.Ordinal)) is { Path: { } found })
            {
                return Result.Ok(found);
            }

            string place = Path.GetFullPath(Path.Combine(root, RunBranch.WorktreePath(root, RunKind.Wave, id)));

            // Paused or killed on another machine, the open wave is on the remote alone: it is taken up from there (D-252).
            if (!repository.RefExists(root, wave) && repository.RefExists(root, "origin/" + wave))
            {
                await LongProcess.Git(root, cancellationToken, "branch", wave, "origin/" + wave).ConfigureAwait(false);
            }

            (int opened, string said) = await LongProcess.Git(root, cancellationToken, "worktree", "add", place, wave).ConfigureAwait(false);

            return opened == 0
                ? Result.Ok(place)
                : Result.Fail<string>(Said($"Wave {id}'s worktree could not be opened at {place}: {said.Trim()}"));
        }

        /// <summary>
        /// Merges a finished wave into the series. When the series did not move while it ran, the result is the tree the
        /// wave's last merge was tested on, and that run is kept as the series'; otherwise the merge is tested.
        /// </summary>
        private async Task<Result<string>> MergeWave(string root, string series, string branch, string id, int number, CancellationToken cancellationToken)
        {
            string wave = RunBranch.NameOf(RunKind.Wave, id);
            string label = Said($"wave {number} ({id})");

            if (repository.CommitOf(root, "HEAD") is not { } before || !repository.IsAncestor(root, before, wave))
            {
                Result<MergeIntoRun.Response> tested = await mediator
                    .Send<MergeIntoRun.Command, MergeIntoRun.Response>(new MergeIntoRun.Command(RunKind.Series, series, wave, label), cancellationToken)
                    .ConfigureAwait(false);

                return tested.IsFailed ? tested.ToResult<string>()
                    : tested.Value.Outcome == MergeIntoRun.Outcome.Merged ? Result.Ok(tested.Value.Detail)
                    : Result.Fail<string>(tested.Value.Detail + " The series stops here; its waves so far are on its branch.");
            }

            (int merged, string said) = await LongProcess.Git(root, cancellationToken, "merge", "--no-ff", "--no-edit", "-m", "Merge " + label + " into " + branch, wave).ConfigureAwait(false);

            if (merged != 0)
            {
                await LongProcess.Git(root, cancellationToken, "merge", "--abort").ConfigureAwait(false);
                return Result.Fail<string>(Said($"{label} did not merge into {branch}: {said.Trim()}"));
            }

            // The wave's last merge evidence came in with it: the same tree, so it speaks for the series too.
            string from = MergeEvidence.DirectoryIn(root, RunKind.Wave, id);

            if (Directory.Exists(from) && repository.CommitOf(root, "HEAD") is { } head)
            {
                string to = MergeEvidence.DirectoryIn(root, RunKind.Series, series);

                if (Directory.Exists(to))
                {
                    Directory.Delete(to, recursive: true);
                }

                Directory.CreateDirectory(to);

                foreach (string file in Directory.EnumerateFiles(from))
                {
                    File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
                }

                await File.WriteAllTextAsync(Path.Combine(to, RecordEvidence.HeadFileName), head + "\n", cancellationToken).ConfigureAwait(false);
                await RunGit.Commit(root, Said($"Merge evidence: {label}, the tree its last merge was tested on"), cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);
            }

            return Result.Ok(Said($"{label} merged into {branch}; the series had not moved, so the wave's last test run stands for it."));
        }

        /// <summary>The blockers waves wrote, as keys: each joins the list, because a cycle on it waits on it.</summary>
        private async Task<IEnumerable<string>> Blockers(string branch, CancellationToken cancellationToken)
        {
            Result<ReadSuccessors.Response> read = await mediator
                .Send<ReadSuccessors.Query, ReadSuccessors.Response>(new ReadSuccessors.Query(branch), cancellationToken)
                .ConfigureAwait(false);

            return (read.ValueOrDefault?.Successors ?? [])
                .Where(standing => standing.Successor.Blocks is { Count: > 0 })
                .Select(standing => SeriesRecord.KeyOf(SeriesItemKind.Successor, standing.Successor.Slug));
        }

        private static async Task Discard(string root, string id, string place, CancellationToken cancellationToken)
        {
            await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", place).ConfigureAwait(false);
            await LongProcess.Git(root, cancellationToken, "branch", "-D", RunBranch.NameOf(RunKind.Wave, id)).ConfigureAwait(false);
        }

        private async Task Write(SeriesRecord record, string message, CancellationToken cancellationToken)
        {
            await File.WriteAllTextAsync(SeriesRecord.PathIn(solution.Path, record.Id), record.Write(), cancellationToken).ConfigureAwait(false);
            await RunGit.Commit(solution.Path, message, cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);
        }

        private static string Said(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
