using System.Globalization;
using System.Text;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Git;
using Sdlc.Core.Series;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Runs;

/// <summary>
/// Runs the wave checked out here, <c>wave/&lt;id&gt;</c>, to its end: takes its items if it has none, then carries
/// each to a merge -- planned if it needs it, built, merged with the suite run on the result -- at most its cycle buffer
/// in progress at once (D-234, D-236).
/// </summary>
/// <remarks>
/// <para><strong>It never knows how it is run.</strong> A person's <c>sdlc wave run</c> and a series run it the same
/// way; it opens no pull request and merges into nothing above it. What it hands back is its record.</para>
/// <para><strong>A wave holds no dependencies.</strong> It takes, from its pool, every ready item something else waits
/// on -- a blocker wave -- or, when there is none, everything ready -- a work wave. Two items that declare the same file
/// never build at once.</para>
/// <para><strong>Trouble is sorted, never left half done</strong> (D-235). A cycle that turns out to wait on another is
/// parked; one that needs work no cycle covers gets that work written as a successor and is parked on it; and either way
/// the wave starts nothing more, finishes what is running, and closes, so the blocker is handled in a wave of its own
/// straight away. A cycle that cannot be saved is taken out, its branch pushed.</para>
/// <para><strong>Only the binary writes the wave's branch.</strong> Each step that needs language runs in a worktree
/// of its own; each build in its cycle's. The binary merges what each committed, one at a time under the merge lock.</para>
/// </remarks>
public static class RunWave
{
    /// <summary>What an item no cycle has been opened for yet says.</summary>
    public const string NotStartedState = "not started";

    /// <summary>What an item merged into the wave says.</summary>
    public const string MergedState = "merged";

    /// <summary>What an item the wave never started, because it closed on a new blocker, says.</summary>
    public const string ReleasedState = "released";

    /// <summary>What an item the wave could not plan, and that waits for a person, says.</summary>
    public const string StoppedState = "stopped";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddRunWaveRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Runs the wave checked out here.</summary>
    /// <param name="Id">The wave's id.</param>
    /// <param name="PluginDirectory">This release's skills, which every process it starts loads.</param>
    /// <param name="Pool">
    /// The keys it may take from, when it has taken nothing yet: a series hands its list. Null for everything ready: a
    /// wave a person started takes the cycles its branch carries ready to build, or else the backlog.
    /// </param>
    /// <param name="Buffer">Its cycle buffer, or null to keep what its record says.</param>
    /// <param name="Progress">Told one line at each step, for whoever is waiting.</param>
    public sealed record Command(
        string Id,
        string PluginDirectory,
        IReadOnlyList<string>? Pool = null,
        int? Buffer = null,
        IProgress<string>? Progress = null) : IRequest<Response>;

    /// <summary>One thing a wave could take: what starts it, whether it is ready, and the keys of what it waits on.</summary>
    /// <param name="Kind">What starts it.</param>
    /// <param name="Ref">A successor's slug, or a cycle id.</param>
    /// <param name="Ready">Whether everything it waits on has merged where the wave runs.</param>
    /// <param name="WaitsOn">The keys of what it waits on: <c>successor:&lt;slug&gt;</c> or cycle ids.</param>
    public sealed record PoolItem(SeriesItemKind Kind, string Ref, bool Ready, IReadOnlyList<string> WaitsOn)
    {
        /// <summary>What names it, as the backlog does.</summary>
        public string Key => SeriesRecord.KeyOf(Kind, Ref);
    }

    /// <summary>Where each item ended.</summary>
    /// <param name="Item">The item's key.</param>
    /// <param name="Cycle">Its cycle, once it has one.</param>
    /// <param name="State">Where it stands.</param>
    public sealed record ItemState(string Item, string? Cycle, string State);

    /// <summary>The wave as it ended.</summary>
    /// <param name="Record">Its record, as written.</param>
    /// <param name="Items">Each item and where it stands.</param>
    public sealed record Response(WaveRecord Record, IReadOnlyList<ItemState> Items)
    {
        /// <summary>How many merged.</summary>
        public int Merged => Items.Count(item => item.State == MergedState);

