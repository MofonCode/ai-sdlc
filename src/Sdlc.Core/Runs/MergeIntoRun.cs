using System.Globalization;
using System.Runtime.InteropServices;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Runs;

/// <summary>
/// Merges one branch into the run's branch checked out here -- a cycle's build, or the integration branch a run fell
/// behind -- runs the whole suite on the result, and keeps the merge only when it is green (D-234).
/// </summary>
/// <remarks>
/// <para><strong>The binary does every merge into a run, one at a time.</strong> A merge holds the repository's merge
/// lock from before it starts until its evidence is committed, so two cycles finishing together, or a person's session
/// beside a series, never merge into one branch at once.</para>
/// <para><strong>Each merge is tested where it lands.</strong> Two cycles can each pass on their own and fail together;
/// a cycle built beside another never ran the other's code. So the suite runs once on the merged commit, and a merge it
/// does not pass is undone, leaving the branch where it was.</para>
/// <para><strong>The merge is committed before the suite runs</strong>, on a working copy nobody had changed, so the
/// suite always runs on a commit: a solution's own <c>suite_command</c> may clone it rather than read the working tree,
/// and a merge it does not pass is undone as any other is (D-242).</para>
/// <para><strong>A conflict is never resolved here, but for the coverage baseline.</strong> The merge is abandoned and the
/// files named; which side wins is a person's to settle, or the cycle's to rebuild on the run's latest. The baseline
/// alone is the binary's own file, and two cycles passing in one wave both move it, so a conflict in it and nothing else
/// keeps the lower rate and the merge goes on to its suite like any other (D-256).</para>
/// </remarks>
public static class MergeIntoRun
{
    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddMergeIntoRunRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>How a merge ended.</summary>
    public enum Outcome
    {
        /// <summary>Merged, the suite green on the result, and its evidence committed.</summary>
        Merged,

        /// <summary>The two sides changed the same lines; the merge was abandoned.</summary>
        Conflict,

        /// <summary>Merged cleanly, but the result did not build or a test failed on it; the merge was undone.</summary>
        Red,
    }

    /// <summary>Merges a branch into the run checked out here.</summary>
    /// <param name="Kind">Which size of run.</param>
    /// <param name="Id">The run's id.</param>
    /// <param name="Source">What to merge: a branch, or a remote's branch.</param>
    /// <param name="Label">What it is, for the commit message and the report, as in <c>cycle 20261121_1000_00</c>.</param>
    public sealed record Command(RunKind Kind, string Id, string Source, string Label) : IRequest<Response>;

    /// <summary>How the merge ended.</summary>
    /// <param name="Outcome">Merged, a conflict, or red.</param>
    /// <param name="Detail">What happened, in a sentence a report can carry.</param>
    /// <param name="Head">The merge commit the suite ran on, when it merged.</param>
    /// <param name="Files">The files a conflict stopped on, or the tests a red suite failed.</param>
    public sealed record Response(Outcome Outcome, string Detail, string? Head, IReadOnlyList<string> Files);

    private sealed class Handler(SolutionRoot solution, IRepository repository, ISuiteRunner suite, TimeProvider clock)
        : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            string branch = RunBranch.NameOf(request.Kind, request.Id);

