using System.Diagnostics;
using System.Globalization;
using FluentResults;

namespace Sdlc.Core.Git;

/// <summary>
/// What the framework needs to ask git.
/// </summary>
/// <remarks>
/// An interface because adoption depends on the answers -- whether this is a repository at all, and
/// whether it already holds code -- and a test that had to build real repositories to cover the three
/// modes would be slow and would be testing git.
/// </remarks>
public interface IRepository
{
    /// <summary>Whether the directory is inside a git working tree.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>True when git recognises it.</returns>
    bool IsRepository(string workingDirectory);

    /// <summary>
    /// Every file git is tracking.
    /// </summary>
    /// <remarks>
    /// Tracked files rather than commits, because origin is about code rather than history: a repository
    /// holding one empty commit, a README and a licence has no solution in it yet.
    /// <para>
    /// <strong>Unfiltered. The caller decides what counts as code</strong> — <c>Initialise.IsCode</c> is
    /// where the framework's own files and a repository's furniture are excluded. This summary said
    /// "excluding anything the framework owns" while the implementation ran plain <c>git ls-files</c>,
    /// which matters because a second caller would otherwise assume filtering it does not get. F-37.
    /// </para>
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>The paths, relative to the root.</returns>
    IReadOnlyList<string> TrackedFiles(string workingDirectory);

    /// <summary>The configured user name, or null when git cannot say.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>The name, or null.</returns>
    string? UserName(string workingDirectory);

    /// <summary>
    /// The branch checked out, or null when there is not one.
    /// </summary>
    /// <remarks>
    /// Null rather than the literal <c>HEAD</c> for a detached head. A detached head is not a cycle
    /// branch, and the one caller asks this question only to find out whether it is on one -- so
    /// answering with a string that reads like a branch name would make it look like a cycle called
    /// HEAD.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>The branch name, or null.</returns>
    string? CurrentBranch(string workingDirectory);

    /// <summary>
    /// Stages the given paths and commits them.
    /// </summary>
    /// <param name="workingDirectory">Where to run.</param>
    /// <param name="paths">What to stage, relative to the root.</param>
    /// <param name="message">The commit message.</param>
    /// <returns>Success, or a failure carrying what git said.</returns>
    Result Commit(string workingDirectory, IReadOnlyList<string> paths, string message);

    /// <summary>
    /// Creates a branch at what is checked out and switches to it.
    /// </summary>
    /// <param name="workingDirectory">Where to run.</param>
    /// <param name="branch">The new branch's name.</param>
    /// <returns>Success, or a failure carrying what git said.</returns>
    Result SwitchToNewBranch(string workingDirectory, string branch);

    /// <summary>
    /// The paths with changes nobody has committed: modified, staged, deleted or untracked, and never
    /// ignored.
    /// </summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>The paths, relative to the root, or none when the working tree is clean.</returns>
    IReadOnlyList<string> UncommittedChanges(string workingDirectory);

    /// <summary>Which of the given paths git would leave out of a commit, by any ignore file that applies.</summary>
    /// <remarks>
    /// A tracked path is never ignored, whatever a pattern says, so a file somebody force-added once answers
    /// no. Whether the path exists does not matter: the question is what a pattern does to it.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="paths">The paths, relative to <paramref name="workingDirectory"/>.</param>
    /// <returns>The ones git ignores, as given; empty when none is, or git cannot say.</returns>
    IReadOnlyList<string> Ignored(string workingDirectory, IReadOnlyList<string> paths);

    /// <summary>
    /// Where a branch diverged from the integration branch, or from the default branch when there is none.
    /// </summary>
    /// <remarks>
    /// A merge base rather than the default branch's current tip. Measuring from the tip would show every
    /// commit somebody else merged while this cycle was open as part of this change, and a diff that wide
    /// makes the declared-file comparison meaningless and the proof unreadable.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="branch">The cycle's branch, or <c>HEAD</c> for whatever is checked out.</param>
    /// <param name="integrationBranch">
    /// The solution's integration branch, tried first (D-83). A cycle branches from it and lands back on it,
    /// so measuring from the default branch would count every cycle merged into it since the last
    /// promotion as part of this change. Skipped when it does not exist, so a solution with none measures
    /// from its default branch as before.
    /// </param>
    /// <returns>The commit, or null when git cannot say.</returns>
    string? MergeBase(string workingDirectory, string branch, string integrationBranch);