        /// <summary>How many are parked.</summary>
        public int Parked => Items.Count(item => item.State == SeriesStatus.ParkedState);

        /// <summary>Whether the wave merged something or settled why something cannot go on.</summary>
        public bool MadeProgress => Record.MadeProgress(Merged, Parked);
    }

    /// <summary>Where one of a wave's items stands, from its record and its branch.</summary>
    /// <param name="record">The wave's record.</param>
    /// <param name="item">The item, its cycle resolved when it has one.</param>
    /// <param name="root">The wave's working copy.</param>
    /// <returns>The state.</returns>
    public static string StateOf(WaveRecord record, SeriesItem item, string root)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(item);

        string key = WaveRecord.KeyOf(item);

        if (record.TakenOutOf(item.Cycle) is not null)
        {
            return SeriesStatus.TakenOutState;
        }

        if (record.Stopped.Any(stopped => stopped.Item == key))
        {
            return StoppedState;
        }

        if (record.Released.Contains(key, StringComparer.Ordinal))
        {
            return ReleasedState;
        }

        if (item.Cycle is null || !CycleId.TryParse(item.Cycle, out CycleId? id))
        {
            return NotStartedState;
        }

        string state = SeriesStatus.StateOf(new Cycle(id.Value, root));
        return state == "built: pass" ? MergedState : state;
    }

    /// <summary>
    /// What a wave takes from its pool (D-236): every ready item something else in the pool waits on, most waited on
    /// first; or, when none is, everything ready. Never two that depend on each other: an item waiting on another is not
    /// ready until that one merged.
    /// </summary>
    /// <param name="candidates">Everything that could be taken, ready or waiting, against the wave's branch.</param>
    /// <param name="pool">The keys it may take from, or null for any.</param>
    /// <returns>What kind of wave it is, and its items in order.</returns>
    public static (WaveKind Kind, IReadOnlyList<SeriesItem> Items) Pick(IReadOnlyList<PoolItem> candidates, IReadOnlySet<string>? pool)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        List<PoolItem> inPool = [.. candidates.Where(candidate => pool is null || pool.Contains(candidate.Key))];
        List<PoolItem> ready = [.. inPool.Where(candidate => candidate.Ready)];

        // How many wait on each, directly or through each other.
        Dictionary<string, int> waiting = new(StringComparer.Ordinal);

        foreach (PoolItem candidate in ready)
        {
            HashSet<string> reached = new(StringComparer.Ordinal) { candidate.Key };

            for (bool grew = true; grew;)
            {
                grew = false;

                foreach (PoolItem other in inPool.Where(other => !reached.Contains(other.Key) && other.WaitsOn.Any(reached.Contains)))
                {
                    grew |= reached.Add(other.Key);
                }
            }

            waiting[candidate.Key] = reached.Count - 1;
        }

        List<PoolItem> blockers = [.. ready.Where(candidate => waiting[candidate.Key] > 0)];
        List<PoolItem> taken = blockers.Count > 0 ? blockers : ready;

        return (
            blockers.Count > 0 ? WaveKind.Blocker : WaveKind.Work,
            [
                .. taken
                    .Select((candidate, index) => (candidate, index))
                    .OrderByDescending(pair => waiting[pair.candidate.Key])
                    .ThenBy(pair => pair.index)
                    .Select(pair => new SeriesItem(pair.candidate.Kind, pair.candidate.Ref, pair.candidate.Kind == SeriesItemKind.Successor ? null : pair.candidate.Ref)),
            ]);
    }

    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository, TimeProvider clock) : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            string branch = RunBranch.NameOf(RunKind.Wave, request.Id);

            if (!string.Equals(repository.CurrentBranch(root), branch, StringComparison.Ordinal))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Wave {request.Id} runs in its worktree, on {branch}, and {root} is on {repository.CurrentBranch(root) ?? "no branch"}."));
            }

            Result<WaveRecord?> read = await WaveRecord.Read(root, request.Id, cancellationToken).ConfigureAwait(false);

            if (read.IsFailed)
            {
                return read.ToResult<Response>();
            }

            WaveRecord record = read.Value ?? WaveRecord.Start(request.Id, request.Buffer ?? WaveRecord.DefaultBuffer);
            record = request.Buffer is { } buffer ? record with { Buffer = Math.Max(1, buffer) } : record;
            ApprovalRequirement approval = (await SolutionDocument.ReadFile(root, cancellationToken).ConfigureAwait(false)).ValueOrDefault?.Approval ?? ApprovalRequirement.Required;

            if (read.Value is null)
            {
                Result<WaveRecord> taken = await Take(record, request, branch, approval, cancellationToken).ConfigureAwait(false);

                if (taken.IsFailed)
                {
                    return taken.ToResult<Response>();
                }

                record = taken.Value;
                await Save(record, "taken", cancellationToken).ConfigureAwait(false);
                request.Progress?.Report(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Wave {record.Id}: a {Kind(record.Kind)} wave of {record.Items.Count} item{(record.Items.Count == 1 ? string.Empty : "s")}."));
            }

            if (record.Closed is null)
            {
                record = await Run(record, request, branch, approval, cancellationToken).ConfigureAwait(false);
            }

            return Result.Ok(new Response(record, await States(record, cancellationToken).ConfigureAwait(false)));
        }

        /// <summary>What the wave takes, when it has taken nothing yet.</summary>
        private async Task<Result<WaveRecord>> Take(WaveRecord record, Command request, string branch, ApprovalRequirement approval, CancellationToken cancellationToken)
        {
            // A wave a person planned: the cycles its branch carries ready to build.
            if (request.Pool is null)
            {
                Result<ResolveCycle.Response> ready = await mediator
                    .Send<ResolveCycle.Query, ResolveCycle.Response>(new ResolveCycle.Query(NextStep.Build), cancellationToken)
                    .ConfigureAwait(false);

                if (ready.IsSuccess && ready.Value.Ready.Count > 0)
                {
                    return Result.Ok(record with
                    {
                        Kind = WaveKind.Given,
                        Items = [.. ready.Value.Ready.Select(candidate => new SeriesItem(SeriesItemKind.Approved, candidate.Id.ToString(), candidate.Id.ToString()))],
                    });
                }
            }

            Result<IReadOnlyList<SeriesScope.Candidate>> candidates = await SeriesScope.Candidates(approval, branch, mediator, cancellationToken).ConfigureAwait(false);

            if (candidates.IsFailed)
            {
                return candidates.ToResult<WaveRecord>();
            }

            (WaveKind kind, IReadOnlyList<SeriesItem> items) = Pick(
                [.. candidates.Value.Select(candidate => new PoolItem(candidate.Kind, candidate.Ref, candidate.Ready, candidate.WaitsOn))],
                request.Pool is null ? null : new HashSet<string>(request.Pool, StringComparer.Ordinal));
            return Result.Ok(record with { Kind = kind, Items = items });
        }

        /// <summary>Carries every item as far as it goes, then closes the wave.</summary>
        private async Task<WaveRecord> Run(WaveRecord record, Command request, string branch, ApprovalRequirement approval, CancellationToken cancellationToken)
        {
            string root = solution.Path;
            Dictionary<string, IReadOnlyList<string>> declared = [];
            HashSet<string> attempted = new(StringComparer.Ordinal);
            HashSet<string> ended = new(StringComparer.Ordinal);
            Dictionary<Task<Step>, string> running = [];
            bool closing = false;
            int work = 0;

            while (true)
            {
                record = await Resolved(record, cancellationToken).ConfigureAwait(false);

                if (!closing)
                {
                    bool recordsBusy = running.Values.Any(key => key.StartsWith("records:", StringComparison.Ordinal));

                    foreach (SeriesItem item in record.Items)
                    {
                        if (running.Count >= record.Buffer)
                        {
                            break;
                        }

                        string key = WaveRecord.KeyOf(item);

                        if (attempted.Contains(key) || running.ContainsValue(key) || running.ContainsValue("records:" + key))
                        {
                            continue;
                        }

                        string state = StateOf(record, item, root);

                        if (NeedsPlanning(item, state, approval))
                        {
                            if (recordsBusy)
                            {
                                continue;
                            }

                            attempted.Add(key);
                            recordsBusy = true;
                            request.Progress?.Report("Planning " + key + ".");
                            running[PlanStep(record, item, request, branch, ++work, cancellationToken)] = "records:" + key;
                        }
                        else if (state == SeriesStatus.Planned && item.Cycle is { } cycle && CycleId.TryParse(cycle, out CycleId? id))
                        {
                            // Two cycles that declare the same file never build at once: the later waits for the earlier.
                            IReadOnlyList<string> mine = await Declared(id.Value, declared, cancellationToken).ConfigureAwait(false);
                            bool shares = false;

                            foreach (string other in running.Values.Where(value => !value.StartsWith("records:", StringComparison.Ordinal)))
                            {
                                if (CycleId.TryParse(other, out CycleId? building)
                                    && (await Declared(building.Value, declared, cancellationToken).ConfigureAwait(false)).Intersect(mine, StringComparer.OrdinalIgnoreCase).Any())
                                {
                                    shares = true;
                                }
                            }

                            if (shares)
                            {
                                continue;
                            }

                            attempted.Add(key);
                            request.Progress?.Report("Building cycle " + cycle + ".");
                            running[BuildStep(id.Value, branch, request.PluginDirectory, cancellationToken)] = cycle;
                        }
                    }
                }

                if (running.Count == 0)
                {
                    break;
                }

                Task<Step> done = await Task.WhenAny(running.Keys).ConfigureAwait(false);
                running.Remove(done);
                Step step = await done.ConfigureAwait(false);
                (record, bool parked) = await Settle(record, step, request, branch, approval, ++work, cancellationToken).ConfigureAwait(false);
                ended.Add(step.Key);

                // A cycle parked -- on a cycle not merged, or on a blocker the wave just wrote -- closes the wave: what is
                // running finishes, nothing more starts, and the blocker gets a wave of its own straight away (D-235).
                if (parked && !closing)
                {
                    closing = true;
                    request.Progress?.Report("A blocker was found: the wave finishes what is running and closes.");
                }
            }

            record = await Resolved(record, cancellationToken).ConfigureAwait(false);
            List<string> released = [];

            foreach (SeriesItem item in record.Items)
            {
                string key = WaveRecord.KeyOf(item);
                string state = StateOf(record, item, root);

                if (!attempted.Contains(key) && state is NotStartedState or SeriesStatus.BeingPlanned or SeriesStatus.Planned)
                {
                    released.Add(key);
                }
            }

            record = record with { Released = [.. record.Released, .. released], Closed = clock.GetUtcNow() };
            await Save(record, "closed", cancellationToken).ConfigureAwait(false);
            await RunGit.Push(root, branch, cancellationToken).ConfigureAwait(false);
            return record;
        }

        /// <summary>Folds one finished step into the wave. True when it left a cycle parked.</summary>
        private async Task<(WaveRecord Record, bool Parked)> Settle(
            WaveRecord record,
            Step step,
            Command request,
            string branch,
            ApprovalRequirement approval,
            int work,
            CancellationToken cancellationToken)
        {
            string root = solution.Path;
            step = await Merged(step, record.Id, cancellationToken).ConfigureAwait(false);

            if (step.Planning)
            {
                record = await Resolved(record, cancellationToken).ConfigureAwait(false);
                SeriesItem? item = record.Items.FirstOrDefault(candidate => WaveRecord.KeyOf(candidate) == step.Key);
                string state = item is null ? NotStartedState : StateOf(record, item, root);

                if (state == SeriesStatus.ParkedState)
                {
                    request.Progress?.Report(step.Key + " waits on work not merged yet: parked.");
                    return (record, true);
                }

                if (state is NotStartedState or SeriesStatus.BeingPlanned || step.Failure is not null)
                {
                    string reason = step.Failure ?? step.Said ?? "its planning ended without a plan.";
                    request.Progress?.Report(step.Key + " could not be planned: " + reason);
                    record = record with { Stopped = [.. record.Stopped, new Stopped(step.Key, reason)] };
                    await Save(record, "stopped " + step.Key, cancellationToken).ConfigureAwait(false);
                }

                return (record, false);
            }

            if (step.Merged)
            {
                request.Progress?.Report(step.Detail);
                return (record, false);
            }

            // A cycle that did not make it is judged once, where nobody approves plans: the blocker it needs is written
            // and it is parked on it, or it is taken out.
            if (approval == ApprovalRequirement.None && CycleId.TryParse(step.Key, out CycleId? stopped))
            {
                Step judged = await Merged(await JudgeStep(record, stopped.Value, step, request, branch, work, cancellationToken).ConfigureAwait(false), record.Id, cancellationToken).ConfigureAwait(false);
                record = await Resolved(record, cancellationToken).ConfigureAwait(false);

                if (SeriesStatus.StateOf(new Cycle(stopped.Value, root)) == SeriesStatus.ParkedState)
                {
                    Result<ReadSuccessors.Response> successors = await mediator
                        .Send<ReadSuccessors.Query, ReadSuccessors.Response>(new ReadSuccessors.Query(branch), cancellationToken)
                        .ConfigureAwait(false);
                    List<Opened> opened =
                    [
                        .. (successors.ValueOrDefault?.Successors ?? [])
                            .Select(standing => standing.Successor)
                            .Where(successor => successor.Blocks?.Contains(stopped.Value) == true)
                            .Where(successor => !record.Opened.Any(known => known.Successor == successor.Slug))
                            .Select(successor => new Opened(successor.Slug, stopped.Value.ToString())),
                    ];

                    record = record with { Opened = [.. record.Opened, .. opened] };
                    await Save(record, "parks " + stopped.Value, cancellationToken).ConfigureAwait(false);
                    request.Progress?.Report(string.Create(
                        CultureInfo.InvariantCulture,
                        $"Cycle {stopped.Value} needs {(opened.Count > 0 ? string.Join(", ", opened.Select(o => "successor:" + o.Successor)) : "work not merged yet")} first: parked."));
                    return (record, true);
                }

                if (judged.Failure is not null)
                {
                    request.Progress?.Report("Judging cycle " + stopped.Value + " did not finish: " + judged.Failure);
                }
            }

            record = record with { TakenOut = [.. record.TakenOut, new TakenOut(step.Key, step.Detail, step.Branch!, step.Pushed)] };
            await Save(record, "takes out " + step.Key, cancellationToken).ConfigureAwait(false);
            request.Progress?.Report(step.Detail + " Taken out.");
            return (record, false);
        }

        private static bool NeedsPlanning(SeriesItem item, string state, ApprovalRequirement approval) =>
            approval == ApprovalRequirement.None
                ? state is NotStartedState or SeriesStatus.BeingPlanned || (item.Kind == SeriesItemKind.Parked && state == SeriesStatus.ParkedState)
                : item.Kind == SeriesItemKind.Parked && state == SeriesStatus.ParkedState;

        /// <summary>Plans one item in a worktree of its own, and merges what it committed.</summary>
        private async Task<Step> PlanStep(WaveRecord record, SeriesItem item, Command request, string branch, int work, CancellationToken cancellationToken)
        {
            await Task.Yield();
            string key = WaveRecord.KeyOf(item);
            return await InRecordsWorktree(
                branch,
                record.Id,
                work,
                key,
                place => WaveSteps.PromptFor(record.Id, WaveStep.Plan, key),
                request.PluginDirectory,
                "planning " + key,
                planning: true,
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Judges one stopped cycle in a worktree of its own, and merges what it committed.</summary>
        private async Task<Step> JudgeStep(WaveRecord record, CycleId cycle, Step stopped, Command request, string branch, int work, CancellationToken cancellationToken)
        {
            string file = Path.Combine(Path.GetTempPath(), "sdlc-stops-" + Guid.NewGuid().ToString("N") + ".md");

            try
            {
                StringBuilder text = new();
                text.AppendLine("# Cycle " + cycle + " stopped");
                text.AppendLine();
                text.AppendLine(stopped.Detail);

                if (stopped.Said is { Length: > 0 } said)
                {
                    text.AppendLine();
                    text.AppendLine("What its build handed back:");
                    text.AppendLine();
                    text.AppendLine(said.Trim());
                }

                await File.WriteAllTextAsync(file, text.ToString(), cancellationToken).ConfigureAwait(false);
                request.Progress?.Report("Judging what stopped cycle " + cycle + ".");

                return await InRecordsWorktree(
                    branch,
                    record.Id,
                    work,
                    cycle.ToString(),
                    _ => WaveSteps.PromptFor(record.Id, WaveStep.Stops, cycle.ToString(), file),
                    request.PluginDirectory,
                    "judging cycle " + cycle,
                    planning: false,
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                File.Delete(file);
            }
        }

        /// <summary>
        /// Runs a step that needs language in a worktree of its own, taken from the wave's latest, then merges what it
        /// committed into the wave -- records alone, so no suite runs -- and takes the worktree away.
        /// </summary>
        private async Task<Step> InRecordsWorktree(
            string branch,
            string wave,
            int work,
            string key,
            Func<string, string> prompt,
            string plugin,
            string label,
            bool planning,
            CancellationToken cancellationToken)
        {
            string root = solution.Path;
            string workBranch = string.Create(CultureInfo.InvariantCulture, $"wave-work/{wave}-{work}");
            string place = Path.GetFullPath(Path.Combine(root, RunBranch.WorktreePath(root, RunKind.Wave, wave) + "-work-" + work.ToString(CultureInfo.InvariantCulture)));

            (int opened, string openedSaid) = await LongProcess.Git(root, cancellationToken, "worktree", "add", "--no-track", "-b", workBranch, place, branch).ConfigureAwait(false);

            if (opened != 0)
            {
                return new Step(key, planning, false, null, label + " could not open its worktree: " + openedSaid.Trim(), null, false, openedSaid.Trim());
            }

            try
            {
                Result<AgentExit> exit = await mediator
                    .Send<WaveSteps.Launch, AgentExit>(new WaveSteps.Launch(place, prompt(place), plugin), cancellationToken)
                    .ConfigureAwait(false);

                await RunGit.Commit(place, "Wave " + wave + ": " + label, cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);

                string? failure = exit.IsFailed ? string.Join("; ", exit.Errors.Select(error => error.Message))
                    : !exit.Value.Succeeded ? exit.Value.Problem ?? "it exited " + exit.Value.ExitCode.ToString(CultureInfo.InvariantCulture)
                    : null;

                return new Step(key, planning, false, null, label, exit.ValueOrDefault?.Said, false, failure, Records: workBranch);
            }
            finally
            {
                await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", place).ConfigureAwait(false);
            }
        }

        /// <summary>Builds one cycle on its own branch, and hands it back to be merged when it passed.</summary>
        private async Task<Step> BuildStep(CycleId id, string branch, string plugin, CancellationToken cancellationToken)
        {
            await Task.Yield();

            string root = solution.Path;
            string build = id.BranchName(CycleBranchKind.BuildUnattended);
            string verify = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString(), Cycle.FileNameOf(ArtifactKind.Verify));
            string? said = null;

            // A cycle that passed on its branch before the wave stopped is merged as it stands, never built again.
            if (!(repository.RefExists(root, build) && Passed(root, build, verify)))
            {
                Result<string> place = await Open(root, branch, build, id, cancellationToken).ConfigureAwait(false);

                if (place.IsFailed)
                {
                    return await Leave(id, build, string.Join("; ", place.Errors.Select(error => error.Message)), null, cancellationToken).ConfigureAwait(false);
                }

                Result<AgentExit> exit = await mediator
                    .Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(id, place.Value, plugin, InRun: true), cancellationToken)
                    .ConfigureAwait(false);

                if (exit.IsFailed)
                {
                    return await Leave(id, build, string.Join("; ", exit.Errors.Select(error => error.Message)), null, cancellationToken).ConfigureAwait(false);
                }

                // A command the build was refused is named with how to grant it, so a refusal never reads as a failing test (D-224).
                said = exit.Value.Refused.Count == 0
                    ? exit.Value.Said ?? exit.Value.Problem
                    : string.Join("\n\n", new[] { exit.Value.Said ?? exit.Value.Problem, BuildRun.RenderRefused(exit.Value.Refused) }.OfType<string>());

                if (!Passed(root, build, verify))
                {
                    return await Leave(
                        id,
                        build,
                        string.Create(CultureInfo.InvariantCulture, $"Cycle {id} did not pass its verification, so it was not merged."),
                        said,
                        cancellationToken).ConfigureAwait(false);
                }
            }

            return new Step(id.ToString(), false, false, build, "passed", said, false, null, Passed: true);
        }

        /// <summary>Merges what a step left to merge, on the driver's thread: a passing cycle, or a step's records.</summary>
        private async Task<Step> Merged(Step step, string wave, CancellationToken cancellationToken)
        {
            if (step.Records is { } records)
            {
                Result<MergeIntoRun.Response> taken = await mediator
                    .Send<MergeIntoRun.Command, MergeIntoRun.Response>(new MergeIntoRun.Command(RunKind.Wave, wave, records, step.Detail), cancellationToken)
                    .ConfigureAwait(false);
                await LongProcess.Git(solution.Path, cancellationToken, "branch", "-D", records).ConfigureAwait(false);

                string? failure = taken.IsFailed ? string.Join("; ", taken.Errors.Select(error => error.Message))
                    : taken.Value.Outcome != MergeIntoRun.Outcome.Merged ? taken.Value.Detail
                    : null;

                return step with { Records = null, Failure = step.Failure ?? failure };
            }

            if (!step.Passed || !CycleId.TryParse(step.Key, out CycleId? id))
            {
                return step;
            }

            string build = step.Branch!;
            Result<MergeIntoRun.Response> merged = await mediator
                .Send<MergeIntoRun.Command, MergeIntoRun.Response>(new MergeIntoRun.Command(RunKind.Wave, wave, build, "cycle " + id), cancellationToken)
                .ConfigureAwait(false);

            if (merged.IsSuccess && merged.Value.Outcome == MergeIntoRun.Outcome.Merged)
            {
                Remove(solution.Path, build);
                return step with { Merged = true, Passed = false, Detail = merged.Value.Detail };
            }

            Step left = await Leave(id.Value, build, merged.IsSuccess ? merged.Value.Detail : string.Join("; ", merged.Errors.Select(error => error.Message)), step.Said, cancellationToken).ConfigureAwait(false);
            return left;
        }

        /// <summary>A cycle that did not make it: its branch pushed when there is a remote.</summary>
        private async Task<Step> Leave(CycleId id, string build, string why, string? said, CancellationToken cancellationToken)
        {
            bool pushed = repository.RefExists(solution.Path, build) && await RunGit.Push(solution.Path, build, cancellationToken).ConfigureAwait(false);
            string detail = string.Create(CultureInfo.InvariantCulture, $"{why} Its work is on {build}{(pushed ? ", pushed" : string.Empty)}.");
            return new Step(id.ToString(), false, false, build, detail, said, pushed, null);
        }

        /// <summary>The cycle's worktree, opened from the wave's latest, or found and brought up to it.</summary>
        private async Task<Result<string>> Open(string root, string branch, string build, CycleId id, CancellationToken cancellationToken)
        {
            string place = Path.GetFullPath(Path.Combine(root, BuildRun.WorktreePath(root, id)));

            if (repository.Worktrees(root).FirstOrDefault(tree => string.Equals(tree.Branch, build, StringComparison.Ordinal)) is { Path: { } found })
            {
                place = found;
            }
            else
            {
                (int opened, string said) = repository.RefExists(root, build)
                    ? await LongProcess.Git(root, cancellationToken, "worktree", "add", place, build).ConfigureAwait(false)
                    : await LongProcess.Git(root, cancellationToken, "worktree", "add", "--no-track", "-b", build, place, branch).ConfigureAwait(false);

                if (opened != 0)
                {
                    return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s worktree could not be opened at {place}: {said.Trim()}"));
                }
            }

            // A branch built before -- a cycle parked and taken back, or a build the wave stopped partway through -- takes
            // the wave's latest first, so what it builds on includes everything merged since.
            (int caught, string caughtSaid) = await LongProcess.Git(place, cancellationToken, "merge", "--no-edit", branch).ConfigureAwait(false);

            if (caught != 0)
            {
                await LongProcess.Git(place, cancellationToken, "merge", "--abort").ConfigureAwait(false);
                return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s branch cannot take {branch}'s latest: {caughtSaid.Trim()}"));
            }

            return Result.Ok(place);
        }

        private bool Passed(string root, string build, string verify) =>
            repository.ReadAt(root, build, verify) is { } text
            && Frontmatter.Read(text, verify) is { IsSuccess: true } split
            && string.Equals(Frontmatter.Key(split.Value.Yaml, "outcome")?.Trim(), "pass", StringComparison.OrdinalIgnoreCase);

        private void Remove(string root, string build)
        {
            if (repository.Worktrees(root).FirstOrDefault(tree => string.Equals(tree.Branch, build, StringComparison.Ordinal)) is { Path: { } place })
            {
                repository.Git(root, "worktree remove --force \"" + place + "\"");
            }
        }

        private async Task<IReadOnlyList<string>> Declared(CycleId id, Dictionary<string, IReadOnlyList<string>> known, CancellationToken cancellationToken)
        {
            if (known.TryGetValue(id.ToString(), out IReadOnlyList<string>? files))
            {
                return files;
            }

            string plan = new Cycle(id, solution.Path).PathOf(ArtifactKind.Plan);
            files = File.Exists(plan)
                ? [.. DeclaredFiles.Read(await File.ReadAllTextAsync(plan, cancellationToken).ConfigureAwait(false)).Where(path => !DeclaredFiles.IsFrameworkOwned(path))]
                : [];
            known[id.ToString()] = files;
            return files;
        }

        /// <summary>The record with each successor item's cycle filled in, once its intent records it as the lead.</summary>
        private async Task<WaveRecord> Resolved(WaveRecord record, CancellationToken cancellationToken)
        {
            Dictionary<string, IReadOnlyList<CycleId>> started = await ReadSuccessors.Starts(solution.Path, cancellationToken).ConfigureAwait(false);

            return record with
            {
                Items =
                [
                    .. record.Items.Select(item => item.Cycle is null
                        && item.Kind == SeriesItemKind.Successor
                        && started.TryGetValue(item.Ref, out IReadOnlyList<CycleId>? cycles)
                        && cycles.Count > 0
                            ? item with { Cycle = cycles.Order().Last().ToString() }
                            : item),
                ],
            };
        }

        private async Task<IReadOnlyList<ItemState>> States(WaveRecord record, CancellationToken cancellationToken)
        {
            record = await Resolved(record, cancellationToken).ConfigureAwait(false);
            return [.. record.Items.Select(item => new ItemState(WaveRecord.KeyOf(item), item.Cycle, StateOf(record, item, solution.Path)))];
        }

        private async Task Save(WaveRecord record, string what, CancellationToken cancellationToken)
        {
            await record.Write(solution.Path, cancellationToken).ConfigureAwait(false);
            await RunGit.Commit(solution.Path, "Wave " + record.Id + ": " + what, cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);
        }

        private static string Kind(WaveKind kind) => kind switch
        {
            WaveKind.Blocker => "blocker",
            WaveKind.Given => "planned",
            _ => "work",
        };
    }

    /// <summary>One finished step: a plan, a judgement, or a build.</summary>
    /// <remarks>
    /// A step only ever works in a worktree of its own; what it leaves to merge -- a passing cycle's branch, or the records
    /// a step committed -- is merged by the driver, one at a time, so nothing else writes the wave's worktree meanwhile.
    /// </remarks>
    private sealed record Step(string Key, bool Planning, bool Merged, string? Branch, string Detail, string? Said, bool Pushed, string? Failure, bool Passed = false, string? Records = null);
}
