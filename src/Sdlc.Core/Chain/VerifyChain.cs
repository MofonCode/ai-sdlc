using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Approvals;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Constraints;
using Sdlc.Core.Decisions;
using Sdlc.Core.Deviations;
using Sdlc.Core.Findings;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Chain;

/// <summary>Re-establishes a cycle's whole chain from the repository. This is the pull-request check.</summary>
public static class VerifyChain
{
    /// <summary>
    /// What this cannot establish, stated in its own output.
    /// </summary>
    /// <remarks>
    /// With a local, hand-pasted approval there is no way to prove from the repository that a second
    /// person approved: the entry names whoever typed it. A check that implied otherwise would be worse
    /// than one that admits it, because a team would stop looking for the thing it was not providing.
    /// <para>
    /// On the holder rather than inside the handler, because a renderer prints it. What the check
    /// cannot prove is part of what the operation is, not a detail of how it runs.
    /// </para>
    /// </remarks>
    public const string Caveat =
        "This proves the approval entry exists and that the three documents still hash to what it "
        + "recorded. It cannot prove a second person approved: the entry names whoever wrote it. "
        + "Code-owner review on the pull request is what provides that, and nothing here replaces it.";

    /// <summary>
    /// What the check says in place of <see cref="Caveat"/> when no person approved the plan (D-137).
    /// </summary>
    /// <remarks>
    /// Stated on a pass for the reason the caveat is: the reviewer reads the green check when deciding how
    /// much it proved, and under <c>approval: none</c> their review is the first time a person reads the plan.
    /// </remarks>
    public const string UnapprovedCaveat =
        "No person approved this plan: the solution declares 'approval: none' in solution.md. This proves "
        + "every planning document was interrogated clean and is what its latest round judged, and no more. "
        + "Code-owner review on this pull request is the first time a person reads the plan.";

