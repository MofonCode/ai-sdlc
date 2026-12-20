using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Series;

/// <summary>
/// Starts a series: its branch, <c>series/&lt;id&gt;</c>, from the integration branch, in a worktree beside the
/// repository, with its record written and committed there.
/// </summary>
/// <remarks>
/// <para><strong>A series takes on its list and nothing else</strong> (D-231, D-236). The list is worked out and frozen
/// as it starts and printed with its size before anything runs: that is what the person agrees to, and the series ends
/// when nothing on it can be worked unattended. How many waves that takes follows from what waits on what.</para>
/// <para><strong>What it may do follows the approval setting, read once, here.</strong> Under <c>approval: none</c> it
/// plans and builds wave after wave; under <c>approval: required</c> it builds only cycles a person already approved,
/// because planning past that point would break the guarantee the setting exists for.</para>
/// </remarks>
public static class StartSeries
{
    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddStartSeriesRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Asks for a series to start.</summary>
    /// <param name="Buffer">The cycle buffer it hands each wave: the most cycles in progress at once, at least one (D-236).</param>
    public sealed record Command(int Buffer = Runs.WaveRecord.DefaultBuffer) : IRequest<Response>;

    /// <summary>The series started.</summary>
    /// <param name="Id">Its id.</param>
    /// <param name="Branch">Its branch.</param>
    /// <param name="Worktree">Its worktree's full path.</param>
    /// <param name="From">The reference it started from.</param>
    /// <param name="Record">Its record, as written.</param>
    public sealed record Response(string Id, string Branch, string Worktree, string From, SeriesRecord Record);

    /// <summary>What a person reads once a series has started: what it will do, and the next command.</summary>
    /// <param name="started">The series.</param>
    /// <returns>The text, ending in a newline.</returns>
    public static string Render(Response started)
    {
        ArgumentNullException.ThrowIfNull(started);

        string does = started.Record.Approval == ApprovalRequirement.None
            ? "approval: none, so it plans and builds every ready successor and parked cycle, wave after wave, asking nobody."
            : "approval: required, so it builds only cycles a person has already approved, in wave order, and plans nothing.";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"""
            Started series {started.Id} on {started.Branch}, from {started.From}, in {started.Worktree}: wave after wave until nothing on its list can be worked unattended, each wave with at most {started.Record.Buffer} cycle{(started.Record.Buffer == 1 ? string.Empty : "s")} in progress at once.
            The solution declares {does}
            Next: 'sdlc series run {started.Id} --solution "{started.Worktree}"' starts its own process there; it ends in one pull request.

            """);
    }

    private sealed class Handler(SolutionRoot solution, IRepository repository, TimeProvider clock) : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.Buffer < 1)
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"A wave has at least one cycle in progress at a time, and {request.Buffer} is not one. Leave --buffer out for {Runs.WaveRecord.DefaultBuffer}, or name a number, as in 'sdlc series start --buffer 1'."));
            }

            string root = solution.Path;

            if (!repository.IsRepository(root))
            {
                return Result.Fail<Response>("A series runs on a branch of its own, and this is not a git repository.");
            }

            if (Paused(root) is { } open)
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Series {open.Id} paused at its run's time limit at {open.Paused:yyyy-MM-dd HH:mm} UTC and is still open; a second series would build the same work. Continue it -- 'sdlc series run {open.Id}', a rerun of the pipeline run that started it, or 'sdlc factory run --series {open.Id}' -- or cut it short with 'sdlc series finish {open.Id}', which opens the pull request for what it has."));
            }

            string integration = await SolutionDocument.IntegrationBranchOf(root, cancellationToken).ConfigureAwait(false);

            if (new[] { "origin/" + integration, integration }.FirstOrDefault(name => repository.RefExists(root, name)) is not { } from)
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"There is no {integration} branch here or on origin for the series to start from. Fetch it, or create it, and start again."));
            }

            ApprovalRequirement approval = await SolutionDocument.ApprovalOf(root, cancellationToken).ConfigureAwait(false);
            string id = RunBranch.Allocate(clock);
            string branch = RunBranch.NameOf(RunKind.Series, id);
            string worktree = Path.GetFullPath(Path.Combine(root, RunBranch.WorktreePath(root, RunKind.Series, id)));

            Result<string> opened = repository.Git(root, string.Create(
                CultureInfo.InvariantCulture,
                $"worktree add --no-track -b {branch} \"{worktree}\" {from}"));

            if (opened.IsFailed)
            {
                return opened.ToResult<Response>();
            }

            var record = SeriesRecord.Start(id, clock.GetUtcNow(), approval, request.Buffer);
            string path = SeriesRecord.PathIn(worktree, id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, record.Write(), cancellationToken).ConfigureAwait(false);

            Result committed = repository.Commit(
                worktree,
                [SeriesRecord.RelativeDirectory(id) + "/" + SeriesRecord.FileName],
                string.Create(CultureInfo.InvariantCulture, $"Start series {id}"));

            return committed.IsFailed
                ? committed
                : Result.Ok(new Response(id, branch, worktree, from, record));
        }

        /// <summary>
        /// A series paused at its run's time limit and not rejected, on the remote or here, the remote's record read first
        /// since a continue elsewhere wrote it; or null. One open series at a time (D-252).
        /// </summary>
        private SeriesRecord? Paused(string root)
        {
            Result<string> listed = repository.Git(root, "for-each-ref --format=%(refname:short) refs/remotes/origin/series/ refs/heads/series/");
            HashSet<string> seen = new(StringComparer.Ordinal);

            foreach (string reference in (listed.ValueOrDefault ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string id = reference[(reference.IndexOf(RunBranch.SeriesPrefix, StringComparison.Ordinal) + RunBranch.SeriesPrefix.Length)..];

                if (!seen.Add(id))
                {
                    continue;
                }

                string folder = SeriesRecord.RelativeDirectory(id);

                if (repository.ReadAt(root, reference, folder + "/" + SeriesRecord.FileName) is { } text
                    && SeriesRecord.Parse(text, reference) is { IsSuccess: true, Value: { Paused: not null } paused }
                    && !repository.PathExistsAt(root, reference, folder + "/" + SeriesRecord.AbandonedFileName))
                {
                    return paused;
                }
            }

            return null;
        }
    }
}
