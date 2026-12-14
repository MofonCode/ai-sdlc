using System.Globalization;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Git;
using Sdlc.Core.Runs;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Series;

/// <summary>
/// The cycles runs left out -- planned and never built, taken out, or stopped in planning -- and whether each is ready to
/// be taken again (D-250). A series takes from these as it takes successors and parked cycles, so the life cycle goes
/// series, steer or remediate, series, with nobody building by hand.
/// </summary>
/// <remarks>
/// <para><strong>Where they are.</strong> A cycle planned on the branch -- its plan written, no verdict, not parked, not
/// abandoned -- or being planned there; and a cycle on no branch but its own plan branch, which a run carried off when it
/// could not plan it (D-246), when a wave's record says a run left it out. A plan branch a person cut for their own
/// planning is theirs, and never taken.</para>
/// <para><strong>Ready again once something changed.</strong> One a run left out with questions for a person -- a take-out
/// the judge noted questions for, or a stop in planning -- waits until a commit lands, after the wave that left it out
/// closed, on its plan branch (a steer) or its build branch (a remediation). One left out with nothing to ask -- a
/// conflict, a host that would not run it -- is ready, and gets a try. One no run took out was left planned, and is
/// ready.</para>
/// </remarks>
public static class LeftOut
{
    /// <summary>One cycle a run left out, and where it stands.</summary>
    /// <param name="Cycle">The cycle.</param>
    /// <param name="Ready">Whether a series may take it now.</param>
    /// <param name="Steered">Whether its documents changed on its plan branch since: the wave takes them from there and reads them again before it builds.</param>
    /// <param name="Why">Why it waits, for one that is not ready; how it was left, for one that is.</param>
    public sealed record Standing(CycleId Cycle, bool Ready, bool Steered, string Why);

    /// <summary>Every cycle runs left out, in id order, with whether each is ready again.</summary>
    /// <param name="root">The working copy, on the branch a series takes from.</param>
    /// <param name="repository">Its repository.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>Each such cycle.</returns>
    public static async Task<IReadOnlyList<Standing>> Find(string root, IRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);

        IReadOnlyList<WaveRecord> waves = await WaveRecord.All(root, cancellationToken).ConfigureAwait(false);
        List<Standing> found = [];

        foreach (CycleId id in Here(root))
        {
            Cycle cycle = new(id, root);
            found.Add(Judge(root, repository, waves, id, LeadOf(cycle), onBranch: true));
        }

        foreach ((CycleId id, string? lead) in OnPlanBranchesOnly(root, repository))
        {
            Standing standing = Judge(root, repository, waves, id, lead, onBranch: false);

            // A plan branch nothing left out is a person's own planning.
            if (standing.Why != NoRunLeftIt)
            {
                found.Add(standing);
            }
        }

