using FluentResults;
using Sdlc.Core.Git;

namespace Sdlc.Tests;

/// <summary>
/// A git that answers from what a test handed it.
/// </summary>
/// <remarks>
/// Building real repositories to cover adoption's three modes would be slow and would mostly be testing
/// git. What is worth testing is what the framework does with the answers.
/// <para>
/// <strong>With one exception, and it was this file's own blind spot.</strong> This used to say a diff
/// with an untracked file in it was also not worth building for real, and that was wrong: the question
/// is not what git answers but <em>which question the framework asks it</em>. <c>Diff</c> ran
/// <c>git diff &lt;base&gt;</c>, which cannot see an untracked file, while <c>ChangedFiles</c> asked for
/// them explicitly -- so every cycle that created files recorded an empty patch beside a full list of
/// changes and a panel saying everything was in order. No fake could have caught that, because a fake
/// answers both questions from the same field. <c>GitDiffTests</c> uses a real repository for exactly
/// that reason, and nothing else.
/// </para>
/// <para>
/// Every answer defaults to the shape a working repository gives, so a test says only what it is about.
/// </para>
/// </remarks>
internal sealed class FakeRepository : IRepository
{
    /// <summary>Whether this pretends to be a repository at all.</summary>
    public bool Repository { get; init; } = true;

    /// <summary>What git is tracking.</summary>
    public IReadOnlyList<string> Tracked { get; init; } = [];

    /// <summary>What differs from the base commit, including anything untracked.</summary>
    public IReadOnlyList<string> Changed { get; init; } = [];

    /// <summary>The commit a cycle's branch diverged at, or null when git cannot say.</summary>
    public string? Base { get; init; } = "0123456789abcdef0123456789abcdef01234567";

    /// <summary>The patch.</summary>
    public string? Patch { get; init; } = "diff --git a/src/Thing.cs b/src/Thing.cs\n";

    /// <summary>Who git thinks is working.</summary>
    public string? Name { get; init; } = "Peter Almanzar";

    /// <summary>
    /// The branch checked out.
    /// </summary>
    /// <remarks>
    /// Defaults to a branch that is not a cycle branch, so a test that does not mention it is a test
    /// about something else -- and the turn-end gate's first rule is to say nothing off a cycle.
    /// </remarks>
    public string? Branch { get; init; } = "master";

    /// <summary>What was committed, so a test can assert what was staged.</summary>
    public List<IReadOnlyList<string>> Commits { get; } = [];

    /// <summary>The messages of the commits a branch has, newest first.</summary>
    public IReadOnlyList<string> Messages { get; init; } = [];

    /// <summary>What the last Diff asked git to leave out, so a test can assert the question.</summary>
    public IReadOnlyList<string>? Excluded { get; private set; }

    public bool IsRepository(string workingDirectory) => Repository;

    public IReadOnlyList<string> TrackedFiles(string workingDirectory) => Tracked;

    public string? UserName(string workingDirectory) => Name;

    public string? CurrentBranch(string workingDirectory) => Branch;

    /// <summary>What <see cref="CommonDirectory"/> reports; null, the default, claims nothing shared.</summary>
    public string? Common { get; init; }

    public string? CommonDirectory(string workingDirectory) => Common;

    /// <summary>Every git command <see cref="Git"/> was asked to run, as working directory and arguments, in order.</summary>
    public List<(string Directory, string Arguments)> Ran { get; } = [];

    /// <summary>What <see cref="Git"/> answers when a command starts with one of these: a failure saying so.</summary>
    public Dictionary<string, string> GitFailures { get; } = new(StringComparer.Ordinal);

    public Result<string> Git(string workingDirectory, string arguments)
    {
        Ran.Add((workingDirectory, arguments));

        foreach ((string prefix, string why) in GitFailures)
        {
            if (arguments.StartsWith(prefix, StringComparison.Ordinal))
            {
                return Result.Fail<string>(why);
            }
        }

        return Result.Ok(string.Empty);
    }

