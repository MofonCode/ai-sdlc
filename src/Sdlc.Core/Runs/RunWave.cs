using System.Globalization;
using System.Text;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Deviations;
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
    /// <param name="Until">
    /// The run's time limit, or null for none: before it the wave stops starting work, then stops what is running, pushes
    /// everything and pauses, open, to be run again (D-252).
    /// </param>
    /// <param name="Finish">
    /// True to close the wave where it stands, starting nothing: what it never started or never built is released, a
    /// build that reached no merge is taken out with nothing to ask, and its branch pushed (D-252).
    /// </param>
    public sealed record Command(
        string Id,
        string PluginDirectory,
        IReadOnlyList<string>? Pool = null,
        int? Buffer = null,
        IProgress<RunEvent>? Progress = null,
        DateTimeOffset? Until = null,
        bool Finish = false) : IRequest<Response>;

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
    /// The cycles of a series' list a wave carries unasked (D-247): each planned on the wave's branch -- its plan written,
    /// not parked, no verify -- and so never merged. A wave left it planned, or took it out once; either way its plan
    /// stands, and its build branch, where one was pushed, is taken up where it stopped rather than started again.
    /// </summary>
    /// <param name="pool">The keys the series hands the wave.</param>
    /// <param name="root">The wave's working copy.</param>
    /// <returns>Each such cycle, ready, waiting on nothing: a cycle's predecessors merged before it was planned.</returns>
    public static IReadOnlyList<PoolItem> Carried(IEnumerable<string> pool, string root)
    {
        ArgumentNullException.ThrowIfNull(pool);

        return
        [
            .. pool
                .Select(key => CycleId.TryParse(key, out CycleId? id) ? id : null)
                .OfType<CycleId>()
                .Where(id => SeriesStatus.StateOf(new Cycle(id, root)) == SeriesStatus.Planned)
                .Select(id => new PoolItem(SeriesItemKind.Planned, id.ToString(), true, [])),
        ];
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

    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository, TimeProvider clock, IHostFacts host) : IRequestHandler<Command, Response>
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

            // Finished before it took anything: it closes empty, and whoever runs it reads that as nothing left.
            if (read.Value is null && request.Finish)
            {
                record = record with { Closed = clock.GetUtcNow() };
                await Save(record, "closed, finished before it took anything", cancellationToken).ConfigureAwait(false);
                return Result.Ok(new Response(await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false), []));
            }

            if (read.Value is null)
            {
                Result<WaveRecord> taken = await Take(record, request, branch, approval, cancellationToken).ConfigureAwait(false);

                if (taken.IsFailed)
                {
                    return taken.ToResult<Response>();
                }

                record = taken.Value;
                await Save(record, "taken", cancellationToken).ConfigureAwait(false);
                request.Progress.Info(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Wave {record.Id}: a {Kind(record.Kind)} wave of {record.Items.Count} item{(record.Items.Count == 1 ? string.Empty : "s")}."));
            }

            if (record.Closed is null && request.Finish)
            {
                record = await Finish(record, request, branch, cancellationToken).ConfigureAwait(false);
            }
            else if (record.Closed is null)
            {
                // Paused before, it runs again from where it stood: the pause is cleared, and what it pushed is taken up.
                if (record.Paused is not null)
                {
                    record = record with { Paused = null };
                    await Save(record, "taken up after its pause", cancellationToken).ConfigureAwait(false);
                }

                record = await Run(record, request, branch, approval, cancellationToken).ConfigureAwait(false);
            }

            return Result.Ok(new Response(record, await States(record, cancellationToken).ConfigureAwait(false)));
        }

        /// <summary>
        /// Closes the wave where it stands, starting nothing (D-252): an item never started, or planned and never built, is
        /// released; a cycle with a build that reached no merge is taken out with nothing to ask, its branch pushed, so the
        /// next series takes it up where it stopped (D-250).
        /// </summary>
        private async Task<WaveRecord> Finish(WaveRecord record, Command request, string branch, CancellationToken cancellationToken)
        {
            string root = solution.Path;
            record = await Resolved(record with { Paused = null }, cancellationToken).ConfigureAwait(false);
            List<string> released = [];
            List<TakenOut> takenOut = [];

            foreach (SeriesItem item in record.Items)
            {
                string key = WaveRecord.KeyOf(item);
                string state = StateOf(record, item, root);

                if (state is MergedState or SeriesStatus.TakenOutState or StoppedState or ReleasedState or SeriesStatus.ParkedState)
                {
                    continue;
                }

                string? build = item.Cycle is { } named && CycleId.TryParse(named, out CycleId? id) ? id.Value.BranchName(CycleBranchKind.BuildUnattended) : null;
                bool built = build is not null && (repository.RefExists(root, build) || repository.RefExists(root, "origin/" + build));

                if (!built)
                {
                    released.Add(key);
                    continue;
                }

                bool pushed = repository.RefExists(root, build!)
                    ? await RunGit.Push(root, build!, cancellationToken).ConfigureAwait(false)
                    : repository.RefExists(root, "origin/" + build);
                takenOut.Add(new TakenOut(item.Cycle!, string.Create(CultureInfo.InvariantCulture, $"The series was finished before cycle {item.Cycle}'s build was merged."), build!, pushed));
            }

            record = record with
            {
                TakenOut = [.. record.TakenOut, .. takenOut],
                Released = [.. record.Released, .. released],
                Closed = clock.GetUtcNow(),
            };
            await Save(record, "closed where it stood: the series was finished", cancellationToken).ConfigureAwait(false);
            request.Progress.Info(string.Create(
                CultureInfo.InvariantCulture,
                $"Wave {record.Id} closed where it stood: {released.Count} released, {takenOut.Count} left on {(takenOut.Count == 1 ? "its build branch" : "their build branches")} for the next series."));
            return await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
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

            IReadOnlyList<LeftOut.Standing> leftOut = approval == ApprovalRequirement.None ? await LeftOut.Find(solution.Path, repository, cancellationToken).ConfigureAwait(false) : [];
            Result<IReadOnlyList<SeriesScope.Candidate>> candidates = await SeriesScope.Candidates(approval, branch, mediator, leftOut, cancellationToken).ConfigureAwait(false);

            if (candidates.IsFailed)
            {
                return candidates.ToResult<WaveRecord>();
            }

            // A series' own cycles planned here and never merged are carried, so none is left planned and unbuilt (D-247);
            // one also a candidate -- left out and ready again -- is taken once, as the candidate says.
            List<PoolItem> pool = [.. candidates.Value.Select(candidate => new PoolItem(candidate.Kind, candidate.Ref, candidate.Ready, candidate.WaitsOn))];
            // One left out with questions nobody answered is never carried: it waits for a person (D-250).
            HashSet<string> waits = new(leftOut.Where(standing => !standing.Ready).Select(standing => standing.Cycle.ToString()), StringComparer.Ordinal);
            IReadOnlyList<PoolItem> carried = request.Pool is null || approval != ApprovalRequirement.None ? [] : Carried(request.Pool, solution.Path);
            pool.AddRange(carried.Where(item => !waits.Contains(item.Key) && pool.All(known => known.Key != item.Key)));

            (WaveKind kind, IReadOnlyList<SeriesItem> items) = Pick(pool, request.Pool is null ? null : new HashSet<string>(request.Pool, StringComparer.Ordinal));

            foreach (SeriesItem steered in items.Where(item => item.Kind == SeriesItemKind.Steered))
            {
                Result brought = await TakeUp(steered.Ref, record.Id, cancellationToken).ConfigureAwait(false);

                if (brought.IsFailed)
                {
                    return brought.ToResult<WaveRecord>();
                }
            }

            return Result.Ok(record with { Kind = kind, Items = items });
        }

        /// <summary>
        /// Brings a steered cycle's documents from its plan branch onto the wave's, as the person left them, and commits
        /// them: the wave reads them again before it builds (D-250). Its build branch, where it has one, is taken up as it is.
        /// </summary>
        private async Task<Result> TakeUp(string cycle, string wave, CancellationToken cancellationToken)
        {
            string root = solution.Path;
            string plan = CycleId.TryParse(cycle, out CycleId? id) ? id.Value.BranchName(CycleBranchKind.Plan) : cycle;
            string folder = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, cycle);
            string? from = new[] { "origin/" + plan, plan }.FirstOrDefault(name => repository.RefExists(root, name));

            if (from is null)
            {
                return Result.Fail(string.Create(CultureInfo.InvariantCulture, $"Cycle {cycle} was steered on {plan}, which this clone no longer has."));
            }

            (int code, string said) = await LongProcess.Git(root, cancellationToken, "checkout", from, "--", folder).ConfigureAwait(false);

            if (code != 0)
            {
                return Result.Fail(string.Create(CultureInfo.InvariantCulture, $"Cycle {cycle}'s documents could not be taken from {from}: {said.Trim()}"));
            }

            await RunGit.Commit(root, string.Create(CultureInfo.InvariantCulture, $"Wave {wave}: takes up {cycle} as steered on {plan}"), cancellationToken, folder).ConfigureAwait(false);
            return Result.Ok();
        }

        /// <summary>Carries every item as far as it goes, then closes the wave -- or stops it partway, on host trouble a wait does not mend.</summary>
        private async Task<WaveRecord> Run(WaveRecord record, Command request, string branch, ApprovalRequirement approval, CancellationToken cancellationToken)
        {
            string root = solution.Path;
            Dictionary<string, IReadOnlyList<string>> declared = [];
            HashSet<string> attempted = new(StringComparer.Ordinal);

            // A steered cycle is read again once in a wave, then built: planned, its state is the same as before.
            HashSet<string> readAgain = new(StringComparer.Ordinal);
            Dictionary<Task<Step>, string> running = [];
            HostPause pause = new();
            bool closing = false;
            string? stopping = null;
            int work = 0;
            WaveWatch watch = new(root, request.Progress, clock);

            // The run's time limit (D-252): nothing starts after the first moment, what runs is stopped at the second, and
            // the wave pauses, open, everything pushed. Steps take a token of their own, so stopping them stops nothing else.
            DateTimeOffset? stopStarting = request.Until is { } until ? RunDeadline.StopStarting(until) : null;
            DateTimeOffset? stopAll = request.Until is { } limit ? RunDeadline.StopAll(limit) : null;
            bool winding = false;
            bool paused = false;
            Dictionary<string, (string Branch, string Place)> workPlaces = new(StringComparer.Ordinal);
            using var steps = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            await using (watch.ConfigureAwait(false))
            {
                while (true)
                {
                    record = await Resolved(record, cancellationToken).ConfigureAwait(false);

                    if (!winding && stopStarting is { } windDown && clock.GetUtcNow() >= windDown)
                    {
                        winding = true;
                        request.Progress.Warning(string.Create(
                            CultureInfo.InvariantCulture,
                            $"The run's time limit is near: nothing new starts. What is running finishes if it can by {stopAll:yyyy-MM-dd HH:mm} UTC, then is stopped and pushed, and the wave pauses to be run again."));
                    }

                    if (!closing && !winding && !pause.Holds(clock.GetUtcNow()))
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

                            if (NeedsPlanning(item, state, approval) && !(item.Kind == SeriesItemKind.Steered && readAgain.Contains(key)))
                            {
                                if (recordsBusy)
                                {
                                    continue;
                                }

                                attempted.Add(key);
                                readAgain.Add(key);
                                recordsBusy = true;
                                int number = ++work;
                                request.Progress.Info("Planning " + key + ".");
                                watch.Add("records:" + key, "planning " + key, WorkBranch(record.Id, number), repository.CommitOf(root, "HEAD"));
                                workPlaces["records:" + key] = (WorkBranch(record.Id, number), WorkPlace(root, record.Id, number));
                                running[PlanStep(record, item, request, branch, number, steps.Token)] = "records:" + key;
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
                                request.Progress.Info("Building cycle " + cycle + ".");
                                string build = id.Value.BranchName(CycleBranchKind.BuildUnattended);
                                watch.Add(cycle, "building cycle " + cycle, build, repository.CommitOf(root, build) ?? repository.CommitOf(root, "HEAD"));
                                running[BuildStep(id.Value, branch, request.PluginDirectory, request.Progress, steps.Token)] = cycle;
                            }
                        }
                    }

                    DateTimeOffset now = clock.GetUtcNow();

                    if (running.Count == 0)
                    {
                        // Out of time with work left: the wave pauses rather than release it.
                        if (winding && !closing)
                        {
                            paused = record.Items.Any(item => StateOf(record, item, root) is NotStartedState or SeriesStatus.BeingPlanned or SeriesStatus.Planned);
                            break;
                        }

                        // Nothing running, and the host is not back yet: wait it out, then take up what is left.
                        if (!closing && pause.Until is { } back && back > now)
                        {
                            await Task.Delay(back - now, clock, cancellationToken).ConfigureAwait(false);
                            Resume(pause, watch, request);
                            continue;
                        }

                        break;
                    }

                    Task<Task<Step>> finished = Task.WhenAny(running.Keys);

                    // Out of time: what is running gets until the last margin, then is stopped and pushed (D-252).
                    if (winding && stopAll is { } hard
                        && await Task.WhenAny(finished, Task.Delay(hard > now ? hard - now : TimeSpan.Zero, clock, cancellationToken)).ConfigureAwait(false) != finished)
                    {
                        await StopAll(running, workPlaces, steps, request, cancellationToken).ConfigureAwait(false);
                        paused = true;
                        break;
                    }

                    // Two times are reason enough to look again before a step lands: the host back, so what was held back can
                    // start, and the run's wind-down, so a build running through it is stopped at the last margin rather than
                    // killed with the run. Waiting on the step alone, a build longer than the margins never heard the time
                    // limit (D-257).
                    DateTimeOffset? hostBack = !closing && !winding && pause.Until is { } resume && resume > now ? resume : null;
                    DateTimeOffset? windsDown = !winding && stopStarting is { } wind && wind > now ? wind : null;

                    if (Earlier(hostBack, windsDown) is { } look
                        && await Task.WhenAny(finished, Task.Delay(look - now, clock, cancellationToken)).ConfigureAwait(false) != finished)
                    {
                        if (hostBack is { } over && over <= look)
                        {
                            Resume(pause, watch, request);
                        }

                        continue;
                    }

                    Task<Step> done = await finished.ConfigureAwait(false);
                    string ran = running[done];
                    running.Remove(done);
                    watch.Remove(ran);
                    Step step = await done.ConfigureAwait(false);

                    // The host would not do the work: the step runs again once it is back, and the person is told, never
                    // left to read an item that "could not be planned" (D-239).
                    if (step.Trouble is { } trouble)
                    {
                        step = await Merged(step, record.Id, cancellationToken).ConfigureAwait(false);
                        attempted.Remove(step.Key);
                        (record, string? stop) = await HostWasOut(record, pause, trouble, step.Key, request, watch, cancellationToken).ConfigureAwait(false);

                        if (stop is not null && stopping is null)
                        {
                            stopping = stop;
                            closing = true;
                        }

                        continue;
                    }

                    (record, bool parked, HostTrouble? judging) = await Settle(record, step, request, branch, approval, ++work, cancellationToken).ConfigureAwait(false);

                    // Pushed as each step lands, so a run killed outright loses at most the step in hand, never the wave's
                    // record (D-252). A push that fails here is told when the wave closes or pauses.
                    await RunGit.TryPush(root, branch, cancellationToken).ConfigureAwait(false);

                    if (judging is not null)
                    {
                        attempted.Remove(step.Key);
                        (record, string? stop) = await HostWasOut(record, pause, judging, step.Key, request, watch, cancellationToken).ConfigureAwait(false);

                        if (stop is not null && stopping is null)
                        {
                            stopping = stop;
                            closing = true;
                        }

                        continue;
                    }

                    pause.Worked();

                    // An item was attempted for its planning alone: once planned, it is free to be built in this wave, and
                    // released if the wave closes first. One that could not be planned reads as stopped, so it starts nothing.
                    if (step.Planning && !parked)
                    {
                        attempted.Remove(step.Key);
                    }

                    // A cycle parked -- on a cycle not merged, or on a blocker the wave just wrote -- closes the wave: what
                    // is running finishes, nothing more starts, and the blocker gets a wave of its own straight away (D-235).
                    if (parked && !closing)
                    {
                        closing = true;
                        request.Progress.Info("A blocker was found: the wave finishes what is running and closes.");
                    }
                }
            }

            // Stopped partway, not closed: the series and a person both read that as a stop, and running the wave again
            // takes up what was left (D-233).
            if (stopping is not null)
            {
                record = await Alert(record, RunEventLevel.Error, "The wave stopped partway: " + stopping + " Running it again -- or the series -- picks it up where it stopped.", request, cancellationToken).ConfigureAwait(false);
                return await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
            }

            // Paused at the run's time limit: open, not closed, everything pushed, and running it again takes up where it
            // paused (D-252).
            if (paused)
            {
                record = record with { Paused = clock.GetUtcNow() };
                record = await Alert(record, RunEventLevel.Warning, "The wave paused at its run's time limit, everything it did pushed. Running it again -- or the series -- takes it up where it paused.", request, cancellationToken).ConfigureAwait(false);
                return await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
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
            return await Pushed(record, branch, request, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Folds host trouble into the wave: a wait started, and told once, or -- when no wait mends it, or the waits have
        /// run past their bound -- the reason the wave stops partway.
        /// </summary>
        private async Task<(WaveRecord Record, string? Stop)> HostWasOut(
            WaveRecord record,
            HostPause pause,
            HostTrouble trouble,
            string key,
            Command request,
            WaveWatch watch,
            CancellationToken cancellationToken)
        {
            if (trouble.Kind == HostTroubleKind.NeedsPerson)
            {
                return (record, "Claude would not run, and no wait mends it: " + trouble.Message);
            }

            (DateTimeOffset? until, string? stop) = pause.Hit(trouble, clock.GetUtcNow());

            if (stop is not null)
            {
                return (record, stop + " The host last said: " + trouble.Message);
            }

            if (until is not { } at)
            {
                // Already waiting: this step joins the wait without telling the person twice.
                request.Progress.Info(key + " runs again when the wait is over.");
                return (record, null);
            }

            bool limit = trouble.Kind == HostTroubleKind.Limit;
            watch.Waiting(at, limit ? "Claude's usage limit to reset" : "Claude to come back");
            string message = string.Create(
                CultureInfo.InvariantCulture,
                $"{(limit ? "Claude's usage limit was reached" : "Claude failed or could not be reached")} while running {key}: {trouble.Message} Waiting until {at:yyyy-MM-dd HH:mm} UTC, then carrying on; {key} runs again and nothing it did is lost.");
            return (await Alert(record, limit ? RunEventLevel.Error : RunEventLevel.Warning, message, request, cancellationToken).ConfigureAwait(false), null);
        }

        /// <summary>
        /// Stops every step still running at the run's last margin (D-252): each build's branch is pushed as its last
        /// commit left it, and each planning step's worktree and branch are cleared, so running the wave again starts the
        /// planning afresh and takes each build up where it stopped. Only the step in hand is lost (D-233).
        /// </summary>
        private async Task StopAll(
            Dictionary<Task<Step>, string> running,
            Dictionary<string, (string Branch, string Place)> workPlaces,
            CancellationTokenSource steps,
            Command request,
            CancellationToken cancellationToken)
        {
            string root = solution.Path;
            request.Progress.Warning("The run's time limit: stopping " + string.Join(", ", running.Values.Select(key => key.StartsWith("records:", StringComparison.Ordinal) ? "planning " + key["records:".Length..] : "cycle " + key + "'s build")) + ", and pushing what each committed.");
            await steps.CancelAsync().ConfigureAwait(false);

            try
            {
                await Task.WhenAll(running.Keys).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Each step stopped as asked; what it committed is on its branch.
            }

            foreach (string key in running.Values)
            {
                if (key.StartsWith("records:", StringComparison.Ordinal))
                {
                    if (workPlaces.TryGetValue(key, out (string Branch, string Place) work))
                    {
                        await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", work.Place).ConfigureAwait(false);
                        await LongProcess.Git(root, cancellationToken, "branch", "-D", work.Branch).ConfigureAwait(false);
                    }
                }
                else if (CycleId.TryParse(key, out CycleId? id) && id.Value.BranchName(CycleBranchKind.BuildUnattended) is { } build && repository.RefExists(root, build))
                {
                    await RunGit.TryPush(root, build, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private static DateTimeOffset? Earlier(DateTimeOffset? one, DateTimeOffset? other) =>
            one is { } a && other is { } b ? (a < b ? a : b) : one ?? other;

        private static void Resume(HostPause pause, WaveWatch watch, Command request)
        {
            pause.Resumed();
            watch.Waiting(null, null);
            request.Progress.Info("The wait is over: carrying on.");
        }

        /// <summary>Records a warning or an error in the wave's record, commits it, and tells whoever is listening.</summary>
        private async Task<WaveRecord> Alert(WaveRecord record, RunEventLevel level, string message, Command request, CancellationToken cancellationToken)
        {
            request.Progress?.Report(new RunEvent(level, message));
            record = record.WithAlert(new RunAlert(clock.GetUtcNow(), level, message));
            await Save(record, level == RunEventLevel.Error ? "error" : "warning", cancellationToken).ConfigureAwait(false);
            return record;
        }

        /// <summary>Pushes the wave's branch, and records a push that failed rather than letting it pass unseen.</summary>
        private async Task<WaveRecord> Pushed(WaveRecord record, string branch, Command request, CancellationToken cancellationToken)
        {
            string? failed = await RunGit.TryPush(solution.Path, branch, cancellationToken).ConfigureAwait(false);

            if (failed is null)
            {
                return record;
            }

            record = await Alert(record, RunEventLevel.Warning, failed + " The wave's work is on this machine only until it is pushed.", request, cancellationToken).ConfigureAwait(false);
            await RunGit.TryPush(solution.Path, branch, cancellationToken).ConfigureAwait(false);
            return record;
        }

        /// <summary>
        /// Folds one finished step into the wave. True when it left a cycle parked; the host's trouble when judging what
        /// stopped a cycle could not run, so the cycle is taken up again once the host is back.
        /// </summary>
        private async Task<(WaveRecord Record, bool Parked, HostTrouble? Trouble)> Settle(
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
                    request.Progress.Info(step.Key + " waits on work not merged yet: parked.");
                    return (record, true, null);
                }

                if (state is NotStartedState or SeriesStatus.BeingPlanned || step.Failure is not null)
                {
                    string reason = Reason(step.Failure, step.Said) ?? "its planning ended without a plan.";

                    if (item?.Cycle is { } named && CycleId.TryParse(named, out CycleId? planned))
                    {
                        reason += " " + await CarryOff(planned.Value, record.Id, branch, cancellationToken).ConfigureAwait(false);
                    }

                    request.Progress.Warning(step.Key + " could not be planned and waits for a person: " + reason);
                    record = record with { Stopped = [.. record.Stopped, new Stopped(step.Key, reason)] };
                    await Save(record, "stopped " + step.Key, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    request.Progress.Info(step.Key + " planned.");
                }

                return (record, false, null);
            }

            if (step.Merged)
            {
                request.Progress.Info(step.Detail);
                return (record, false, null);
            }

            // A cycle that did not make it is judged once, where nobody approves plans: the blocker it needs is written
            // and it is parked on it, or it is taken out.
            WaveNote.Response? noted = null;

            if (approval == ApprovalRequirement.None && CycleId.TryParse(step.Key, out CycleId? stopped))
            {
                string note = Path.Combine(Path.GetTempPath(), "sdlc-note-" + Guid.NewGuid().ToString("N") + ".json");
                Step judged;

                try
                {
                    judged = await Merged(await JudgeStep(record, stopped.Value, step, request, branch, work, note, cancellationToken).ConfigureAwait(false), record.Id, cancellationToken).ConfigureAwait(false);
                    noted = await WaveNote.Read(note, stopped.Value, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    File.Delete(note);
                }

                record = await Resolved(record, cancellationToken).ConfigureAwait(false);

                // Nothing judged it: the host was out. Its build is taken up again once the host is back, never taken out
                // on a verdict nobody reached (D-239).
                if (judged.Trouble is { } trouble)
                {
                    return (record, false, trouble);
                }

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
                    request.Progress.Info(string.Create(
                        CultureInfo.InvariantCulture,
                        $"Cycle {stopped.Value} needs {(opened.Count > 0 ? string.Join(", ", opened.Select(o => "successor:" + o.Successor)) : "work not merged yet")} first: parked."));
                    return (record, true, null);
                }

                if (judged.Failure is not null)
                {
                    record = await Alert(record, RunEventLevel.Warning, "Judging what stopped cycle " + stopped.Value + " did not finish: " + judged.Failure, request, cancellationToken).ConfigureAwait(false);
                }
            }

            // How it stopped is the binary's; why, and what a person must answer, the judge's note; what the build said, kept
            // so a take-out nobody judged still says something of its own (D-249).
            TakenOut taken = new(step.Key, step.Detail, step.Branch!, step.Pushed)
            {
                Why = noted?.Why,
                Questions = noted is { Questions.Count: > 0 } ? noted.Questions : null,
                Said = Cut(step.Said),
            };

            record = record with { TakenOut = [.. record.TakenOut, taken] };
            await Save(record, "takes out " + step.Key, cancellationToken).ConfigureAwait(false);
            request.Progress.Warning(step.Detail + " Taken out.");
            return (record, false, null);
        }

        /// <summary>
        /// Moves a cycle the wave could not plan off the wave's branch, onto <c>cycle/&lt;id&gt;/plan</c> cut from the
        /// integration branch, and pushes it (D-246). The run's pull request then carries only cycles it finished, and a
        /// person picks the cycle up where its planning stopped. Said, never refused: a cycle that cannot be moved stays,
        /// and the run's pull request names it.
        /// </summary>
        private async Task<string> CarryOff(CycleId id, string wave, string branch, CancellationToken cancellationToken)
        {
            string root = solution.Path;
            Cycle cycle = new(id, root);

            if (!cycle.Exists)
            {
                return "No folder was opened for it.";
            }

            string folder = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString());
            string plan = id.BranchName(CycleBranchKind.Plan);
            string integration = await SolutionDocument.IntegrationBranchOf(root, cancellationToken).ConfigureAwait(false);
            string? from = new[] { "origin/" + integration, integration }.FirstOrDefault(name => repository.RefExists(root, name));

            // A cycle the integration branch already holds is not the run's to take away: removing it here would delete it there.
            string? stays = from is null ? string.Create(CultureInfo.InvariantCulture, $"there is no {integration} branch to cut its own branch from")
                : repository.PathExistsAt(root, from, folder + "/" + Cycle.FileNameOf(ArtifactKind.Intent)) ? string.Create(CultureInfo.InvariantCulture, $"{integration} already holds it")
                : repository.RefExists(root, plan) || repository.RefExists(root, "origin/" + plan) ? string.Create(CultureInfo.InvariantCulture, $"{plan} already exists")
                : null;

            if (stays is not null)
            {
                return string.Create(CultureInfo.InvariantCulture, $"Its documents stay on {branch}, because {stays}; the run's pull request will name it.");
            }

            string place = Path.GetFullPath(Path.Combine(root, RunBranch.WorktreePath(root, RunKind.Wave, wave) + "-" + id));
            (int opened, string said) = await LongProcess.Git(root, cancellationToken, "worktree", "add", "--no-track", "-b", plan, place, from!).ConfigureAwait(false);

            if (opened != 0)
            {
                return string.Create(CultureInfo.InvariantCulture, $"Its documents stay on {branch}, because {plan} could not be opened: {said.Trim()}");
            }

            bool carried;

            try
            {
                await LongProcess.Git(place, cancellationToken, "checkout", branch, "--", folder).ConfigureAwait(false);
                carried = await RunGit.Commit(place, string.Create(CultureInfo.InvariantCulture, $"Cycle {id}: what wave {wave} planned before it stopped"), cancellationToken, folder).ConfigureAwait(false);
            }
            finally
            {
                await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", place).ConfigureAwait(false);
            }

            if (!carried)
            {
                await LongProcess.Git(root, cancellationToken, "branch", "-D", plan).ConfigureAwait(false);
                return string.Create(CultureInfo.InvariantCulture, $"Its documents stay on {branch}, because nothing of them could be committed to {plan}.");
            }

            bool pushed = await RunGit.Push(root, plan, cancellationToken).ConfigureAwait(false);
            await LongProcess.Git(root, cancellationToken, "rm", "-r", "-q", "--", folder).ConfigureAwait(false);

            if (Directory.Exists(cycle.Directory))
            {
                Directory.Delete(cycle.Directory, recursive: true);
            }

            return string.Create(CultureInfo.InvariantCulture, $"Its documents moved to {plan}{(pushed ? ", pushed" : string.Empty)}: carry its planning on there.");
        }

        /// <summary>
        /// Why a step failed, in full: what the process's ending said and what its host handed back, which is where a
        /// usage limit or a refusal is named. Either alone lost the reason once (D-239).
        /// </summary>
        private static string? Reason(string? failure, string? said)
        {
            const int Longest = 800;
            string? handed = said?.Trim() is { Length: > 0 } text ? (text.Length > Longest ? text[..Longest] + "..." : text) : null;

            return failure is null ? handed
                : handed is null || failure.Contains(handed, StringComparison.Ordinal) ? failure
                : failure + " It said: " + handed;
        }

        /// <summary>What a build handed back, cut to what a report can carry: its last paragraphs, whole, within a bound.</summary>
        private static string? Cut(string? said)
        {
            const int Longest = 1500;

            if (said?.Trim() is not { Length: > 0 } text)
            {
                return null;
            }

            if (text.Length <= Longest)
            {
                return text;
            }

            // The end is where a build says how it ended and what it needs; keep whole paragraphs from there back.
            string[] paragraphs = text.ReplaceLineEndings("\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
            List<string> kept = [];
            int length = 0;

            for (int index = paragraphs.Length - 1; index >= 0 && length + paragraphs[index].Length <= Longest; index--)
            {
                kept.Insert(0, paragraphs[index].Trim());
                length += paragraphs[index].Length + 2;
            }

            return kept.Count > 0 ? "... " + string.Join("\n\n", kept) : "... " + text[^Longest..].TrimStart();
        }

        /// <summary>The branch a wave's step commits to, in a worktree of its own.</summary>
        private static string WorkBranch(string wave, int work) => string.Create(CultureInfo.InvariantCulture, $"wave-work/{wave}-{work}");

        /// <summary>Where a wave's step works, beside the wave's own worktree.</summary>
        private static string WorkPlace(string root, string wave, int work) =>
            Path.GetFullPath(Path.Combine(root, RunBranch.WorktreePath(root, RunKind.Wave, wave) + "-work-" + work.ToString(CultureInfo.InvariantCulture)));

        // A steered cycle is read again before it is built: its documents changed since anything checked them (D-250).
        private static bool NeedsPlanning(SeriesItem item, string state, ApprovalRequirement approval) =>
            approval == ApprovalRequirement.None
                ? state is NotStartedState or SeriesStatus.BeingPlanned
                    || (item.Kind == SeriesItemKind.Parked && state == SeriesStatus.ParkedState)
                    || (item.Kind == SeriesItemKind.Steered && state == SeriesStatus.Planned)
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
        private async Task<Step> JudgeStep(WaveRecord record, CycleId cycle, Step stopped, Command request, string branch, int work, string note, CancellationToken cancellationToken)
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

                // Where it ran, read rather than guessed, so a question about the environment names the one it was.
                text.AppendLine();
                text.Append(await host.Describe(cancellationToken).ConfigureAwait(false));

                await File.WriteAllTextAsync(file, text.ToString(), cancellationToken).ConfigureAwait(false);
                request.Progress.Info("Judging what stopped cycle " + cycle + ".");

                return await InRecordsWorktree(
                    branch,
                    record.Id,
                    work,
                    cycle.ToString(),
                    _ => WaveSteps.PromptFor(record.Id, WaveStep.Stops, cycle.ToString(), file, note),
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
            string workBranch = WorkBranch(wave, work);
            string place = WorkPlace(root, wave, work);

            (int opened, string openedSaid) = await LongProcess.Git(root, cancellationToken, "worktree", "add", "--no-track", "-b", workBranch, place, branch).ConfigureAwait(false);

            if (opened != 0)
            {
                return new Step(key, planning, false, null, label + " could not open its worktree: " + openedSaid.Trim(), null, false, openedSaid.Trim());
            }

            try
            {
                string? before = repository.CommitOf(place, "HEAD");
                Result<AgentExit> exit = await mediator
                    .Send<WaveSteps.Launch, AgentExit>(new WaveSteps.Launch(place, prompt(place), plugin), cancellationToken)
                    .ConfigureAwait(false);
                bool didNothing = string.Equals(before, repository.CommitOf(place, "HEAD"), StringComparison.Ordinal);

                await RunGit.Commit(place, "Wave " + wave + ": " + label, cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);

                // A planning process that ended at a skill's hand-back -- the intent written, no plan yet -- is started again
                // on that cycle, which to-plan takes up from where its documents stand, until a process moves nothing (D-251).
                for (string? last = before; planning && exit.IsSuccess && exit.Value.Succeeded;)
                {
                    string? now = repository.CommitOf(place, "HEAD");

                    if (string.Equals(last, now, StringComparison.Ordinal) || StillToPlan(place, key) is not { } cycle)
                    {
                        break;
                    }

                    last = now;
                    Result<AgentExit> next = await mediator
                        .Send<WaveSteps.Launch, AgentExit>(new WaveSteps.Launch(place, WaveSteps.PromptFor(wave, WaveStep.Plan, cycle.ToString()), plugin), cancellationToken)
                        .ConfigureAwait(false);

                    await RunGit.Commit(place, "Wave " + wave + ": " + label, cancellationToken, Cycle.SdlcDirectoryName).ConfigureAwait(false);

                    if (next.IsFailed)
                    {
                        break;
                    }

                    exit = next;
                }

                string? failure = exit.IsFailed ? string.Join("; ", exit.Errors.Select(error => error.Message))
                    : !exit.Value.Succeeded ? exit.Value.Problem ?? "it exited " + exit.Value.ExitCode.ToString(CultureInfo.InvariantCulture)
                    : null;
                HostTrouble? trouble = exit.IsSuccess ? HostTrouble.Of(exit.Value, didNothing, clock.GetUtcNow()) : null;

                return new Step(key, planning, false, null, label, exit.ValueOrDefault?.Said, false, failure, Records: workBranch, Trouble: trouble);
            }
            finally
            {
                await LongProcess.Git(root, cancellationToken, "worktree", "remove", "--force", place).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// The cycle a planning step left part way, in its worktree: opened, its intent written, no plan, not parked. A
        /// successor's is the newest cycle whose intent leads from it; any other item names its cycle.
        /// </summary>
        private static CycleId? StillToPlan(string place, string key)
        {
            Cycle? cycle = CycleId.TryParse(key, out CycleId? named)
                ? new Cycle(named.Value, place)
                : key.StartsWith("successor:", StringComparison.Ordinal)
                    ? CycleIndex.All(place).LastOrDefault(found => !found.IsAbandoned
                        && File.Exists(found.PathOf(ArtifactKind.Intent))
                        && string.Equals(SeriesRecord.LeadOf(File.ReadAllText(found.PathOf(ArtifactKind.Intent)), found.PathOf(ArtifactKind.Intent)), key, StringComparison.Ordinal))
                    : null;

            return cycle is { Exists: true, IsAbandoned: false }
                && File.Exists(cycle.PathOf(ArtifactKind.Intent))
                && !File.Exists(cycle.PathOf(ArtifactKind.Plan))
                && !File.Exists(Parked.PathOf(cycle))
                    ? cycle.Id
                    : null;
        }

        /// <summary>Builds one cycle on its own branch, and hands it back to be merged when it passed.</summary>
        private async Task<Step> BuildStep(CycleId id, string branch, string plugin, IProgress<RunEvent>? progress, CancellationToken cancellationToken)
        {
            await Task.Yield();

            string root = solution.Path;
            string build = id.BranchName(CycleBranchKind.BuildUnattended);
            string verify = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString(), Cycle.FileNameOf(ArtifactKind.Verify));
            string? said = null;

            // A cycle that passed on its branch before the wave stopped is merged as it stands, never built again.
            if (!(repository.RefExists(root, build) && Passed(root, build, verify)))
            {
                Result<string> place = await Open(root, branch, build, id, progress, cancellationToken).ConfigureAwait(false);

                if (place.IsFailed)
                {
                    return await Leave(id, build, string.Join("; ", place.Errors.Select(error => error.Message)), null, cancellationToken).ConfigureAwait(false);
                }

                string? before = repository.CommitOf(root, build);
                Result<AgentExit> exit = await mediator
                    .Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(id, place.Value, plugin, InRun: true), cancellationToken)
                    .ConfigureAwait(false);

                if (exit.IsFailed)
                {
                    return await Leave(id, build, string.Join("; ", exit.Errors.Select(error => error.Message)), null, cancellationToken).ConfigureAwait(false);
                }

                // The host would not build it: the build runs again once the host is back, its branch as it was left.
                if (HostTrouble.Of(exit.Value, string.Equals(before, repository.CommitOf(root, build), StringComparison.Ordinal), clock.GetUtcNow()) is { } trouble
                    && !Passed(root, build, verify))
                {
                    return new Step(id.ToString(), false, false, build, "building cycle " + id, exit.Value.Said, false, trouble.Message, Trouble: trouble);
                }

                if (exit.Value.Refused.Count > 0)
                {
                    progress.Warning("Cycle " + id + "'s build was refused " + string.Join("; ", exit.Value.Refused) + ". Name the command in solution.md's build_tools to allow it.");
                }

                // A command the build was refused is named with how to grant it, so a refusal never reads as a failing test (D-224).
                said = exit.Value.Refused.Count == 0
                    ? exit.Value.Said ?? exit.Value.Problem
                    : string.Join("\n\n", new[] { exit.Value.Said ?? exit.Value.Problem, BuildRun.RenderRefused(exit.Value.Refused) }.OfType<string>());

                // A verdict that did not pass and no verdict at all are told apart: the second never reached verification (D-249).
                if (!Passed(root, build, verify))
                {
                    return await Leave(
                        id,
                        build,
                        repository.PathExistsAt(root, build, verify)
                            ? string.Create(CultureInfo.InvariantCulture, $"Cycle {id} did not pass its verification, so it was not merged.")
                            : string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s build stopped before its verification, so it was not merged."),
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
        private async Task<Result<string>> Open(string root, string branch, string build, CycleId id, IProgress<RunEvent>? progress, CancellationToken cancellationToken)
        {
            string place = Path.GetFullPath(Path.Combine(root, BuildRun.WorktreePath(root, id)));

            if (repository.Worktrees(root).FirstOrDefault(tree => string.Equals(tree.Branch, build, StringComparison.Ordinal)) is { Path: { } found })
            {
                place = found;
            }
            else
            {
                // Pushed from another machine -- a run paused or killed there -- it is taken up where it stopped, never
                // started again from the wave's branch (D-252).
                if (!repository.RefExists(root, build) && repository.RefExists(root, "origin/" + build))
                {
                    await LongProcess.Git(root, cancellationToken, "branch", build, "origin/" + build).ConfigureAwait(false);
                }

                (int opened, string said) = repository.RefExists(root, build)
                    ? await LongProcess.Git(root, cancellationToken, "worktree", "add", place, build).ConfigureAwait(false)
                    : await LongProcess.Git(root, cancellationToken, "worktree", "add", "--no-track", "-b", build, place, branch).ConfigureAwait(false);

                if (opened != 0)
                {
                    return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s worktree could not be opened at {place}: {said.Trim()}"));
                }
            }

            // A branch built before -- a cycle parked and taken back, a build the wave stopped partway through, or one an
            // earlier run left -- takes the wave's latest first, so what it builds on includes everything merged since.
            string? before = repository.CommitOf(place, "HEAD");
            (int caught, string caughtSaid) = await LongProcess.Git(place, cancellationToken, "merge", "--no-edit", branch).ConfigureAwait(false);

            // Every build carries the coverage baseline forward, so a branch built before always overlaps the wave in it
            // (D-248); and a branch an earlier run left overlaps it in every planning record since (D-254). None of them is
            // the build's to write, so the wave's stands. The build's own records and its code are never chosen for it.
            if (caught != 0 && await RecordsOnly(place, id, cancellationToken).ConfigureAwait(false) is { Count: > 0 } records)
            {
                foreach (string record in records)
                {
                    // The wave's copy, or none where the wave removed it.
                    if ((await LongProcess.Git(place, cancellationToken, "checkout", "--theirs", "--", record).ConfigureAwait(false)).Code == 0)
                    {
                        await LongProcess.Git(place, cancellationToken, "add", "--", record).ConfigureAwait(false);
                    }
                    else
                    {
                        await LongProcess.Git(place, cancellationToken, "rm", "-q", "--", record).ConfigureAwait(false);
                    }
                }

                (caught, caughtSaid) = await LongProcess.Git(place, cancellationToken, "commit", "--no-edit").ConfigureAwait(false);

                if (caught == 0 && records.Any(record => !string.Equals(record, Cycle.SdlcDirectoryName + "/" + Coverage.BaselineFileName, StringComparison.Ordinal)))
                {
                    progress.Info(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s branch {build} took {branch}'s planning records over its own: {string.Join(", ", records)}."));
                }
            }

            if (caught != 0)
            {
                await LongProcess.Git(place, cancellationToken, "merge", "--abort").ConfigureAwait(false);
                return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s branch cannot take {branch}'s latest: {caughtSaid.Trim()}"));
            }

            await DropStaleVerdict(place, id, before, progress, cancellationToken).ConfigureAwait(false);
            return Result.Ok(place);
        }

        /// <summary>
        /// The paths a merge stopped in a worktree conflicts in, when every one is a record under <c>.sdlc/</c> that is not
        /// the cycle's build's own -- its deviations, evidence and verdict -- or none when any is code or the build's own.
        /// </summary>
        private static async Task<IReadOnlyList<string>> RecordsOnly(string place, CycleId id, CancellationToken cancellationToken)
        {
            (int listed, string said) = await LongProcess.Git(place, cancellationToken, "diff", "--name-only", "--diff-filter=U").ConfigureAwait(false);
            string[] conflicted = said.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return listed == 0 && conflicted.Length > 0 && conflicted.All(path => path.StartsWith(Cycle.SdlcDirectoryName + "/", StringComparison.Ordinal) && !BuildsOwn(id, path))
                ? conflicted
                : [];
        }

        /// <summary>Whether a path is what a cycle's build writes itself: its deviations, its evidence, its verdict and that verdict's rounds.</summary>
        private static bool BuildsOwn(CycleId id, string path)
        {
            string folder = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString()) + "/";

            return path.StartsWith(folder, StringComparison.Ordinal)
                && path[folder.Length..] is var own
                && (own == DeviationsFile.FileName || own.StartsWith("evidence/", StringComparison.Ordinal) || VerdictPaths().Contains(own));
        }

        /// <summary>The verdict and its rounds, relative to the cycle's folder.</summary>
        private static string[] VerdictPaths() =>
            [Cycle.FileNameOf(ArtifactKind.Verify), "findings/" + Path.GetFileNameWithoutExtension(Cycle.FileNameOf(ArtifactKind.Verify)) + ".json"];

        /// <summary>
        /// Removes a verdict judged against documents the wave's latest replaced (D-254): it judges a plan that is gone, and
        /// left standing it names the build's next step -- remediate a finding against the old plan, or nothing at all.
        /// </summary>
        private static async Task DropStaleVerdict(string place, CycleId id, string? before, IProgress<RunEvent>? progress, CancellationToken cancellationToken)
        {
            string folder = string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString());
            string[] verdict = [.. VerdictPaths().Select(path => folder + "/" + path).Where(path => File.Exists(Path.Combine(place, path)))];

            if (before is null || verdict.Length == 0)
            {
                return;
            }

            string[] documents = [.. new[] { ArtifactKind.Intent, ArtifactKind.Spec, ArtifactKind.Plan }.Select(kind => folder + "/" + Cycle.FileNameOf(kind))];
            (int compared, string changed) = await LongProcess.Git(place, cancellationToken, ["diff", "--name-only", before, "HEAD", "--", .. documents]).ConfigureAwait(false);

            if (compared != 0 || string.IsNullOrWhiteSpace(changed))
            {
                return;
            }

            await LongProcess.Git(place, cancellationToken, ["rm", "-q", "--", .. verdict]).ConfigureAwait(false);
            await LongProcess.Git(place, cancellationToken, "commit", "-q", "-m", id + ": drop the verdict judged against documents the wave has replaced").ConfigureAwait(false);
            progress.Info(string.Create(CultureInfo.InvariantCulture, $"Cycle {id}'s earlier verdict judged documents the wave has replaced since, so it was dropped and the build starts again from them."));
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
    private sealed record Step(string Key, bool Planning, bool Merged, string? Branch, string Detail, string? Said, bool Pushed, string? Failure, bool Passed = false, string? Records = null, HostTrouble? Trouble = null);

    /// <summary>
    /// The wave's wait on its host (D-239): when it may start steps again, and the bound past which waiting gives way to
    /// stopping partway.
    /// </summary>
    /// <remarks>
    /// <para><strong>A limit is waited out to its reset</strong>, with a margin, or half an hour when the host named none;
    /// a service that failed, five minutes more each time in a row. Every step hitting the same wait joins it; only the
    /// first tells the person.</para>
    /// <para><strong>Bounded, without a round count.</strong> Waiting that would run past twelve hours since a step last
    /// got through, or six failures of the service in a row, stops the wave partway: the host is not coming back on its
    /// own, and the person is told why. A step that gets through clears both.</para>
    /// </remarks>
    private sealed class HostPause
    {
        private const int MostFailuresInARow = 6;
        private static readonly TimeSpan _margin = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan _limitWithoutReset = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan _unavailable = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan _longestWaiting = TimeSpan.FromHours(12);

        private DateTimeOffset? _since;
        private int _failures;

        /// <summary>When steps may start again, or null when nothing holds them.</summary>
        public DateTimeOffset? Until { get; private set; }

        /// <summary>Whether starting steps waits, now.</summary>
        public bool Holds(DateTimeOffset now) => Until is { } until && until > now;

        /// <summary>A step met host trouble: the wait it starts, null when one already runs, or why the wave stops.</summary>
        public (DateTimeOffset? Until, string? Stop) Hit(HostTrouble trouble, DateTimeOffset now)
        {
            _since ??= now;
            _failures = trouble.Kind == HostTroubleKind.Unavailable ? _failures + 1 : _failures;

            if (_failures >= MostFailuresInARow)
            {
                return (null, string.Create(CultureInfo.InvariantCulture, $"Claude failed {_failures} times in a row, so the wave stopped rather than keep trying."));
            }

            DateTimeOffset until = trouble.Kind == HostTroubleKind.Limit
                ? (trouble.Resets is { } resets && resets > now ? resets + _margin : now + _limitWithoutReset)
                : now + (_unavailable * Math.Max(1, _failures));

            if (until - _since.Value > _longestWaiting)
            {
                return (null, string.Create(CultureInfo.InvariantCulture, $"The host has been out since {_since.Value:yyyy-MM-dd HH:mm} UTC, and waiting until {until:yyyy-MM-dd HH:mm} UTC would run past {_longestWaiting.TotalHours:0} hours."));
            }

            if (Holds(now))
            {
                Until = until > Until ? until : Until;
                return (null, null);
            }

            Until = until;
            return (until, null);
        }

        /// <summary>The wait ran out: steps may start again, still counting toward the bound until one gets through.</summary>
        public void Resumed() => Until = null;

        /// <summary>A step got through: the host is back.</summary>
        public void Worked()
        {
            _since = null;
            _failures = 0;
        }
    }
}