        return [.. found.OrderBy(standing => standing.Cycle)];
    }

    private const string NoRunLeftIt = "planned, and no run took it out";

    /// <summary>The cycles on this branch that are planned, or being planned, and not built, parked or abandoned.</summary>
    private static IEnumerable<CycleId> Here(string root)
    {
        string folder = Path.Combine(root, Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName);

        if (!Directory.Exists(folder))
        {
            yield break;
        }

        foreach (string directory in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
        {
            if (CycleId.TryParse(Path.GetFileName(directory), out CycleId? id)
                && SeriesStatus.StateOf(new Cycle(id.Value, root)) is SeriesStatus.Planned or SeriesStatus.BeingPlanned
                && File.Exists(new Cycle(id.Value, root).PathOf(ArtifactKind.Intent)))
            {
                yield return id.Value;
            }
        }
    }

    /// <summary>The cycles on no branch but their own plan branch, with the lead each intent names.</summary>
    private static IEnumerable<(CycleId Cycle, string? Lead)> OnPlanBranchesOnly(string root, IRepository repository)
    {
        HashSet<CycleId> seen = [];

        foreach (string name in repository.Branches(root, CycleId.BranchPrefix))
        {
            string local = name.StartsWith(Origin, StringComparison.Ordinal) ? name[Origin.Length..] : name;

            if (!CycleBranch.TryParse(local, out CycleBranch? branch) || branch.Kind != CycleBranchKind.Plan
                || new Cycle(branch.Id, root).Exists || !seen.Add(branch.Id))
            {
                continue;
            }

            string folder = Folder(branch.Id);

            if (repository.ReadAt(root, name, folder + "/" + Cycle.FileNameOf(ArtifactKind.Intent)) is not { } intent
                || repository.PathExistsAt(root, name, folder + "/abandoned.md"))
            {
                continue;
            }

            yield return (branch.Id, LeadIn(intent));
        }
    }

    private const string Origin = "origin/";

    /// <summary>Where a cycle stands: what the last run that left it out said, and whether anything changed since.</summary>
    private static Standing Judge(string root, IRepository repository, IReadOnlyList<WaveRecord> waves, CycleId id, string? lead, bool onBranch)
    {
        string key = id.ToString();

        // The last wave that left it out, by when it closed: a wave still open or stopped partway has said nothing yet.
        (WaveRecord Wave, TakenOut? Taken, Stopped? Stop)? last = waves
            .Where(wave => wave.Closed is not null)
            .Select(wave => (Wave: wave, Taken: wave.TakenOutOf(key), Stop: wave.Stopped.LastOrDefault(stop => stop.Item == key || (lead is not null && stop.Item == lead))))
            .Where(entry => entry.Taken is not null || entry.Stop is not null)
            .OrderBy(entry => entry.Wave.Closed)
            .Select(entry => ((WaveRecord, TakenOut?, Stopped?)?)entry)
            .LastOrDefault();

        string plan = id.BranchName(CycleBranchKind.Plan);
        string build = id.BranchName(CycleBranchKind.BuildUnattended);

        if (last is not { } left)
        {
            return new Standing(id, onBranch, false, NoRunLeftIt);
        }

        DateTimeOffset closed = left.Wave.Closed!.Value;
        bool steered = ChangedSince(root, repository, plan, Folder(id), closed);
        bool remediated = ChangedSince(root, repository, build, ".", closed);
        bool asks = left.Stop is not null || left.Taken?.Questions is { Count: > 0 };
        string how = left.Stop is not null
            ? string.Create(CultureInfo.InvariantCulture, $"stopped in planning in wave {left.Wave.Id}")
            : string.Create(CultureInfo.InvariantCulture, $"taken out in wave {left.Wave.Id}");

        if (steered || remediated)
        {
            return new Standing(id, true, steered, how + (steered ? ", and steered since" : ", and remediated since"));
        }

        // Nothing changed: one left out with questions waits for its answers; one left out with nothing to ask gets a try.
        // A cycle carried off to its plan branch is taken only from there, so one nobody steered stays where it is.
        return asks || !onBranch
            ? new Standing(id, false, false, how + string.Create(CultureInfo.InvariantCulture, $"; it waits for a person: steer it on {plan}, or remediate it on {build}"))
            : new Standing(id, true, false, how + ", with nothing to ask");
    }

    /// <summary>Whether a branch, here or on origin, has a commit touching a path after a moment.</summary>
    private static bool ChangedSince(string root, IRepository repository, string branch, string path, DateTimeOffset moment) =>
        new[] { Origin + branch, branch }
            .Where(name => repository.RefExists(root, name))
            .Select(name => repository.LastCommitTouching(root, name, path))
            .Any(touched => touched is { } commit && commit.When > moment);

    private static string Folder(CycleId id) => string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, id.ToString());

    private static string? LeadOf(Cycle cycle)
    {
        string intent = cycle.PathOf(ArtifactKind.Intent);
        return File.Exists(intent) ? LeadIn(File.ReadAllText(intent)) : null;
    }

    /// <summary>The <c>successor:&lt;slug&gt;</c> an intent names as its lead, the key a stop in planning records it under.</summary>
    private static string? LeadIn(string intent) =>
        Frontmatter.Read(intent, "intent.md") is { IsSuccess: true } split
        && Frontmatter.Key(split.Value.Yaml, "lead") is { } lead
        && lead.StartsWith(SuccessorReference.Prefix, StringComparison.Ordinal)
            ? lead.Trim()
            : null;
}