    public Result Commit(string workingDirectory, IReadOnlyList<string> paths, string message)
    {
        Commits.Add(paths);
        return Result.Ok();
    }

    /// <summary>Every branch <see cref="SwitchToNewBranch"/> was asked to create, in order.</summary>
    public List<string> Created { get; } = [];

    public Result SwitchToNewBranch(string workingDirectory, string branch)
    {
        Created.Add(branch);
        Refs.Add(branch);
        return Result.Ok();
    }

    /// <summary>What <see cref="UncommittedChanges"/> answers.</summary>
    public IReadOnlyList<string> Uncommitted { get; init; } = [];

    public IReadOnlyList<string> UncommittedChanges(string workingDirectory) => Uncommitted;

    /// <summary>What <see cref="Ignored"/> answers, of the paths it is asked about.</summary>
    public IReadOnlyList<string> IgnoredPaths { get; init; } = [];

    public IReadOnlyList<string> Ignored(string workingDirectory, IReadOnlyList<string> paths) =>
        [.. paths.Where(path => IgnoredPaths.Contains(path, StringComparer.Ordinal))];

    public string? MergeBase(string workingDirectory, string branch, string integrationBranch) => Base;

    /// <summary>The <c>(ancestor, descendant)</c> pairs <see cref="IsAncestor"/> says hold; a commit is always its own.</summary>
    public HashSet<(string Ancestor, string Descendant)> Ancestors { get; } = [];

    public bool IsAncestor(string workingDirectory, string ancestor, string descendant) =>
        string.Equals(ancestor, descendant, StringComparison.Ordinal) || Ancestors.Contains((ancestor, descendant));

    /// <summary>The files <see cref="ReadAt"/> returns, keyed <c>reference:path</c>.</summary>
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    /// <summary>What <see cref="LastCommitTouching"/> returns, keyed <c>reference:path</c>.</summary>
    public Dictionary<string, (string Commit, DateTimeOffset When)> Touched { get; } = new(StringComparer.Ordinal);

    public string? ReadAt(string workingDirectory, string reference, string path) =>
        Files.TryGetValue(reference + ":" + path, out string? text) ? text : null;

    public string? ShortCommit(string workingDirectory, string reference) => Refs.Contains(reference) ? "a1b2c3d" : null;

    public (string Commit, DateTimeOffset When)? LastCommitTouching(string workingDirectory, string reference, string path) =>
        Touched.TryGetValue(reference + ":" + path, out (string Commit, DateTimeOffset When) found) ? found : null;