    /// <summary>
    /// The check a cycle fails when a local build judged any of it, or its solution pins one (D-135). Named on the
    /// holder because <c>pr-ready</c> refuses for it by name, as a reason of its own.
    /// </summary>
    public const string PublishedCheck = "every round was written by a published release";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddVerifyChainRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Query, Response>, Handler>();
    }

    /// <summary>What one check in the chain concluded.</summary>
    /// <param name="Name">What was checked, as a short label.</param>
    /// <param name="Passed">Whether it held.</param>
    /// <param name="Detail">What held, or what did not and where.</param>
    public sealed record ChainCheck(string Name, bool Passed, string Detail);

    /// <summary>What the chain check found.</summary>
    /// <param name="Cycle">The cycle that was checked.</param>
    /// <param name="Checks">Every check, in the order they ran.</param>
    /// <param name="Admission">
    /// Whether this was the admission check: the pull request carried only this cycle's planning documents,
    /// so it was checked up to the approval and asked for no verify (D-87).
    /// </param>
    /// <param name="Unapproved">
    /// Whether the gate let the cycle through with no approval, because its solution declares none is
    /// required (D-137). The renderer states it in place of <see cref="Caveat"/>, which describes an approval.
    /// </param>
    public sealed record Response(Cycle Cycle, IReadOnlyList<ChainCheck> Checks, bool Admission = false, bool Unapproved = false)
    {
        /// <summary>Whether every check held.</summary>
        public bool Holds => Checks.All(check => check.Passed);

        /// <summary>The checks that did not hold.</summary>
        public IReadOnlyList<ChainCheck> Failures => [.. Checks.Where(check => !check.Passed)];
    }

    /// <summary>Asks whether a cycle's artifact chain is complete, approved and hash-matched.</summary>
    /// <param name="Id">The cycle to re-establish.</param>
    /// <param name="Changed">
    /// The paths the pull request changes, relative to the root, or null when nobody said. When every one
    /// of them is this cycle's planning paperwork, the admission check runs instead of the full chain.
    /// Null always means the full chain, so a pipeline that does not pass the target branch is as strict
    /// as before.
    /// </param>
    /// <param name="Divergence">
    /// The commit the pull request's branch left its target at, when <paramref name="Changed"/> was
    /// measured from one. What lets the chain say when a rule changed, not only that it did (D-111).
    /// </param>
    /// <param name="Changes">
    /// The checks each release added or tightened, or null for <see cref="CheckChanges.All"/>: what lets the chain say
    /// a check changed after the release that judged the cycle (D-237).
    /// </param>
    public sealed record Query(CycleId Id, IReadOnlyList<string>? Changed = null, string? Divergence = null, IReadOnlyList<CheckChanges.Change>? Changes = null)
        : IRequest<Response>;

    /// <summary>
    /// The record files a harvest changes, relative to the root (D-104, D-111, D-150).
    /// </summary>
    public static IReadOnlyList<string> Records { get; } =
    [
        Cycle.SdlcDirectoryName + "/" + FileConstraintDocuments.SolutionConstraintsFileName,
        Cycle.SdlcDirectoryName + "/" + DecisionParser.FileName,
        Cycle.SdlcDirectoryName + "/" + Cycle.TechStackFileName,
        Cycle.SdlcDirectoryName + "/" + Areas.AreaParser.FileName,
    ];

    /// <summary>
    /// Whether every path a pull request changes is under <c>.sdlc/</c>, which no build reads (D-193).
    /// </summary>
    /// <remarks>
    /// <strong>What a branch brought up to date takes the merge on, nothing built</strong> (D-227). A plan's paperwork,
    /// a slicing's plans, a harvest's records and a successor are each a case of it. What a pipeline skips the build
    /// and the tests on is narrower, <see cref="NothingToTest"/> (D-229): a harvest's records can be what a solution's
    /// tests read.
    /// </remarks>
    /// <param name="changed">The changed paths, relative to the root, with either separator.</param>
    /// <returns>True when there is at least one, and every one is.</returns>
    public static bool RecordsOnly(IReadOnlyList<string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);

        string sdlc = Cycle.SdlcDirectoryName + "/";

        return changed.Count > 0
            && changed.All(path => path.Replace('\\', '/').TrimStart('/').StartsWith(sdlc, StringComparison.Ordinal));
    }

    /// <summary>
    /// Whether a pull request changes only the records of work in progress, so a pipeline may skip the build and the
    /// tests on it (D-229).
    /// </summary>
    /// <remarks>
    /// <para><strong>Narrower than <see cref="RecordsOnly"/>.</strong> Every changed path is in a cycle's folder, a
    /// successor or a series' folder -- a plan, a slicing, an admission, a successor reviewed, a series' record -- and no
    /// cycle's file is deleted. A solution's tests may read what a person wrote under <c>.sdlc/</c>, its decisions, its
    /// constraints, its theme, or count on a cycle's files being there, and a harvest's close changes the one and deletes
    /// the other: such a pull request is built and tested before it merges, not named by the integration branch once
    /// it has.</para>
    /// <para>A successor's file may go: starting one removes it in the pull request that opens its cycle.</para>
    /// </remarks>
    /// <param name="changed">The changed paths, relative to the root, with either separator.</param>
    /// <param name="deleted">Which of them the pull request deletes.</param>
    /// <returns>True when there is at least one, and every one is a record of work in progress.</returns>
    public static bool NothingToTest(IReadOnlyList<string> changed, IReadOnlyCollection<string> deleted)
    {
        ArgumentNullException.ThrowIfNull(changed);
        ArgumentNullException.ThrowIfNull(deleted);

        string cycles = Cycle.SdlcDirectoryName + "/" + Cycle.CyclesDirectoryName + "/";
        string[] inProgress =
        [
            cycles,
            Cycle.SdlcDirectoryName + "/" + Successors.Successor.DirectoryName + "/",
            Cycle.SdlcDirectoryName + "/" + Series.SeriesRecord.DirectoryName + "/",
        ];

        static string Normal(string path) => path.Replace('\\', '/').TrimStart('/');

        return changed.Count > 0
            && changed.All(path => inProgress.Any(prefix => Normal(path).StartsWith(prefix, StringComparison.Ordinal)))
            && !deleted.Any(path => Normal(path).StartsWith(cycles, StringComparison.Ordinal));
    }

    /// <summary>
    /// Whether a pull request's changes are one cycle's planning paperwork and nothing else.
    /// </summary>
    /// <remarks>
    /// <strong>The diff decides, never the branch name</strong> (D-87): whoever opens the pull request picks
    /// the name. One path outside the cycle's intent, spec, plan, findings rounds, approval and its own
    /// ignore file — a source file, a verify, evidence, another cycle's anything — and the full chain runs
    /// and fails, so a plan's pull request cannot carry code past the check. An empty diff admits nothing.
    /// </remarks>
    /// <param name="id">The cycle.</param>
    /// <param name="changed">The changed paths, relative to the root, with either separator.</param>
    /// <returns>True when the admission check applies.</returns>
    public static bool AdmitsAsPlan(CycleId id, IReadOnlyList<string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);

        string prefix = string.Join(
            '/',
            Cycle.SdlcDirectoryName,
            Cycle.CyclesDirectoryName,
            id.ToString()) + "/";

        HashSet<string> paperwork = new(StringComparer.Ordinal)
        {
            Cycle.FileNameOf(ArtifactKind.Intent),
            Cycle.FileNameOf(ArtifactKind.Spec),
            Cycle.FileNameOf(ArtifactKind.Plan),
            "approval.md",
            "abandoned.md",
            Successors.Parked.FileName,
            ".gitignore",
        };

        // The successors a slicing wrote ride with its plans, and starting one deletes its file on the new
        // cycle's plan branch (D-125); either way they are planning, never code.
        return changed.Any(path => !Successors.Successor.IsSuccessorPath(path)) && changed.All(path =>
        {
            string normalised = path.Replace('\\', '/').TrimStart('/');

            if (Successors.Successor.IsSuccessorPath(normalised))
            {
                return true;
            }

            if (!normalised.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            string inside = normalised[prefix.Length..];
            return paperwork.Contains(inside)
                || (inside.StartsWith("findings/", StringComparison.Ordinal) && !inside.EndsWith('/'));
        });
    }

    /// <summary>
    /// The cycles a pull request's planning carries, when it carries nothing else (D-125).
    /// </summary>
    /// <remarks>
    /// A slicing's pull request admits several cycles at once. Each changed path must be one cycle's planning
    /// paperwork, as <see cref="AdmitsAsPlan"/> reads it, or a successor's file; a single path that is neither — a
    /// source file, a verify, evidence — and this answers null, so the full chain runs and fails.
    /// </remarks>
    /// <param name="changed">The changed paths, relative to the root, with either separator.</param>
    /// <returns>The cycles, in id order, or null when the diff carries anything else or no cycle at all.</returns>
    public static IReadOnlyList<CycleId>? PlanningCycles(IReadOnlyList<string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);

        string cycles = Cycle.SdlcDirectoryName + "/" + Cycle.CyclesDirectoryName + "/";
        SortedSet<string> ids = new(StringComparer.Ordinal);

        foreach (string path in changed)
        {
            string normalised = path.Replace('\\', '/').TrimStart('/');

            if (Successors.Successor.IsSuccessorPath(normalised))
            {
                continue;
            }

            if (!normalised.StartsWith(cycles, StringComparison.Ordinal))
            {
                return null;
            }

            string rest = normalised[cycles.Length..];
            int slash = rest.IndexOf('/', StringComparison.Ordinal);

            if (slash < 0 || !CycleId.TryParse(rest[..slash], out CycleId? id) || !AdmitsAsPlan(id.Value, [normalised]))
            {
                return null;
            }

            ids.Add(id.Value.ToString());
        }

        return ids.Count == 0
            ? null
            : [.. ids.Select(text => CycleId.TryParse(text, out CycleId? id) ? id.Value : default)];
    }

    /// <summary>
    /// Every cycle whose folder a pull request changes, whatever else it changes.
    /// </summary>
    /// <remarks>
    /// A run's pull request carries several cycles' code and paperwork together, so unlike
    /// <see cref="PlanningCycles"/> nothing it carries besides is a reason to answer none.
    /// </remarks>
    /// <param name="changed">The changed paths, relative to the root, with either separator.</param>
    /// <returns>The cycles, in id order; empty when it changes no cycle's folder.</returns>
    public static IReadOnlyList<CycleId> ChangedCycles(IReadOnlyList<string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);

        string cycles = Cycle.SdlcDirectoryName + "/" + Cycle.CyclesDirectoryName + "/";
        SortedSet<CycleId> ids = [];

        foreach (string path in changed)
        {
            string normalised = path.Replace('\\', '/').TrimStart('/');

            if (!normalised.StartsWith(cycles, StringComparison.Ordinal))
            {
                continue;
            }

            string rest = normalised[cycles.Length..];
            int slash = rest.IndexOf('/', StringComparison.Ordinal);

            if (slash > 0 && CycleId.TryParse(rest[..slash], out CycleId? id))
            {
                ids.Add(id.Value);
            }
        }

        return [.. ids];
    }

    /// <summary>
    /// The check that the successors a pull request carries are sound: readable, resolving, and loop-free (D-125).
    /// </summary>
    /// <param name="mediator">Where to ask.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The check.</returns>
    public static async Task<ChainCheck> SuccessorsSound(Mediator mediator, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mediator);

        Result<Successors.ReadSuccessors.Response> read = await mediator
            .Send<Successors.ReadSuccessors.Query, Successors.ReadSuccessors.Response>(new Successors.ReadSuccessors.Query(), cancellationToken)
            .ConfigureAwait(false);

        const string Name = "the successors it carries are sound";

        if (read.IsFailed)
        {
            return new ChainCheck(Name, false, "could not be read. " + string.Join(" ", read.Errors.Select(e => e.Message)));
        }

        return read.Value.Sound
            ? new ChainCheck(Name, true, string.Create(
                CultureInfo.InvariantCulture,
                $"{read.Value.Successors.Count} well formed, every reference resolves, and nothing loops."))
            : new ChainCheck(Name, false, Successors.SuccessorsRenderer.RenderCheck(read.Value).Trim());
    }

    /// <summary>
    /// Re-establishes a cycle's chain from the repository rather than from any agent's word.
    /// </summary>
    /// <remarks>
    /// This is the non-bypassable layer, and the only one of the three that is a guarantee. The advisory
    /// layer is bypassable by the agent constantly and the local layer by any human with a shell; this runs
    /// as a pull-request check behind branch policy, so nothing merges unless the chain is complete,
    /// approved and hash-matched.
    /// <para>
    /// Every check lives here rather than in pipeline YAML, which is what keeps each platform's pipeline
    /// about thirty lines wrapping one command. Two implementations of the guarantee would eventually
    /// disagree, and the one a person reads would not be the one that blocks the merge.
    /// </para>
    /// <para>
    /// It runs every check rather than stopping at the first failure. A pull request sent back once with
    /// three problems costs less than three round trips, and the checks are independent.
    /// </para>
    /// </remarks>
    /// <param name="solution">The root of the solution being checked.</param>
    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository)
        : IRequestHandler<Query, Response>
    {
        /// <inheritdoc />
        public async Task<Result<Response>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            Cycle cycle = new(request.Id, solution.Path);
            List<ChainCheck> checks = [];

            if (!cycle.Exists)
            {
                checks.Add(new ChainCheck(
                    "the cycle",
                    false,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"has no directory at {cycle.Directory}. There is no chain to check.")));

                return Result.Ok(new Response(cycle, checks));
            }

            await Published(cycle, checks, solution.Path, cancellationToken).ConfigureAwait(false);

            // D-146: a cycle stopped in a sandbox reaches the integration branch as the record of a choice. Its
            // documents and its abandonment are admitted as they are; nothing is ever built from it, so nothing a
            // build would need is asked of it.
            if (request.Changed is { } record && cycle.IsAbandoned && AdmitsAsPlan(request.Id, record))
            {
                checks.Add(new ChainCheck(
                    "this pull request carries an abandoned cycle's record",
                    true,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{record.Count} changed, all under the cycle's own directory, and the cycle holds a person's abandonment. It is admitted as the record of what was argued and stopped; no approval or proof is asked, because nothing is built from it.")));

                return Result.Ok(new Response(cycle, checks, Admission: true));
            }

            if (request.Changed is { } changed && AdmitsAsPlan(request.Id, changed))
            {
                // The admission check (D-87): a plan admitted to the integration branch before it is built.
                // Everything a plan can be held to — its documents, the approval and its hashes, a proof for
                // every criterion — and nothing a build produces.
                checks.Add(new ChainCheck(
                    "this pull request carries only the cycle's planning documents",
                    true,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{changed.Count} changed, all under the cycle's own directory, so it is checked for admission to the integration branch: the plan, its approval and its hashes. A verify is not asked for, because nothing has been built.")));

                await Documents(cycle, checks, request.Id, [.. Cycle.PlanningDocuments], cancellationToken)
                    .ConfigureAwait(false);
                bool unapproved = await Gate(cycle, checks, cancellationToken).ConfigureAwait(false);
                await Proof(cycle, checks, cancellationToken).ConfigureAwait(false);

                if (changed.Any(Successors.Successor.IsSuccessorPath))
                {
                    checks.Add(await SuccessorsSound(mediator, cancellationToken).ConfigureAwait(false));
                }

                await Upgraded(cycle, checks, request.Changes ?? CheckChanges.All, cancellationToken).ConfigureAwait(false);
                return Result.Ok(new Response(cycle, checks, Admission: true, Unapproved: unapproved));
            }

            await Documents(cycle, checks, request.Id, [.. Cycle.PlanningDocuments, ArtifactKind.Verify], cancellationToken)
                .ConfigureAwait(false);
            bool declared = await Gate(cycle, checks, cancellationToken).ConfigureAwait(false);
            await Proof(cycle, checks, cancellationToken).ConfigureAwait(false);
            await Proven(cycle, checks, cancellationToken).ConfigureAwait(false);
            await Adjudicated(cycle, checks, cancellationToken).ConfigureAwait(false);
            await EvidenceRead(cycle, checks, repository, solution.Path, cancellationToken).ConfigureAwait(false);
            Committed(cycle, checks, repository, solution.Path);
            await Covered(cycle, checks, cancellationToken).ConfigureAwait(false);
            await AfterReopen(cycle, checks, cancellationToken).ConfigureAwait(false);
            await Deviated(cycle, checks, cancellationToken).ConfigureAwait(false);
            await Outcome(cycle, checks, cancellationToken).ConfigureAwait(false);
            RecordsAfterVerify(cycle, request, checks);
            await Upgraded(cycle, checks, request.Changes ?? CheckChanges.All, cancellationToken).ConfigureAwait(false);

            return Result.Ok(new Response(cycle, checks, Unapproved: declared));
        }

        /// <summary>
        /// A check that refuses the cycle and changed in a release after the one that judged it: named so, with how to
        /// accept it, and passed where a person already accepted it in the approval ledger (D-237).
        /// </summary>
        private static async Task Upgraded(Cycle cycle, List<ChainCheck> checks, IReadOnlyList<CheckChanges.Change> changes, CancellationToken cancellationToken)
        {
            if (changes.Count == 0 || checks.TrueForAll(check => check.Passed))
            {
                return;
            }

            string? judged = null;

            foreach (ArtifactKind kind in Enum.GetValues<ArtifactKind>())
            {
                Result<IReadOnlyList<FindingsRound>> history = await FindingsReader.ReadHistory(cycle, kind, cancellationToken).ConfigureAwait(false);

                foreach (FindingsRound round in history.ValueOrDefault ?? [])
                {
                    judged = CheckChanges.Newer(judged, round.Release);
                }
            }

            IReadOnlySet<string> accepted = File.Exists(cycle.ApprovalPath)
                && ApprovalLedger.Read(await File.ReadAllTextAsync(cycle.ApprovalPath, cancellationToken).ConfigureAwait(false), cycle.ApprovalPath) is { IsSuccess: true } ledger
                    ? ledger.Value.AcceptedChecks
                    : new HashSet<string>(StringComparer.Ordinal);

            for (int index = 0; index < checks.Count; index++)
            {
                ChainCheck check = checks[index];

                if (check.Passed || CheckChanges.ChangedSince(check.Name, judged, changes) is not { } change)
                {
                    continue;
                }

                checks[index] = accepted.Contains(check.Name)
                    ? new ChainCheck(
                        check.Name,
                        true,
                        string.Create(CultureInfo.InvariantCulture, $"accepted by a person: this check changed in {change.Release} -- {change.What} -- after this cycle was judged under {judged}. What it found: {check.Detail}"))
                    : check with
                    {
                        Detail = string.Create(
                            CultureInfo.InvariantCulture,
                            $"{check.Detail} This check changed in {change.Release} -- {change.What} -- after this cycle was judged under {judged}, so nothing the cycle did changed. A person may accept it: 'sdlc draft approval {cycle.Id} --accept-check \"{check.Name}\"' prints the entry to place. Or remediate the cycle (D-237)."),
                    };
            }
        }

        /// <summary>
        /// When the rule files the pull request carries changed, against the commit that wrote the verify:
        /// reported, never refused (D-111, D-113).
        /// </summary>
        /// <remarks>
        /// <para><strong>Why it is said at all.</strong> A rule placed while a cycle is still being judged
        /// re-judges what was already argued -- about twenty blockers, the one time it happened (D-104).
        /// After the passing verify nothing in the cycle is judged again, so a record committed then
        /// binds only what comes next. Somebody reading the pull request should see which of the two it
        /// was.</para>
        /// <para><strong>Why it never fails the chain.</strong> All three files are a person's, and a
        /// person changes them inside a cycle for reasons of their own: the stack row the
        /// plan calls for, a decision amended mid-build, the last cycle's decisions placed before this
        /// one's first round. Git says that a file changed before the verify; it cannot say why. Refused,
        /// a real cycle -- which did exactly the first two -- would have failed a chain it
        /// rightly passed (D-113). The order stays the skills' to keep.</para>
        /// <para>Silent when the pull request changes none of the three, and when nothing said what it
        /// changes.</para>
        /// </remarks>
        private void RecordsAfterVerify(Cycle cycle, Query request, List<ChainCheck> checks)
        {
            if (request.Changed is not { } changed || request.Divergence is not { } divergence)
            {
                return;
            }

            HashSet<string> carried = [.. changed.Select(path => path.Replace('\\', '/').TrimStart('/'))];
            List<string> placed = [.. Records.Where(carried.Contains)];

            if (placed.Count == 0)
            {
                return;
            }

            const string Name = "when the records it carries were committed";
            string verify = Cycle.SdlcDirectoryName + "/" + Cycle.CyclesDirectoryName + "/" + cycle.Id + "/"
                + Cycle.FileNameOf(ArtifactKind.Verify);

            if (repository.LastCommitTouching(solution.Path, "HEAD", verify) is not { } verdict)
            {
                checks.Add(new ChainCheck(
                    Name,
                    true,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"it changes {string.Join(", ", placed)}, and no commit wrote {verify}, so the order cannot be shown. Reported, not refused (D-113).")));
                return;
            }

            if (repository.CommittedChanges(solution.Path, divergence, verdict.Commit) is not { } before)
            {
                checks.Add(new ChainCheck(
                    Name,
                    true,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"git could not say what changed between {divergence} and the verify at {verdict.Commit}, so the order cannot be shown. Reported, not refused (D-113).")));
                return;
            }

            HashSet<string> early = [.. before.Select(path => path.Replace('\\', '/'))];
            List<string> premature = [.. placed.Where(early.Contains)];
            string at = verdict.Commit[..Math.Min(8, verdict.Commit.Length)];

            checks.Add(new ChainCheck(
                Name,
                true,
                premature.Count == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{string.Join(", ", placed)} changed only after {at} wrote the verify, so it binds the next cycle and judged nothing in this one")
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"{string.Join(", ", premature)} changed before {at} wrote the verify, so rounds after that change read it. A person's change in the cycle, or a record placed early: reported, not refused, because git cannot say which (D-113).")));
        }

        /// <summary>
        /// The verify's latest round read the evidence that is recorded now (D-101).
        /// </summary>
        /// <remarks>
        /// Evidence is re-recorded after each remediation. A round judging a verify document against the
        /// run before last is a clean reading of claims about evidence that is gone, and ten verify
        /// rounds over five recordings in one cycle could only be matched up from git. A round written
        /// before rounds recorded their evidence has nothing to compare, and says so rather than failing.
        /// </remarks>
        private static async Task EvidenceRead(
            Cycle cycle,
            List<ChainCheck> checks,
            IRepository repository,
            string root,
            CancellationToken cancellationToken)
        {
            Result<IReadOnlyList<FindingsRound>> history = await FindingsReader
                .ReadHistory(cycle, ArtifactKind.Verify, cancellationToken)
                .ConfigureAwait(false);

            if (history.IsFailed || history.Value.Count == 0)
            {
                return;
            }

            FindingsRound latest = history.Value[^1];
            string? now = await RecordRound.EvidenceHash(cycle, cancellationToken, repository: repository, root: root).ConfigureAwait(false);

            // A round recorded before the build log left the hash carried it, and that cycle committed its
            // log, so its own hash is recomputable here. A round recorded before the coverage summary joined
            // it left that out (D-161). Each is accepted under its old reading rather than sent back for a
            // round that judged exactly this run.
            if (latest.EvidenceSha256 is { } recorded && !string.Equals(recorded, now, StringComparison.Ordinal))
            {
                // A round recorded before the proofs' sources joined the hash (D-168) read the same run without them.
                if (await RecordRound.EvidenceHash(cycle, cancellationToken, repository: repository, root: root, withSources: false).ConfigureAwait(false) is { } unsourced
                    && string.Equals(recorded, unsourced, StringComparison.Ordinal))
                {
                    now = unsourced;
                }

                // The build-log reading hashes the patch on disk, as it did before the patch was rebuilt (D-124).
                foreach (bool withBuildLog in new[] { false, true })
                {
                    if (await RecordRound.EvidenceHash(
                            cycle,
                            cancellationToken,
                            withBuildLog,
                            withBuildLog ? null : repository,
                            withBuildLog ? null : root,
                            withCoverage: false).ConfigureAwait(false) is { } legacy
                        && string.Equals(recorded, legacy, StringComparison.Ordinal))
                    {
                        now = legacy;
                        break;
                    }
                }

                // A round recorded before the patch carried object ids in full hashed them as its own clone shortened
                // them (D-244): nine characters on a working copy, eight on this check's clone, for the same commits.
                if (!string.Equals(recorded, now, StringComparison.Ordinal)
                    && await ShortenedReading(cycle, recorded, repository, root, cancellationToken).ConfigureAwait(false) is { } shortened)
                {
                    now = shortened;
                }
            }

            checks.Add(latest.EvidenceSha256 is not { } judged
                ? new ChainCheck(
                    "the verify was judged against this evidence",
                    true,
                    string.Create(CultureInfo.InvariantCulture, $"verify round {latest.Round} predates rounds recording their evidence, so there is nothing to compare"))
                : new ChainCheck(
                    "the verify was judged against this evidence",
                    string.Equals(judged, now, StringComparison.Ordinal),
                    string.Equals(judged, now, StringComparison.Ordinal)
                        ? string.Create(CultureInfo.InvariantCulture, $"verify round {latest.Round} read evidence {ContentHash.Abbreviate(judged)}, which is what is recorded")
                        : string.Create(CultureInfo.InvariantCulture, $"verify round {latest.Round} read evidence {ContentHash.Abbreviate(judged)}, and what is recorded now is {ContentHash.Abbreviate(now ?? "nothing")}. Interrogate the verify again against this run.")));
        }

        /// <summary>
        /// The recorded hash, when the evidence hashes to it with the patch's object ids cut to a length a clone
        /// shortened them to, with or without the proofs' sources; otherwise null (D-244).
        /// </summary>
        private static async Task<string?> ShortenedReading(
            Cycle cycle,
            string recorded,
            IRepository repository,
            string root,
            CancellationToken cancellationToken)
        {
            if (!EvidenceDiff.IsRebuilt(cycle))
            {
                return null;
            }

            foreach (bool withSources in new[] { true, false })
            {
                foreach (int length in EvidenceDiff.ShortenedLengths)
                {
                    if (await RecordRound.EvidenceHash(
                            cycle,
                            cancellationToken,
                            repository: repository,
                            root: root,
                            withSources: withSources,
                            shortenedTo: length).ConfigureAwait(false) is { } hash
                        && string.Equals(recorded, hash, StringComparison.Ordinal))
                    {
                        return hash;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The changed lines are covered, and the whole codebase holds its coverage (D-103, D-157).
        /// </summary>
        /// <remarks>
        /// <para>Two checks, because each catches what the other cannot. The changed-line floor is what a cycle
        /// answers for, and it lets an adopted solution that starts at a low rate merge cycles and climb. The
        /// whole-codebase check catches what changed lines cannot see, a deleted or weakened test uncovering
        /// code the cycle never touched, but only under the solution's floor: above it, holding the codebase
        /// to the highest rate it ever reached refused cycles that did nothing wrong.</para>
        /// <para>The rates are read from the evidence, which the binary computed, so a number here cannot be
        /// overclaimed. The floor is read from <c>solution.md</c> as it stands, because only a person writes
        /// it, and lowering it is how a person answers a fall without the evidence being recorded again.</para>
        /// </remarks>
        private static void Committed(Cycle cycle, List<ChainCheck> checks, IRepository repository, string root)
        {
            // D-161. A pattern in the solution's own ignore file left coverage.json out of every commit: the
            // local check read it from the working tree and passed, and the pipeline's checkout had none.
            string evidence = Path.GetRelativePath(root, cycle.EvidenceDirectory).Replace('\\', '/');
            IReadOnlyList<string> ignored = repository.Ignored(
                root,
                [
                    $"{evidence}/{RecordEvidence.SummaryFileName}",
                    $"{evidence}/{Coverage.SummaryFileName}",
                    $"{evidence}/{RecordEvidence.BaseFileName}",
                    $"{evidence}/{RecordEvidence.HeadFileName}",
                    $"{evidence}/{RecordEvidence.MergedFileName}",
                    $"{Cycle.SdlcDirectoryName}/{Coverage.SummaryFileName}",
                ]);

            checks.Add(new ChainCheck(
                "git commits the evidence",
                ignored.Count == 0,
                ignored.Count == 0
                    ? "no ignore pattern leaves an evidence file out of a commit"
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"git ignores {string.Join(", ", ignored)}, so a commit leaves {(ignored.Count == 1 ? "it" : "them")} out and the pipeline's checkout has none. 'git check-ignore -v <path>' names the pattern; add '!<path>' after it, or 'git add -f' the file once.")));
        }

        private static async Task Covered(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            string path = Path.Combine(cycle.EvidenceDirectory, Coverage.SummaryFileName);

            if (!File.Exists(path))
            {
                checks.Add(new ChainCheck(
                    "the changed lines are covered",
                    false,
                    "no coverage was recorded. Run the tests with '--coverage --coverage-output-format cobertura' and record it: sdlc evidence <id> --tests <dir> --coverage <dir>."));
                return;
            }

            CoverageSummary? summary = Coverage.ReadSummary(
                await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));

            if (summary is null)
            {
                checks.Add(new ChainCheck("the changed lines are covered", false, string.Create(CultureInfo.InvariantCulture, $"{path} cannot be read. Record the evidence again.")));
                return;
            }

            checks.Add(new ChainCheck(
                "the changed lines are covered",
                summary.ChangedMeetsFloor,
                summary.ChangedRate is not { } changed
                    ? "the change added no coverable line"
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"{changed:P1} of the changed lines ran under a test ({summary.ChangedCovered} of {summary.ChangedCoverable}), against a floor of {CoverageSummary.ChangedFloor:P0}{(summary.ChangedMeetsFloor ? string.Empty : ". Add the tests that run them, or, for code no test should run, exclude it in the solution's coverage settings and say why in the plan")}")));

            summary = summary with
            {
                Floor = await SolutionDocument.CoverageFloorOf(cycle.SolutionRoot, cancellationToken).ConfigureAwait(false),
            };

            checks.Add(new ChainCheck(
                "the codebase holds its coverage",
                summary.HoldsItsCoverage,
                Codebase(summary)));
        }

        /// <summary>What the whole-codebase check says, worded so a fall reads as a fall and never as a target.</summary>
        /// <param name="summary">The coverage, with the floor in force.</param>
        /// <returns>The check's detail.</returns>
        private static string Codebase(CoverageSummary summary)
        {
            ArgumentNullException.ThrowIfNull(summary);

            string floor = summary.Floor is { } declared ? SolutionDocument.FloorName(declared) : "none declared";

            return summary switch
            {
                { Baseline: null } => string.Create(CultureInfo.InvariantCulture, $"{summary.Rate:P1}, the first measurement, which sets the baseline"),
                { HeldTheBaseline: true } => string.Create(CultureInfo.InvariantCulture, $"{summary.Rate:P1}, no lower than the last recorded {summary.Baseline:P1}"),
                { AtTheFloor: true } => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{summary.Rate:P1}, under the last recorded {summary.Baseline:P1} but at or above the solution's floor of {floor}, so it holds. The new rate becomes the baseline"),
                _ => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{summary.Rate:P1}, under the last recorded {summary.Baseline:P1} and under the solution's floor ({floor}). The baseline is the last rate a merged cycle recorded, not a target. First find what fell: a test deleted or weakened, code moved out of a test's reach, or a change in how coverage is measured, which moves every figure at once. Then add the tests that run it, or a person lowers coverage_floor in solution.md ('sdlc draft solution')"),
            };
        }


        /// <summary>
        /// After a reopen, the verification was judged after the approval that now stands.
        /// </summary>
        /// <remarks>
        /// A reopen leaves the build's evidence and its verdict in place, and the documents can change
        /// before they are approved again -- a criterion added, a proof rewritten. A verdict judged before
        /// that approval adjudicated documents nobody approves any more, and every other check could still
        /// hold: the plan's named tests may be the same ones, and the outcome says <c>pass</c>. Checked only
        /// where a reopen happened, because without one the approval always precedes the build.
        /// </remarks>
        private static async Task AfterReopen(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            if (!File.Exists(cycle.ApprovalPath))
            {
                return;
            }

            Result<ApprovalLedger> ledger = ApprovalLedger.Read(
                await File.ReadAllTextAsync(cycle.ApprovalPath, cancellationToken).ConfigureAwait(false),
                cycle.ApprovalPath);

            if (ledger.IsFailed
                || ledger.Value.Decisions.Count == 0
                || !ledger.Value.IsApproved
                || !ledger.Value.Decisions.Any(entry => entry.Decision == GateDecision.Reopened))
            {
                return;
            }

            Result<IReadOnlyList<FindingsRound>> history = await FindingsReader
                .ReadHistory(cycle, ArtifactKind.Verify, cancellationToken)
                .ConfigureAwait(false);

            if (history.IsFailed || history.Value.Count == 0)
            {
                return;
            }

            DateTimeOffset approved = ledger.Value.Current!.At;
            FindingsRound latest = history.Value[^1];
            bool after = latest.InterrogatedAt is { } at && at > approved;

            checks.Add(new ChainCheck(
                "the verdict follows the approval that stands",
                after,
                after
                    ? string.Create(CultureInfo.InvariantCulture, $"verify round {latest.Round} ran after the approval of {approved:yyyy-MM-dd HH:mm}")
                    : string.Create(CultureInfo.InvariantCulture, $"the cycle was reopened and approved again at {approved:yyyy-MM-dd HH:mm}, and the latest verify round predates it. Delete {Cycle.FileNameOf(ArtifactKind.Verify)}, build, record the evidence again, and verify the documents approved now.")));
        }

        /// <summary>
        /// Where the build bent the approved documents, or made a choice they left open, every entry is sound.
        /// </summary>
        /// <remarks>
        /// <para><strong>Only where the cycle recorded any.</strong> A cycle that followed its plan has no
        /// <c>deviations.md</c>, and nothing here is asked of it.</para>
        /// <para><strong>Sound, not answered.</strong> The pull request leads with every deviation and choice, and
        /// merging it is how a person accepts them (D-181), so nothing here waits for an answer. A change the person
        /// asks for is code the build redoes, and <c>the verify was judged against this evidence</c> already refuses
        /// a verdict older than the code it would vouch for.</para>
        /// </remarks>
        private static async Task Deviated(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            DeviationsState deviations = await CycleDeviations.Read(cycle, cancellationToken).ConfigureAwait(false);

            if (!deviations.Recorded)
            {
                return;
            }

            checks.Add(new ChainCheck(
                "the deviations are sound",
                deviations.Problems.Count == 0,
                deviations.Problems.Count == 0
                    ? string.Create(CultureInfo.InvariantCulture, $"{deviations.InForce.Count} in force, each quoting the approved text it departs from, and {deviations.Choices.Count} choice{(deviations.Choices.Count == 1 ? string.Empty : "s")} the approved text left open")
                    : string.Join(" ", deviations.Problems)));
        }

        /// <summary>
        /// No round was written by a local build, and the solution pins a published release (D-135).
        /// </summary>
        /// <remarks>
        /// <para><strong>A local build proves a change to the framework; it never ships one.</strong> Nobody
        /// can restore it, so a judgement it made cannot be reproduced by the reviewer, the pipeline or the factory,
        /// and a cycle judged by one is a test run. The work is done again on a preview or a release.</para>
        /// <para><strong>Any round, not only the one that let the cycle advance.</strong> Every round shaped what
        /// came after it, so a cycle one local round touched is a test run all the way down. The rounds record
        /// their release (D-131), so this reads them rather than asking anybody.</para>
        /// <para>Silent when it holds, like the harvest report: it is a line about a test run, and a
        /// chain that never saw one has nothing to say about it.</para>
        /// </remarks>
        private static async Task Published(
            Cycle cycle,
            List<ChainCheck> checks,
            string solutionRoot,
            CancellationToken cancellationToken)
        {
            List<string> local = [];

            foreach (ArtifactKind kind in Enum.GetValues<ArtifactKind>())
            {
                Result<IReadOnlyList<FindingsRound>> history = await FindingsReader
                    .ReadHistory(cycle, kind, cancellationToken)
                    .ConfigureAwait(false);

                // An unreadable ledger is the documents check's to report, with the file named.
                if (history.IsFailed)
                {
                    continue;
                }

                local.AddRange(history.Value
                    .Where(round => round.Release is { } release && PinnedRelease.IsLocal(release))
                    .Select(round => string.Create(
                        CultureInfo.InvariantCulture,
                        $"{Cycle.NameOf(kind)} round {round.Round} was written by {round.Release}")));
            }

            string? pinned = PinnedRelease.Find(solutionRoot);

            if (pinned is not null && PinnedRelease.IsLocal(pinned))
            {
                local.Add($"{PinnedRelease.ManifestPath} pins {pinned}");
            }

            if (local.Count == 0)
            {
                return;
            }

            checks.Add(new ChainCheck(
                PublishedCheck,
                false,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{string.Join("; ", local)}. A local build proves a change to the framework and never ships one: nobody else can restore it, so nothing it judged can be checked again. Publish the change as a preview, pin the integration branch to it, and run the cycle again on it.")));
        }

        /// <summary>Every artifact in the chain exists, and every one has a sound shape.</summary>
        private static async Task Documents(
            Cycle cycle,
            List<ChainCheck> checks,
            CycleId id,
            List<ArtifactKind> required,
            CancellationToken cancellationToken)
        {
            List<string> missing = [];
            List<string> misshapen = [];
            bool fence = await NewerRules.Hold(cycle, cancellationToken).ConfigureAwait(false);
            bool areas = await NewerRules.Since(cycle, NewerRules.Areas, cancellationToken).ConfigureAwait(false);
            IReadOnlyList<Decisions.Decision> recorded = await Decisions.Departures.Recorded(cycle.SolutionRoot, cancellationToken).ConfigureAwait(false);

            // A series asked nobody, so its intents keep their (inferred) marks for the report.
            bool unasked = cycle.InSeries;

            foreach (ArtifactKind kind in required)
            {
                string path = cycle.PathOf(kind);

                if (!File.Exists(path))
                {
                    missing.Add(Cycle.FileNameOf(kind));
                    continue;
                }

                string text = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
                ArtifactValidation shape = await Citations.Checked(
                    cycle,
                    Decisions.Departures.Checked(ArtifactSchema.Validate(kind, text, id, fence, areas, unasked), text, recorded),
                    text,
                    cancellationToken).ConfigureAwait(false);

                misshapen.AddRange(shape.Violations.Select(violation => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{Cycle.FileNameOf(kind)}: {violation.Where} {violation.Problem}")));
            }

            checks.Add(new ChainCheck(
                "the chain is complete",
                missing.Count == 0,
                missing.Count == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"all {required.Count} artifacts exist")
                    : "missing " + string.Join(", ", missing)));

            // Skipped when there is nothing to check. "No shape problems" on four missing documents reads
            // as a pass, and a reader scanning for green ticks would take it as one.
            if (missing.Count < required.Count)
            {
                checks.Add(new ChainCheck(
                    "every artifact's shape is sound",
                    misshapen.Count == 0,
                    misshapen.Count == 0 ? "no shape problems" : string.Join(Environment.NewLine, misshapen)));
            }
        }

        /// <summary>
        /// The approval stands, the hashes match, and no round judged a document that has moved.
        /// </summary>
        /// <remarks>
        /// Delegated to the gate rather than reimplemented. The local gate and the pull-request check have
        /// to agree about what "approved" means, and the only way two implementations stay in agreement is
        /// by there being one.
        /// </remarks>
        /// <returns>Whether the gate held with no approval, because the solution declares none (D-137).</returns>
        private async Task<bool> Gate(Cycle cycle, List<ChainCheck> checks, CancellationToken cancellationToken)
        {
            Result<ApprovalGate.Response> read = await mediator
                .Send<ApprovalGate.Query, ApprovalGate.Response>(
                    new ApprovalGate.Query(cycle.Id),
                    cancellationToken)
                .ConfigureAwait(false);

            if (read.IsFailed)
            {
                checks.Add(new ChainCheck(
                    "the approval",
                    false,
                    "could not be read. " + string.Join("; ", read.Errors.Select(e => e.Message))));
                return false;
            }

            ApprovalGate.Response gate = read.Value;

            checks.Add(new ChainCheck(
                "the gate is satisfied",
                gate.MayBuild,
                gate.MayBuild
                    ? gate.Explanation
                    : string.Create(CultureInfo.InvariantCulture, $"{gate.Refusal}.")
                        + Environment.NewLine
                        + gate.Explanation));

            return gate.MayBuildUnapproved;
        }

        /// <summary>
        /// Every spec criterion has a proof entry that cites it.
        /// </summary>
        /// <remarks>
        /// Matched by number rather than by prose, because the number is the one part of a criterion that
        /// can be compared without reading comprehension. Whether the proof is <em>adequate</em> to the
        /// criterion is `CON_29`, and that is judgement rather than a check -- which is exactly the split:
        /// this catches a criterion with no proof at all, and no schema could catch a proof that never
        /// reaches its criterion.
        /// </remarks>
        private static async Task Proof(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            string specPath = cycle.PathOf(ArtifactKind.Spec);
            string planPath = cycle.PathOf(ArtifactKind.Plan);

            if (!File.Exists(specPath) || !File.Exists(planPath))
            {
                // Already reported as a missing document. Saying it twice would read as two problems.
                return;
            }

            IReadOnlyDictionary<int, string> criteria = ArtifactSections.NumberedItems(
                await File.ReadAllTextAsync(specPath, cancellationToken).ConfigureAwait(false),
                "Acceptance criteria");

            IReadOnlyDictionary<int, string> proofs = ArtifactSections.NumberedItems(
                await File.ReadAllTextAsync(planPath, cancellationToken).ConfigureAwait(false),
                "Proof");

            if (criteria.Count == 0)
            {
                checks.Add(new ChainCheck(
                    "every criterion has a proof",
                    false,
                    "the spec has no numbered acceptance criteria. A spec that asserts nothing cannot be met."));
                return;
            }

            List<int> unproven = [.. criteria.Keys.Where(number => !proofs.ContainsKey(number)).Order()];
            List<int> orphaned = [.. proofs.Keys.Where(number => !criteria.ContainsKey(number)).Order()];

            List<string> problems = [];

            if (unproven.Count > 0)
            {
                problems.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"criteria with no proof: {string.Join(", ", unproven)}"));
            }

            // A proof citing a criterion that does not exist means one was deleted or renumbered after the
            // plan was written, so the proof that looks complete is proving something else.
            if (orphaned.Count > 0)
            {
                problems.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"proofs citing a criterion the spec does not have: {string.Join(", ", orphaned)}"));
            }

            checks.Add(new ChainCheck(
                "every criterion has a proof",
                problems.Count == 0,
                problems.Count == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{criteria.Count} criteria, each with a proof entry")
                    : string.Join(Environment.NewLine, problems)));
        }

        /// <summary>
        /// Every criterion the spec states is adjudicated in the verify document's own section.
        /// </summary>
        /// <remarks>
        /// <para><strong>The open region is the compliant exit, which makes it the exploitable one.</strong>
        /// D-03 says so and names <c>CON_14</c> as the only control — and <c>CON_14</c> applies to an
        /// intent, a spec and a plan, not to a verify. So the one artifact whose open entries §4.3 singles
        /// out by name, limits of the proof, is the one artifact no constraint reads.
        /// </para>
        /// <para>
        /// Without this a criterion whose proof did not reach could be recorded under <c>## Open</c> as a
        /// limit rather than adjudicated as unmet, and every other check here would still pass: the plan
        /// has its proof entry, the hashes match, the rounds are current, and the outcome says
        /// <c>pass</c>. <c>CON_22</c> does not catch it either, because it governs claims that are
        /// <em>in</em> the criteria section rather than absences recorded elsewhere. And unlike the plan
        /// stage there is nothing downstream: D-27 permits that exit on the grounds that verify still
        /// blocks, and here verify is the last judgement before the pull request.
        /// </para>
        /// <para>
        /// <strong>A check rather than a constraint, and that is the library's own rule rather than a
        /// preference.</strong> §7.2's second admission test refuses a constraint that a schema or a hook
        /// could decide, and whether every criterion is adjudicated is <em>presence</em> — which D-05
        /// already established a parser decides. It lives here rather than in the body schema because a
        /// schema validates one document's shape and has no access to the spec; correlating two documents
        /// is what this layer already does, one method above.
        /// </para>
        /// <para>
        /// It reports rather than inspecting nothing when either document is missing or the spec has no
        /// numbered criteria: both are already reported by the checks above, and saying it twice would
        /// read as two problems.
        /// </para>
        /// </remarks>
        private static async Task Adjudicated(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            string specPath = cycle.PathOf(ArtifactKind.Spec);
            string verifyPath = cycle.PathOf(ArtifactKind.Verify);

            if (!File.Exists(specPath) || !File.Exists(verifyPath))
            {
                return;
            }

            IReadOnlyDictionary<int, string> criteria = ArtifactSections.NumberedItems(
                await File.ReadAllTextAsync(specPath, cancellationToken).ConfigureAwait(false),
                "Acceptance criteria");

            if (criteria.Count == 0)
            {
                return;
            }

            IReadOnlyDictionary<int, string> adjudicated = ArtifactSections.NumberedItems(
                await File.ReadAllTextAsync(verifyPath, cancellationToken).ConfigureAwait(false),
                "Criteria");

            List<int> unjudged = [.. criteria.Keys.Where(number => !adjudicated.ContainsKey(number)).Order()];

            checks.Add(new ChainCheck(
                "every criterion is adjudicated",
                unjudged.Count == 0,
                unjudged.Count == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{criteria.Count} criteria, each adjudicated")
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"criteria the verify does not adjudicate: {string.Join(", ", unjudged)}. A criterion whose proof did not reach is adjudicated as unmet, not moved to '## Open' as a limit of the proof -- that exit is for what an artifact cannot settle, and whether a criterion was met is the one thing a verify is for.")));
        }

        /// <summary>
        /// Every test a proof entry commits to actually ran and passed.
        /// </summary>
        /// <remarks>
        /// This is the check that blocks. A proof entry existing is bookkeeping; the criterion is met when the
        /// test it names passed, and that is read from the normalised summary rather than from anything the
        /// verify document claims. <c>D-15</c> moved the file comparison out of this layer precisely so that
        /// what blocks here is outcome-based.
        /// <para>
        /// A proof entry that names no test is reported rather than skipped. An entry saying "covered by the
        /// integration suite" commits to nothing a reader can check, which is the shape an inadequate proof
        /// takes when it is written in good faith.
        /// </para>
        /// </remarks>
        private static async Task Proven(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            string planPath = cycle.PathOf(ArtifactKind.Plan);

            if (!File.Exists(planPath))
            {
                return;
            }

            IReadOnlyDictionary<int, string> proofs = ArtifactSections.NumberedItems(
                await File.ReadAllTextAsync(planPath, cancellationToken).ConfigureAwait(false),
                "Proof");

            if (proofs.Count == 0)
            {
                return;
            }

            string summaryPath = Path.Combine(cycle.EvidenceDirectory, RecordEvidence.SummaryFileName);

            if (!File.Exists(summaryPath))
            {
                checks.Add(new ChainCheck(
                    "every named test passed",
                    false,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"there is no {RecordEvidence.SummaryFileName} in the evidence. A proof nothing ran is not a proof, and a chain that passed without one would mean 'approved' rather than 'met'.")));

                return;
            }

            Result<TestSummary> read = TestSummaryReader.Read(
                await File.ReadAllTextAsync(summaryPath, cancellationToken).ConfigureAwait(false),
                summaryPath);

            if (read.IsFailed)
            {
                checks.Add(new ChainCheck(
                    "every named test passed",
                    false,
                    string.Join("; ", read.Errors.Select(error => error.Message))));

                return;
            }

            TestSummary summary = read.Value;
            List<string> problems = [];

            foreach ((int number, string entry) in proofs.OrderBy(proof => proof.Key))
            {
                IReadOnlyList<string> named = DeclaredFiles.TestsIn(entry);

                if (named.Count == 0)
                {
                    problems.Add(string.Create(
                        CultureInfo.InvariantCulture,
                        $"proof {number} names no test. Open the entry with the test's name in backticks, so there is something to check."));

                    continue;
                }

                List<string> absent = [.. named.Where(name => !summary.DidPass(name))];

                if (absent.Count > 0)
                {
                    problems.Add(string.Create(
                        CultureInfo.InvariantCulture,
                        $"proof {number}: {string.Join(", ", absent)} did not run and pass."));
                }
            }

            checks.Add(new ChainCheck(
                "every named test passed",
                problems.Count == 0,
                problems.Count == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{proofs.Count} proofs, every named test passing out of {summary.Passed} that did")
                    : string.Join(Environment.NewLine, problems)));
        }

        /// <summary>The verify document's outcome is a pass.</summary>
        private static async Task Outcome(
            Cycle cycle,
            List<ChainCheck> checks,
            CancellationToken cancellationToken)
        {
            string path = cycle.PathOf(ArtifactKind.Verify);

            if (!File.Exists(path))
            {
                return;
            }

            Result<FrontmatterDocument> split = await Frontmatter
                .ReadFile(path, cancellationToken)
                .ConfigureAwait(false);

            if (split.IsFailed)
            {
                // Already reported as a shape problem.
                return;
            }

            // Through the parser, like the schema. A line scan read `outcome: "pass"` -- valid YAML
            // the schema accepts -- as the four characters plus its quotes, so a legitimately passing
            // cycle could not merge and `pr-ready` agreed with the wrong answer. F-06.
            string? outcome = Frontmatter.Key(split.Value.Yaml, "outcome");

            // Compared against the schema's own allowed set rather than the literal "pass", so what
            // merges and what validates cannot drift apart.
            bool passed = outcome is not null
                && string.Equals(
                    outcome,
                    ArtifactSchema.Outcomes[0],
                    StringComparison.OrdinalIgnoreCase);

            checks.Add(new ChainCheck(
                "the change was verified",
                passed,
                passed
                    ? "verify records a pass"
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"verify records '{outcome ?? "nothing"}'. Only a pass merges; blocked goes back to remediate, and escalated means the cycle could not be made to pass.")));
        }
    }
}