    /// <summary>Whether one commit is an ancestor of another, or the same commit.</summary>
    /// <remarks>
    /// What lets a cycle built after another on the same branch be measured from where that one ended, rather than
    /// from where the branch left the integration branch.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="ancestor">The commit that may come first.</param>
    /// <param name="descendant">The commit that may come after it.</param>
    /// <returns>True when git says so; false when it does not, or cannot say.</returns>
    bool IsAncestor(string workingDirectory, string ancestor, string descendant);

    /// <summary>The diff from a commit to the working tree, including what is not yet committed.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="from">The commit to measure from.</param>
    /// <param name="exclude">
    /// Top-level paths to leave out of the patch, or none. Required rather than optional because what a
    /// patch is <em>for</em> decides what belongs in it, and the one caller has an answer.
    /// </param>
    /// <returns>The patch, or null when git cannot say.</returns>
    string? Diff(string workingDirectory, string from, IReadOnlyList<string> exclude);

    /// <summary>The diff between two commits, leaving paths out.</summary>
    /// <remarks>
    /// Committed state only, so the same two commits give the same patch on any clone that holds them: what
    /// lets the chain rebuild the diff a verify judged rather than trust a stored copy of it (D-124).
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="from">The commit to measure from.</param>
    /// <param name="until">The commit to measure to.</param>
    /// <param name="exclude">Top-level paths to leave out of the patch, or none.</param>
    /// <returns>The patch, or null when git cannot say -- one of the commits is not in this clone.</returns>
    string? DiffBetween(string workingDirectory, string from, string until, IReadOnlyList<string> exclude);

    /// <summary>The full id of the commit a reference names.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">A branch, a tag, <c>HEAD</c> or a commit.</param>
    /// <returns>The forty-character id, or null when the reference names no commit.</returns>
    string? CommitOf(string workingDirectory, string reference);

    /// <summary>The paths that differ from a commit, including untracked files.</summary>
    /// <remarks>
    /// Untracked files are included deliberately. A new file an agent wrote and never staged is part of the
    /// change, and leaving it out would make the comparison miss exactly the case it is best at catching.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="from">The commit to measure from.</param>
    /// <returns>The paths, relative to the root.</returns>
    IReadOnlyList<string> ChangedFiles(string workingDirectory, string from);

    /// <summary>
    /// The branches on the remote whose names start with a prefix, or null when there is no remote or git
    /// cannot reach it.
    /// </summary>
    /// <remarks>
    /// The remote rather than local branches, because the factory's skip rule asks what somebody has
    /// pushed — a pipeline agent's fresh clone has no local branches, and a person's has stale ones. Null
    /// is distinct from empty: a solution that cannot see its remote holds nothing back, and says so.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="prefix">The start of the branch names wanted, as in <c>cycle/</c>.</param>
    /// <returns>The branch names, without <c>refs/heads/</c>.</returns>
    IReadOnlyList<string>? RemoteBranches(string workingDirectory, string prefix);

    /// <summary>
    /// The branches this clone knows whose names start with a prefix: its own, then those it last fetched
    /// from origin, as <c>origin/</c> and the name. Nothing is fetched.
    /// </summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="prefix">The start of the branch names wanted, as in <c>sandbox/</c>.</param>
    /// <returns>The short names; empty outside a repository.</returns>
    IReadOnlyList<string> Branches(string workingDirectory, string prefix);

    /// <summary>Every worktree of this repository, the main one first, with the branch each has checked out.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>Each worktree's path and branch, the branch null when it is detached; empty outside a repository.</returns>
    IReadOnlyList<(string Path, string? Branch)> Worktrees(string workingDirectory);

    /// <summary>A file's contents as a given commit holds it, or null when it does not.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The commit or branch to read from.</param>
    /// <param name="path">The path, relative to the root, with forward slashes.</param>
    /// <returns>The text, or null.</returns>
    string? ReadAt(string workingDirectory, string reference, string path);

    /// <summary>A commit's abbreviated hash, or null when git cannot resolve it.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The commit or branch.</param>
    /// <returns>The short hash, or null.</returns>
    string? ShortCommit(string workingDirectory, string reference);

    /// <summary>The newest commit reachable from a reference that touched a path, and when it was made.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The branch to walk.</param>
    /// <param name="path">The path, relative to the root, with forward slashes.</param>
    /// <returns>The commit and its date, or null when none touched it.</returns>
    (string Commit, DateTimeOffset When)? LastCommitTouching(string workingDirectory, string reference, string path);