            if (!string.Equals(repository.CurrentBranch(root), branch, StringComparison.Ordinal))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"A merge into {branch} runs in its worktree, and {root} is on {repository.CurrentBranch(root) ?? "no branch"}."));
            }

            if (repository.UncommittedChanges(root) is { Count: > 0 } dirty)
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{branch} has changes nobody committed ({string.Join(", ", dirty.Take(5))}), and a merge that failed would undo them with itself. Commit them first."));
            }

            if (repository.CommonDirectory(root) is not { } common)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"{root} is not in a git repository."));
            }

            using IDisposable held = await MergeLock.Take(common, cancellationToken).ConfigureAwait(false);

            if (repository.CommitOf(root, "HEAD") is not { } before)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"{branch} has no commit to merge into."));
            }

            string message = string.Create(CultureInfo.InvariantCulture, $"Merge {request.Label} into {branch}");
            (int merged, string said) = await LongProcess
                .Git(root, cancellationToken, "merge", "--no-ff", "--no-edit", "-m", message, request.Source)
                .ConfigureAwait(false);

            string settled = string.Empty;

            if (merged != 0)
            {
                (_, string unmerged) = await LongProcess.Git(root, cancellationToken, "diff", "--name-only", "--diff-filter=U").ConfigureAwait(false);
                List<string> files = [.. Lines(unmerged)];

                if (files is [Baseline] && await SettleBaseline(root, cancellationToken).ConfigureAwait(false) is { } kept)
                {
                    settled = kept;
                }
                else
                {
                    await LongProcess.Git(root, cancellationToken, "merge", "--abort").ConfigureAwait(false);

                    return Result.Ok(new Response(
                        Outcome.Conflict,
                        files.Count > 0
                            ? string.Create(CultureInfo.InvariantCulture, $"{request.Label} conflicts with {branch} in {string.Join(", ", files)}.")
                            : string.Create(CultureInfo.InvariantCulture, $"{request.Label} did not merge into {branch}: {Last(said)}"),
                        null,
                        files));
                }
            }

            string head = repository.CommitOf(root, "HEAD") ?? before;

            // Records alone -- a planning document, a parked file, a successor a wave wrote -- change nothing a suite runs,
            // so the merge is kept without one and the last merge evidence still speaks for the code.
            (_, string touched) = await LongProcess.Git(root, cancellationToken, "diff", "--name-only", before, head).ConfigureAwait(false);

            if (Lines(touched).All(path => path.StartsWith(Cycle.SdlcDirectoryName + "/", StringComparison.Ordinal)))
            {
                return Result.Ok(new Response(
                    Outcome.Merged,
                    string.Create(CultureInfo.InvariantCulture, $"{request.Label} merged into {branch}: records only, so no suite ran.{settled}"),
                    head,
                    []));
            }

            string results = Path.Combine(Path.GetTempPath(), "sdlc-merge-" + Guid.NewGuid().ToString("N"));

            try
            {
                SuiteRun run = await suite.Run(root, results, cancellationToken).ConfigureAwait(false);
                Result<List<RecordedTest>> tests = await Read(run, cancellationToken).ConfigureAwait(false);
                List<string> failed = tests.IsSuccess ? [.. tests.Value.Where(test => test.Outcome == TestOutcome.Failed).Select(test => test.Name)] : [];

                if (!run.Built || tests.IsFailed || failed.Count > 0)
                {
                    await LongProcess.Git(root, cancellationToken, "reset", "--hard", before).ConfigureAwait(false);

                    string why = !run.Built
                        ? (run.Stopped ?? "the result did not build") + Said(run.Log)
                        : tests.IsFailed
                            ? string.Join("; ", tests.Errors.Select(error => error.Message))
                            : string.Create(CultureInfo.InvariantCulture, $"{Count(failed.Count, "test")} failed on the result: {string.Join(", ", failed.Take(8))}{(failed.Count > 8 ? " and more" : string.Empty)}");

                    return Result.Ok(new Response(
                        Outcome.Red,
                        string.Create(CultureInfo.InvariantCulture, $"{request.Label} merged into {branch}{(settled.Length == 0 ? " cleanly" : string.Empty)}, but {why}, so the merge was undone."),
                        null,
                        failed));
                }

                Result kept = await Keep(root, request, head, tests.Value, run.Platform, cancellationToken).ConfigureAwait(false);

                if (kept.IsFailed)
                {
                    return kept.ToResult<Response>();
                }

                return Result.Ok(new Response(
                    Outcome.Merged,
                    string.Create(CultureInfo.InvariantCulture, $"{request.Label} merged into {branch} at {head[..Math.Min(12, head.Length)]}, {Count(tests.Value.Count, "test")} run on the result, none failing.{settled}"),
                    head,
                    []));
            }
            finally
            {
                if (Directory.Exists(results))
                {
                    Directory.Delete(results, recursive: true);
                }
            }
        }

        /// <summary>
        /// Settles a merge stopped only on the coverage baseline: writes the lower of the two rates, or the side that holds
        /// one, and concludes the merge with the message it was started with (D-256).
        /// </summary>
        /// <returns>The sentence the merge's report adds, or null when it could not be concluded and is a conflict after all.</returns>
        private static async Task<string?> SettleBaseline(string root, CancellationToken cancellationToken)
        {
            (int hasOurs, string ours) = await LongProcess.Git(root, cancellationToken, "show", ":2:" + Baseline).ConfigureAwait(false);
            (int hasTheirs, string theirs) = await LongProcess.Git(root, cancellationToken, "show", ":3:" + Baseline).ConfigureAwait(false);
            double? rate = Coverage.Settled(
                hasOurs == 0 ? Coverage.ReadBaseline(ours) : null,
                hasTheirs == 0 ? Coverage.ReadBaseline(theirs) : null);

            if (rate is null && hasOurs != 0)
            {
                return null;
            }

            // Neither side a rate: the run's side stands as it was.
            await File.WriteAllTextAsync(
                Path.Combine(root, Cycle.SdlcDirectoryName, Coverage.BaselineFileName),
                rate is { } value ? Coverage.WriteBaseline(value) : ours,
                cancellationToken).ConfigureAwait(false);

            if ((await LongProcess.Git(root, cancellationToken, "add", "--", Baseline).ConfigureAwait(false)).Code != 0
                || (await LongProcess.Git(root, cancellationToken, "commit", "--no-edit").ConfigureAwait(false)).Code != 0)
            {
                return null;
            }

            return rate is { } kept
                ? string.Create(CultureInfo.InvariantCulture, $" Both sides had moved the coverage baseline, so it keeps the lower rate, {kept:0.0000}.")
                : " Both sides had moved the coverage baseline and neither holds a rate, so the run's side stands.";
        }

        /// <summary>Every test the run's results files report; no results, or no tests, is a failure rather than a pass.</summary>
        private static async Task<Result<List<RecordedTest>>> Read(SuiteRun run, CancellationToken cancellationToken)
        {
            if (!run.Built)
            {
                return Result.Ok<List<RecordedTest>>([]);
            }

            List<RecordedTest> tests = [];

            foreach (string file in run.Results)
            {
                Result<IReadOnlyList<RecordedTest>> read = TestSummaryReader.ReadTrx(await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false), file);

                if (read.IsFailed)
                {
                    return read.ToResult<List<RecordedTest>>();
                }

                tests.AddRange(read.Value);
            }

            return tests.Count == 0
                ? Result.Fail<List<RecordedTest>>("no test ran on the result, which is a failure rather than a clean run")
                : Result.Ok(tests);
        }

        /// <summary>Writes the merge's evidence into the run's folder and commits it on top of the merge.</summary>
        /// <remarks>
        /// The commit and the normalised summary, and never the runner's own results files (D-243): the summary holds every
        /// test and its outcome, which is all the pull-request check reads, and a solution may refuse raw runner output in
        /// its tree. Folder replaced whole, so a results file an earlier release kept here is removed by the next merge.
        /// </remarks>
        private async Task<Result> Keep(
            string root,
            Command request,
            string head,
            List<RecordedTest> tests,
            string? platform,
            CancellationToken cancellationToken)
        {
            string directory = MergeEvidence.DirectoryIn(root, request.Kind, request.Id);

            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }

            Directory.CreateDirectory(directory);

            TestSummary summary = new(
                null,
                clock.GetUtcNow(),
                tests,
                platform ?? string.Create(CultureInfo.InvariantCulture, $"{RuntimeInformation.OSDescription.Trim()} {RuntimeInformation.OSArchitecture}"));

            await File.WriteAllTextAsync(Path.Combine(directory, RecordEvidence.HeadFileName), head + "\n", cancellationToken).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(directory, RecordEvidence.SummaryFileName), TestSummaryReader.Write(summary), cancellationToken).ConfigureAwait(false);

            return repository.Commit(
                root,
                [MergeEvidence.RelativeDirectory(request.Kind, request.Id)],
                string.Create(CultureInfo.InvariantCulture, $"Merge evidence: {request.Label}, suite green at {head[..Math.Min(12, head.Length)]}"));
        }

        private const string Baseline = Cycle.SdlcDirectoryName + "/" + Coverage.BaselineFileName;

        private static string[] Lines(string text) =>
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static string Last(string text) => Lines(text).LastOrDefault() ?? "git said nothing";

        /// <summary>The last lines a suite that did not run printed, for the refusal to quote, or nothing.</summary>
        private static string Said(string log)
        {
            string[] lines = Lines(log);

            return lines.Length == 0
                ? string.Empty
                : string.Create(CultureInfo.InvariantCulture, $" (it said: {string.Join(" / ", lines.TakeLast(3))})");
        }

        private static string Count(int count, string noun) =>
            string.Create(CultureInfo.InvariantCulture, $"{count} {noun}{(count == 1 ? string.Empty : "s")}");
    }
}
