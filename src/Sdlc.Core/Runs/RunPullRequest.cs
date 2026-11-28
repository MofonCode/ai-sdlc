using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Runs;

/// <summary>
/// The end of a run, a wave a person started or a series: take in the integration branch if it moved, tested where it
/// lands as any merge is, then start the process that opens the run's one pull request, <c>pr --run</c> (D-227, D-234).
/// </summary>
/// <remarks>
/// The caller's step, never the wave's: a wave inside a series opens nothing and merges into its series; only what
/// stands at the top of a run opens a pull request.
/// </remarks>
public static class RunPullRequest
{
    /// <summary>The prompt the pull request's process is started with.</summary>
    public const string Prompt = "/sdlc:pr --run";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddRunPullRequestRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Opens the pull request of the run checked out here.</summary>
    /// <param name="Kind">Which size of run.</param>
    /// <param name="Id">The run's id.</param>
    /// <param name="PluginDirectory">This release's skills.</param>
    public sealed record Command(RunKind Kind, string Id, string PluginDirectory) : IRequest<Response>;

    /// <summary>How it ended.</summary>
    /// <param name="Stopped">Why no pull request was opened, or null when its process ran to the end.</param>
    /// <param name="Said">What the pull request's process handed back.</param>
    public sealed record Response(string? Stopped, string? Said);

    private sealed class Handler(SolutionRoot solution, Mediator mediator, IRepository repository, IAgentProcess agents)
        : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            string integration = await SolutionDocument.IntegrationBranchOf(root, cancellationToken).ConfigureAwait(false);

            if (TargetFreshness.Check(repository, root, integration).Standing == Freshness.Behind)
            {
                Result<MergeIntoRun.Response> merged = await mediator
                    .Send<MergeIntoRun.Command, MergeIntoRun.Response>(
                        new MergeIntoRun.Command(request.Kind, request.Id, "origin/" + integration, "the integration branch " + integration),
                        cancellationToken)
                    .ConfigureAwait(false);

                if (merged.IsFailed)
                {
                    return merged.ToResult<Response>();
                }

                if (merged.Value.Outcome != MergeIntoRun.Outcome.Merged)
                {
                    return Result.Ok(new Response(
                        string.Create(CultureInfo.InvariantCulture, $"{RunBranch.NameOf(request.Kind, request.Id)} fell behind {integration}, and taking it in did not hold: {merged.Value.Detail} No pull request was opened; '/sdlc:remediate' settles it with a person."),
                        null));
                }
            }

            Result<AgentExit> opened = await BuildRun.Start(
                agents,
                root,
                tools => ["--plugin-dir", request.PluginDirectory, "-p", Prompt, .. BuildRun.OutputFormat, "--allowedTools", .. BuildRun.AllowedToolsWith(tools)],
                cancellationToken).ConfigureAwait(false);

            if (opened.IsFailed)
            {
                return opened.ToResult<Response>();
            }

            return Result.Ok(new Response(
                opened.Value.Succeeded ? null : "The pull request's process ended without finishing: " + (opened.Value.Problem ?? "it exited " + opened.Value.ExitCode.ToString(CultureInfo.InvariantCulture)),
                opened.Value.Said));
        }
    }
}