    /// <summary>Every commit reachable from a reference that touched a path, oldest first.</summary>
    /// <remarks>
    /// What the harvest report reads a cycle's verify history from: each verdict was a commit of
    /// <c>verify.md</c>, and only the last survives on disk.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The branch to walk.</param>
    /// <param name="path">The path, relative to the root, with forward slashes.</param>
    /// <returns>The commits and their dates, or none when git cannot say.</returns>
    IReadOnlyList<(string Commit, DateTimeOffset When)> CommitsTouching(string workingDirectory, string reference, string path);

    /// <summary>Whether a reference — a branch, a remote branch, a commit — exists.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The reference, as in <c>origin/development</c>.</param>
    /// <returns>True when git can resolve it to a commit.</returns>
    bool RefExists(string workingDirectory, string reference);

    /// <summary>Whether a file exists at a path in a given commit.</summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The commit or branch to look in.</param>
    /// <param name="path">The path, relative to the root, with forward slashes.</param>
    /// <returns>True when the commit holds the file.</returns>
    bool PathExistsAt(string workingDirectory, string reference, string path);

    /// <summary>The paths that differ between two commits, committed changes only.</summary>
    /// <remarks>
    /// Separate from <see cref="ChangedFiles"/>, which measures to the working tree and counts untracked
    /// files. The pull-request check asks what a pull request carries, and on a pipeline agent that has
    /// just built, the working tree holds whatever the build left there.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="from">The commit to measure from.</param>
    /// <param name="until">The commit to measure to.</param>
    /// <returns>The paths, relative to the root, or null when git cannot say.</returns>
    IReadOnlyList<string>? CommittedChanges(string workingDirectory, string from, string until);

    /// <summary>
    /// The tree a merge of two commits would produce, written to git's objects without touching the working tree, the
    /// index or any branch.
    /// </summary>
    /// <remarks>
    /// What lets a cycle on a run's branch that merged the integration branch after the cycle before it be measured
    /// from where it started with that merge taken in, so the merged changes are not counted as its own (D-206). The
    /// same two commits give the same tree, so the patch can be rebuilt on any clone that holds them. Needs git 2.38
    /// or later, for <c>git merge-tree --write-tree</c>.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="ours">One commit.</param>
    /// <param name="theirs">The other.</param>
    /// <returns>
    /// The tree's id and the paths the merge could not settle, none when it was clean; null when git cannot say --
    /// a commit this clone does not hold, or a git too old to merge without a working tree.
    /// </returns>
    (string Tree, IReadOnlyList<string> Conflicts)? MergeTree(string workingDirectory, string ours, string theirs);

    /// <summary>
    /// As <see cref="MergeTree"/>, but a hunk both sides changed takes <paramref name="theirs"/>' side
    /// (<c>-X theirs</c>), so only a path one side deleted is left unsettled.
    /// </summary>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="ours">One commit.</param>
    /// <param name="theirs">The other, whose side wins.</param>
    /// <returns>The tree's id and the paths still unsettled; null when git cannot say.</returns>
    (string Tree, IReadOnlyList<string> Conflicts)? MergeTreeTakingTheirs(string workingDirectory, string ours, string theirs);

    /// <summary>
    /// The full message of every commit a branch has that the base does not.
    /// </summary>
    /// <remarks>
    /// Whole messages rather than subjects. The one caller reads the <c>Noticed:</c> lines a build writes
    /// after the body, so a subject line would return exactly the half that never carries one.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="branch">The branch whose commits to read.</param>
    /// <param name="from">The commit to measure from.</param>
    /// <returns>The messages, newest first, or none when git cannot say.</returns>
    IReadOnlyList<string> CommitMessages(string workingDirectory, string branch, string from);

    /// <summary>
    /// The directory every worktree of this repository shares: git's own, whichever worktree asks.
    /// </summary>
    /// <remarks>
    /// Where a cycle id is claimed, so two sandboxes opening a cycle in the same second collide there rather
    /// than each succeeding in its own folder (D-144).
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <returns>Its full path, or null outside a repository.</returns>
    string? CommonDirectory(string workingDirectory);

    /// <summary>
    /// Runs one git command the binary decided on, and says what went wrong when it fails.
    /// </summary>
    /// <remarks>
    /// For the commands the binary used to print for an agent to run -- a worktree, an admission -- and now runs
    /// itself, so that no skill needs a multi-command shell line to get there (D-183, D-184). Never a command a
    /// person typed: what this is handed is composed in the binary from refs and paths it read.
    /// </remarks>
    /// <param name="workingDirectory">Where to run it.</param>
    /// <param name="arguments">The arguments, after the word git.</param>
    /// <returns>What git printed, or a failure carrying what it said.</returns>
    Result<string> Git(string workingDirectory, string arguments);