    /// <summary>What <see cref="CommitsTouching"/> returns, keyed <c>reference:path</c>, oldest first.</summary>
    public Dictionary<string, List<(string Commit, DateTimeOffset When)>> History { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<(string Commit, DateTimeOffset When)> CommitsTouching(string workingDirectory, string reference, string path) =>
        History.TryGetValue(reference + ":" + path, out List<(string Commit, DateTimeOffset When)>? found) ? found : [];

    /// <summary>The references <see cref="RefExists"/> says exist.</summary>
    public HashSet<string> Refs { get; } = new(StringComparer.Ordinal);

    /// <summary>The <c>reference:path</c> pairs <see cref="PathExistsAt"/> says exist.</summary>
    public HashSet<string> PathsAt { get; } = new(StringComparer.Ordinal);

    public bool RefExists(string workingDirectory, string reference) => Refs.Contains(reference);

    public bool PathExistsAt(string workingDirectory, string reference, string path) =>
        PathsAt.Contains(reference + ":" + path);

    /// <summary>What <see cref="RemoteBranches"/> reports, or null for there being no remote.</summary>
    public IReadOnlyList<string>? Remote { get; set; } = [];

    public IReadOnlyList<string>? RemoteBranches(string workingDirectory, string prefix) =>
        Remote?.Where(branch => branch.StartsWith(prefix, StringComparison.Ordinal)).ToList();

    /// <summary>How many times <see cref="Branches"/> was asked for each prefix, so a test can hold a request to asking once.</summary>
    public Dictionary<string, int> ListedBy { get; } = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public IReadOnlyList<string> Branches(string workingDirectory, string prefix)
    {
        ListedBy[prefix] = ListedBy.GetValueOrDefault(prefix) + 1;
        return [.. Refs.Where(name => name.StartsWith(prefix, StringComparison.Ordinal) || name.StartsWith("origin/" + prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
    }

    /// <summary>What <see cref="Worktrees"/> reports.</summary>
    public List<(string Path, string? Branch)> WorktreeList { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<(string Path, string? Branch)> Worktrees(string workingDirectory) => WorktreeList;

    /// <summary>What <see cref="CommittedChanges"/> reports, or null for git not being able to say.</summary>
    public IReadOnlyList<string>? Committed { get; set; }

    /// <summary>What <see cref="CommittedChanges"/> reports for a given pair, before falling back to <see cref="Committed"/>.</summary>
    public Dictionary<(string From, string Until), IReadOnlyList<string>> CommittedBetween { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string>? CommittedChanges(string workingDirectory, string from, string until) =>
        CommittedBetween.TryGetValue((from, until), out IReadOnlyList<string>? paths) ? paths : Committed;

    /// <summary>What <see cref="MergeTree"/> answers for a pair of commits; a pair not here is one git cannot merge.</summary>
    public Dictionary<(string Ours, string Theirs), (string Tree, IReadOnlyList<string> Conflicts)> Merges { get; } = [];

    /// <inheritdoc />
    public (string Tree, IReadOnlyList<string> Conflicts)? MergeTree(string workingDirectory, string ours, string theirs) =>
        Merges.TryGetValue((ours, theirs), out (string Tree, IReadOnlyList<string> Conflicts) merged) ? merged : null;

    /// <inheritdoc />
    public (string Tree, IReadOnlyList<string> Conflicts)? MergeTreeTakingTheirs(string workingDirectory, string ours, string theirs) =>
        MergeTree(workingDirectory, ours, theirs) is { } merged ? (merged.Tree, []) : null;

    public string? Diff(string workingDirectory, string from, IReadOnlyList<string> exclude)
    {
        Excluded = exclude;
        return Patch;
    }

    /// <summary>The commit <see cref="CommitOf"/> answers for <c>HEAD</c>, or null for git not being able to say.</summary>
    public string? Head { get; init; } = "fedcba9876543210fedcba9876543210fedcba98";

    /// <summary>The two commits the last <see cref="DiffBetween"/> was asked about.</summary>
    public (string From, string Until)? Between { get; private set; }

    /// <summary>What <see cref="DiffBetween"/> answers, when it differs from <see cref="Patch"/>.</summary>
    public string? CommittedPatch { get; set; }

    public string? DiffBetween(string workingDirectory, string from, string until, IReadOnlyList<string> exclude)
    {
        Excluded = exclude;
        Between = (from, until);
        return CommittedPatch ?? Patch;
    }

    public string? CommitOf(string workingDirectory, string reference) =>
        reference == "HEAD" ? Head : Refs.Contains(reference) ? reference : null;

    /// <summary>The commit or tree the last <see cref="ChangedFiles"/> was measured from.</summary>
    public string? ChangedFrom { get; private set; }

    public IReadOnlyList<string> ChangedFiles(string workingDirectory, string from)
    {
        ChangedFrom = from;
        return Changed;
    }

    public IReadOnlyList<string> CommitMessages(string workingDirectory, string branch, string from) =>
        Messages;

    /// <summary>What <see cref="FilesContaining"/> answers, keyed by the word, whatever the commit.</summary>
    public Dictionary<string, IReadOnlyList<string>> Containing { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<string> FilesContaining(string workingDirectory, string reference, string word, IReadOnlyList<string> exclude) =>
        Containing.TryGetValue(word, out IReadOnlyList<string>? paths) ? paths : [];
}