    /// <summary>
    /// The files a commit holds that contain a word, as a whole word, with the directories given left out.
    /// </summary>
    /// <remarks>
    /// How a verify finds the test a proof names when the change never touched it (D-168): the name is in the
    /// file that defines it, and git searches the commit the build was recorded at rather than the working tree.
    /// </remarks>
    /// <param name="workingDirectory">Where to ask from.</param>
    /// <param name="reference">The commit to search.</param>
    /// <param name="word">The word, matched literally.</param>
    /// <param name="exclude">Directories to leave out, relative to the root.</param>
    /// <returns>The paths, relative to the root with forward slashes, or none.</returns>
    IReadOnlyList<string> FilesContaining(string workingDirectory, string reference, string word, IReadOnlyList<string> exclude);
}

/// <summary>
/// Asks the real git.
/// </summary>
/// <remarks>
/// Spawns the git executable rather than linking a library. The framework needs four facts and a commit,
/// and a managed git implementation would be a large dependency carried for that -- while every machine
/// running this already has the tool the user's own workflow depends on.
/// </remarks>
public sealed class GitRepository : IRepository
{
    // Short, because every one of these runs on a path a person is waiting on. A git that has not
    // answered in five seconds is not going to, and failing to answer is handled rather than fatal.
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(5);

    /// <inheritdoc />
    public bool IsRepository(string workingDirectory) =>
        Run(workingDirectory, "rev-parse --is-inside-work-tree") is { } answer
        && answer.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public IReadOnlyList<string> TrackedFiles(string workingDirectory)
    {
        string? output = Run(workingDirectory, "ls-files");

        return Lines(output);
    }

    /// <inheritdoc />
    public string? UserName(string workingDirectory)
    {
        string? name = Run(workingDirectory, "config user.name")?.Trim();
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    /// <inheritdoc />
    public Result<string> Git(string workingDirectory, string arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(arguments);

        (string? output, string? error) = Ask(workingDirectory, arguments);

        return output is not null
            ? Result.Ok(output)
            : Result.Fail<string>(error ?? string.Create(CultureInfo.InvariantCulture, $"git {arguments} could not be started. Is git on the PATH?"));
    }

    /// <inheritdoc />
    public string? CommonDirectory(string workingDirectory)
    {
        string? common = Run(workingDirectory, "rev-parse --git-common-dir")?.Trim();

        return string.IsNullOrWhiteSpace(common) ? null : Path.GetFullPath(Path.Combine(workingDirectory, common));
    }

    /// <inheritdoc />
    public string? CurrentBranch(string workingDirectory)
    {
        string? branch = Run(workingDirectory, "rev-parse --abbrev-ref HEAD")?.Trim();

        return string.IsNullOrWhiteSpace(branch)
            || branch.Equals("HEAD", StringComparison.Ordinal)
            ? null
            : branch;
    }

    /// <inheritdoc />
    public Result Commit(string workingDirectory, IReadOnlyList<string> paths, string message)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (paths.Count == 0)
        {
            return Result.Ok();
        }

        // Each path quoted and staged explicitly rather than with `git add .`, so a commit made on a
        // person's behalf cannot pick up work they had in progress.
        string add = "add -- " + string.Join(' ', paths.Select(path => "\"" + path + "\""));

        (string? staged, string? staging) = Ask(workingDirectory, add);

        if (staged is null)
        {
            return Result.Fail(
                "git could not stage what init created. " + (staging ?? "It gave no reason."));
        }

        // The message goes through a file rather than the command line: it is multi-line, and quoting a
        // multi-line argument differs between the shells this might run under.
        string file = Path.Combine(Path.GetTempPath(), "sdlc-commit-" + Guid.NewGuid().ToString("N"));

        try
        {
            File.WriteAllText(file, message);

            (string? committed, string? complaint) = Ask(
                workingDirectory,
                string.Create(CultureInfo.InvariantCulture, $"commit -F \"{file}\""));

            return committed is null
                ? Result.Fail(
                    "git could not commit what init created. " + (complaint ?? "It gave no reason."))
                : Result.Ok();
        }
        finally
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }

    /// <inheritdoc />
    public string? MergeBase(string workingDirectory, string branch, string integrationBranch)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branch);
        ArgumentException.ThrowIfNullOrWhiteSpace(integrationBranch);

        // The integration branch first, remote then local, because that is what a cycle branched from.
        // Then the default branch, which is whatever the remote says it is, falling back to the local
        // main or master. Hard-coding one is how this breaks on the first repository that uses the other.
        string? head = Run(workingDirectory, "symbolic-ref --short refs/remotes/origin/HEAD")?.Trim();

        string[] candidates = head is { Length: > 0 }
            ? ["origin/" + integrationBranch, integrationBranch, head, "origin/main", "origin/master", "main", "master"]
            : ["origin/" + integrationBranch, integrationBranch, "origin/main", "origin/master", "main", "master"];

        foreach (string candidate in candidates)
        {
            if (Run(workingDirectory, $"merge-base {candidate} {branch}")?.Trim() is { Length: > 0 } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <inheritdoc />
    /// <remarks>
    /// <strong>Untracked files are added with <c>--intent-to-add</c> first, and that is the whole
    /// point.</strong> <c>git diff &lt;base&gt;</c> cannot see a file git is not tracking, so the patch
    /// recorded as evidence excluded every new file -- which is every first cycle and most feature
    /// work. The reassuring "every declared file changed, and nothing else did" came from
    /// <see cref="ChangedFiles"/>, which does include them, so the panel agreed while
    /// <c>diff.patch</c> was empty and there was nothing for a verify to cite.
    /// <para>
    /// <c>--intent-to-add</c> stages the path and none of the content, so a person's index keeps
    /// whatever they had staged and the file still shows as new in the patch. The alternative was a
    /// <c>--no-index</c> diff per untracked file, which is one process per file and produces a patch
    /// in a slightly different shape.
    /// </para>
    /// <para>
    /// <strong>Excluded paths are a pathspec rather than a filter over the output</strong>, so git never
    /// writes the hunks instead of this trimming them afterwards. A patch is read front to back by
    /// whoever has to adjudicate it, and the exclusion is what keeps the top of it from being something
    /// other than the change.
    /// </para>
    /// <para>
    /// <strong>Object ids in full</strong> (D-244). Git shortens the ids on a patch's <c>index</c> lines to a
    /// length it picks from how many objects the clone holds, so one change gave a patch with nine-character ids
    /// on a working copy and eight on the pull-request check's clone: the same commits, a different patch, and a
    /// verify sent back for evidence nobody changed. <c>--full-index</c> writes the same bytes on every clone.
    /// </para>
    /// </remarks>
    public string? Diff(string workingDirectory, string from, IReadOnlyList<string> exclude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(from);
        ArgumentNullException.ThrowIfNull(exclude);

        IReadOnlyList<string> untracked = Lines(
            Run(workingDirectory, "ls-files --others --exclude-standard"));

        if (untracked.Count > 0)
        {
            // Quoted individually, and a failure here is deliberately not fatal: a patch missing one
            // new file is worse than it should be, and no patch at all is worse still.
            _ = Run(
                workingDirectory,
                "add --intent-to-add -- " + string.Join(' ', untracked.Select(path => "\"" + path + "\"")));
        }

        if (exclude.Count == 0)
        {
            return Run(workingDirectory, $"diff --full-index {from}");
        }

        // The literal `.` is needed: a pathspec list of nothing but exclusions matches nothing, so
        // `-- :(exclude).sdlc` on its own produces an empty patch rather than everything else.
        string pathspec = string.Join(
            ' ',
            exclude.Select(path => "\":(exclude)" + path.Replace('\\', '/').Trim('/') + "\""));

        return Run(workingDirectory, $"diff --full-index {from} -- . {pathspec}");
    }

    /// <inheritdoc />
    /// <remarks>Object ids in full, for the reason <see cref="Diff"/> gives (D-244).</remarks>
    public string? DiffBetween(string workingDirectory, string from, string until, IReadOnlyList<string> exclude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(from);
        ArgumentException.ThrowIfNullOrWhiteSpace(until);
        ArgumentNullException.ThrowIfNull(exclude);

        string pathspec = string.Join(
            ' ',
            exclude.Select(path => "\":(exclude)" + path.Replace('\\', '/').Trim('/') + "\""));

        return exclude.Count == 0
            ? Run(workingDirectory, $"diff --full-index {from} {until}")
            : Run(workingDirectory, $"diff --full-index {from} {until} -- . {pathspec}");
    }

    /// <inheritdoc />
    public string? CommitOf(string workingDirectory, string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        return Run(workingDirectory, $"rev-parse --verify --quiet \"{reference}^{{commit}}\"")?.Trim() is { Length: 40 } id ? id : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ChangedFiles(string workingDirectory, string from)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(from);

        HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);

        foreach (string line in Lines(Run(workingDirectory, $"diff --name-only {from}")))
        {
            paths.Add(line);
        }

        // Untracked files too. A new file an agent wrote and never staged is part of the change, and
        // leaving it out would make the comparison miss the case it is best at catching.
        foreach (string line in Lines(Run(workingDirectory, "ls-files --others --exclude-standard")))
        {
            paths.Add(line);
        }

        return [.. paths.Order(StringComparer.Ordinal)];
    }

    /// <inheritdoc />
    public string? ReadAt(string workingDirectory, string reference, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // The trailing -- holds git to reading an object. Without it, a path with a glob character -- a plan's
        // `findings/*.json` -- is no object, so git takes the whole argument as a pathspec and prints the commit
        // checked out instead, and whatever read it took HEAD's header for the file.
        return Run(workingDirectory, $"show \"{reference}:{path}\" --");
    }

    /// <inheritdoc />
    public string? ShortCommit(string workingDirectory, string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        return Run(workingDirectory, $"rev-parse --short \"{reference}\"")?.Trim() is { Length: > 0 } hash ? hash : null;
    }

    /// <inheritdoc />
    public (string Commit, DateTimeOffset When)? LastCommitTouching(string workingDirectory, string reference, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string? line = Run(workingDirectory, $"log -1 --format=%H%x09%cI \"{reference}\" -- \"{path}\"")?.Trim();
        string[] parts = line?.Split('\t') ?? [];

        return parts.Length == 2
            && DateTimeOffset.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset when)
                ? (parts[0], when)
                : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<(string Commit, DateTimeOffset When)> CommitsTouching(string workingDirectory, string reference, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string? output = Run(workingDirectory, $"log --reverse --format=%H%x09%cI \"{reference}\" -- \"{path}\"");

        return
        [
            .. (output ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => line.Split('\t'))
                .Where(parts => parts.Length == 2)
                .Select(parts => (Commit: parts[0], Parsed: DateTimeOffset.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset when), When: when))
                .Where(entry => entry.Parsed)
                .Select(entry => (entry.Commit, entry.When)),
        ];
    }

    /// <inheritdoc />
    public Result SwitchToNewBranch(string workingDirectory, string branch)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branch);

        (string? switched, string? complaint) = Ask(workingDirectory, $"switch -c \"{branch}\"");

        return switched is null
            ? Result.Fail(string.Create(
                CultureInfo.InvariantCulture,
                $"git could not create {branch}. {complaint ?? "It gave no reason."}"))
            : Result.Ok();
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Ignored(string workingDirectory, IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // check-ignore exits 1 when nothing it was given is ignored, which Run reads as no output.
        return paths.Count == 0
            ? []
            : Lines(Run(workingDirectory, "check-ignore -- " + string.Join(' ', paths.Select(path => "\"" + path.Replace('\\', '/') + "\""))));
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Branches(string workingDirectory, string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        // A pattern matches whole path components, so it names the directory the prefix opens and the prefix
        // is held here: 'cycle/' asks for refs/heads/cycle, and a name such as 'cycle-x' is filtered out.
        string directory = prefix.TrimEnd('/');
        string remote = "origin/" + prefix;

        return
        [
            .. Lines(Run(workingDirectory, $"for-each-ref --format=%(refname:short) \"refs/heads/{directory}\" \"refs/remotes/origin/{directory}\""))
                .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) || name.StartsWith(remote, StringComparison.Ordinal)),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<(string Path, string? Branch)> Worktrees(string workingDirectory)
    {
        List<(string Path, string? Branch)> worktrees = [];
        string? path = null;
        string? branch = null;

        // Porcelain: a block per worktree, 'worktree <path>' first and 'branch refs/heads/<name>' when one is checked out.
        foreach (string line in Lines(Run(workingDirectory, "worktree list --porcelain")).Append("worktree"))
        {
            if (line.StartsWith("worktree", StringComparison.Ordinal))
            {
                if (path is not null)
                {
                    worktrees.Add((path, branch));
                }

                path = line.Length > "worktree ".Length ? line["worktree ".Length..] : null;
                branch = null;
            }
            else if (line.StartsWith("branch refs/heads/", StringComparison.Ordinal))
            {
                branch = line["branch refs/heads/".Length..];
            }
        }

        return worktrees;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> UncommittedChanges(string workingDirectory)
    {
        // Porcelain v1 is a two-character status, a space, then the path -- and "old -> new" for a rename,
        // where the path that exists now is the second. Split here rather than through Lines, which trims
        // each entry and would take the leading space of " M" with it.
        string output = Run(workingDirectory, "status --porcelain --untracked-files=all") ?? string.Empty;

        return
        [
            .. output.ReplaceLineEndings().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.Length > 3)
                .Select(line => line[3..])
                .Select(path => path.Contains(" -> ", StringComparison.Ordinal) ? path[(path.IndexOf(" -> ", StringComparison.Ordinal) + 4)..] : path)
                .Select(path => path.Trim('"')),
        ];
    }

    /// <inheritdoc />
    public bool IsAncestor(string workingDirectory, string ancestor, string descendant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ancestor);
        ArgumentException.ThrowIfNullOrWhiteSpace(descendant);

        // The exit code is the answer: zero when it is, one when it is not, anything else when git cannot say.
        return Run(workingDirectory, $"merge-base --is-ancestor \"{ancestor}\" \"{descendant}\"") is not null;
    }

    /// <inheritdoc />
    public bool RefExists(string workingDirectory, string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        return Run(workingDirectory, $"rev-parse --verify --quiet \"{reference}^{{commit}}\"") is { Length: > 0 };
    }

    /// <inheritdoc />
    public bool PathExistsAt(string workingDirectory, string reference, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Run(workingDirectory, $"cat-file -e \"{reference}:{path}\"") is not null;
    }

    /// <inheritdoc />
    public IReadOnlyList<string>? RemoteBranches(string workingDirectory, string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        const string Heads = "refs/heads/";
        string? output = Run(workingDirectory, $"ls-remote --heads origin \"{Heads}{prefix}*\"");

        if (output is null)
        {
            return null;
        }

        return
        [
            .. output
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => line.Split('\t'))
                .Where(parts => parts.Length == 2 && parts[1].StartsWith(Heads, StringComparison.Ordinal))
                .Select(parts => parts[1][Heads.Length..]),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<string> FilesContaining(string workingDirectory, string reference, string word, IReadOnlyList<string> exclude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(word);
        ArgumentNullException.ThrowIfNull(exclude);

        // A quote would end the argument early, and no test name a runner reports carries one.
        if (word.Contains('"', StringComparison.Ordinal))
        {
            return [];
        }

        string pathspec = string.Join(
            ' ',
            exclude.Select(path => "\":(exclude)" + path.Replace('\\', '/').Trim('/') + "\""));

        // git grep names each file "<commit>:<path>"; exit 1, no match, is null and so no files.
        return
        [
            .. Lines(Run(workingDirectory, $"grep -l -w -F -e \"{word}\" {reference} -- . {pathspec}"))
                .Select(line => line.StartsWith(reference + ":", StringComparison.Ordinal) ? line[(reference.Length + 1)..] : line)
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<string>? CommittedChanges(string workingDirectory, string from, string until)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(from);
        ArgumentException.ThrowIfNullOrWhiteSpace(until);

        string? output = Run(workingDirectory, $"diff --name-only {from} {until}");

        return output is null
            ? null
            : [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    /// <inheritdoc />
    /// <remarks>
    /// <c>--name-only</c> lists each conflicted path once after the tree, and <c>--no-messages</c> leaves out the
    /// explanations, so the output is the tree and the paths alone. Exit 0 is a clean merge, 1 a merge with conflicts;
    /// anything else is git unable to say.
    /// </remarks>
    public (string Tree, IReadOnlyList<string> Conflicts)? MergeTree(string workingDirectory, string ours, string theirs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ours);
        ArgumentException.ThrowIfNullOrWhiteSpace(theirs);

        (int? code, string said) = Exit(workingDirectory, $"merge-tree --write-tree --name-only --no-messages \"{ours}\" \"{theirs}\"");

        if (code is not (0 or 1))
        {
            return null;
        }

        IReadOnlyList<string> lines = Lines(said);

        return lines.Count == 0 || lines[0].Length < 40
            ? null
            : (lines[0], [.. lines.Skip(1).Distinct(StringComparer.Ordinal)]);
    }

    /// <inheritdoc />
    public (string Tree, IReadOnlyList<string> Conflicts)? MergeTreeTakingTheirs(string workingDirectory, string ours, string theirs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ours);
        ArgumentException.ThrowIfNullOrWhiteSpace(theirs);

        (int? code, string said) = Exit(workingDirectory, $"merge-tree --write-tree --name-only --no-messages -X theirs \"{ours}\" \"{theirs}\"");

        if (code is not (0 or 1))
        {
            return null;
        }

        IReadOnlyList<string> lines = Lines(said);

        return lines.Count == 0 || lines[0].Length < 40
            ? null
            : (lines[0], [.. lines.Skip(1).Distinct(StringComparer.Ordinal)]);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> CommitMessages(string workingDirectory, string branch, string from)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branch);
        ArgumentException.ThrowIfNullOrWhiteSpace(from);

        // Separated by a NUL rather than by blank lines, because a commit message contains blank lines by
        // construction -- the one between the subject and the body -- and splitting on those would turn
        // one message into several and a wrapped Noticed: line into a fragment.
        string? output = Run(workingDirectory, $"log {from}..{branch} --format=%B%x00");

        if (output is null)
        {
            return [];
        }

        return
        [
            .. output
                .Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Select(message => message.Trim())
                .Where(message => message.Length > 0),
        ];
    }

    private static IReadOnlyList<string> Lines(string? output) => output is null
        ? []
        : [.. output
            .ReplaceLineEndings()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private static string? Run(string workingDirectory, string arguments) =>
        Ask(workingDirectory, arguments).Output;

    /// <summary>
    /// Runs git and returns both of what it said.
    /// </summary>
    /// <remarks>
    /// <strong>Both streams are drained concurrently, and that is the fix rather than tidiness.</strong>
    /// This redirected standard error and never read it, while <c>ReadToEnd</c> on standard output
    /// blocked with no timeout -- so git writing enough to fill the stderr pipe buffer meant git
    /// blocked on stderr, the parent blocked on stdout, and <see cref="_patience"/> was never reached.
    /// A real deadlock, not a slow path: <c>git add</c> on Windows emits one "LF will be replaced by
    /// CRLF" warning per file, so staging enough files gets there. It is in <c>init</c> and
    /// <c>evidence</c>, which have no external timeout; the hook paths are capped by the host config
    /// and would have failed rather than hung.
    /// <para>
    /// <strong>And a failure carries git's message.</strong> Every failure used to return null, so
    /// git's own reason was thrown away and <c>Commit</c> reported "git could not stage what init
    /// created" with nothing to act on -- which contradicts the framework's own standard that a
    /// refusal says what has to change, and <c>CON_10.3</c> is that rule.
    /// </para>
    /// </remarks>
    /// <param name="workingDirectory">Where to run it.</param>
    /// <param name="arguments">The arguments, after the word git.</param>
    /// <returns>
    /// The output when git succeeded, and otherwise null with whatever it said about why. Both are
    /// null when git could not be started at all.
    /// </returns>
    private static (string? Output, string? Error) Ask(string workingDirectory, string arguments)
    {
        (int? code, string said, string? error) = Execute(workingDirectory, arguments);

        return code == 0 ? (said, null) : (null, error);
    }

    /// <summary>Runs git and returns its exit code with what it printed, for a command whose non-zero exit is an answer.</summary>
    /// <param name="workingDirectory">Where to run it.</param>
    /// <param name="arguments">The arguments, after the word git.</param>
    /// <returns>The exit code, null when git could not be started or did not finish, and standard output.</returns>
    private static (int? Code, string Output) Exit(string workingDirectory, string arguments)
    {
        (int? code, string said, _) = Execute(workingDirectory, arguments);

        return (code, said);
    }

    private static (int? Code, string Output, string? Error) Execute(string workingDirectory, string arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        try
        {
            using var process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });

            if (process is null)
            {
                return (null, string.Empty, null);
            }

            // Started before either is awaited, so neither pipe can fill while this waits on the other.
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(_patience))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception killed) when (killed is InvalidOperationException or NotSupportedException)
                {
                    // It exited between the wait timing out and the kill. Nothing to do.
                }

                // TotalSeconds, not `_patience / 1000`. Dividing a TimeSpan by 1000 gives five
                // milliseconds, so the message read "did not finish within 00:00:00.0050000 seconds"
                // -- about a timeout nobody could have hit.
                return (null, string.Empty, string.Create(
                    CultureInfo.InvariantCulture,
                    $"git {arguments} did not finish within {_patience.TotalSeconds} seconds and was stopped."));
            }

            // Safe to block now: the process has exited, so both pipes are closed and complete.
            string said = output.GetAwaiter().GetResult();
            string complained = error.GetAwaiter().GetResult();

            return process.ExitCode == 0
                ? (0, said, null)
                : (process.ExitCode, said, string.IsNullOrWhiteSpace(complained)
                    ? string.Create(CultureInfo.InvariantCulture, $"git {arguments} exited {process.ExitCode} and said nothing.")
                    : complained.Trim());
        }
        catch (Exception error)
            when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // No git on PATH, or it could not be started. Every caller treats a null output as "git
            // cannot say", which is what lets a missing git produce a clear refusal rather than a
            // stack trace.
            return (null, string.Empty, "git could not be started. " + error.Message);
        }
    }
}
