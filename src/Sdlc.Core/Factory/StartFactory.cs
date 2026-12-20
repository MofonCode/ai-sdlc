using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Init;
using Sdlc.Core.Runs;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Factory;

/// <summary>
/// The one command that starts the factory on its platform: <c>sdlc factory run</c>, worked out from what the solution
/// records, so nobody has to remember the pipeline's name, its branch or its input (D-238).
/// </summary>
/// <remarks>
/// <para><strong>The binary decides the command; the platform's own CLI runs it</strong> (D-89): <c>gh workflow
/// run</c> on GitHub, <c>az pipelines run</c> on Azure DevOps, signed in as the person, never with a token the binary
/// holds. The command is printed before it runs, so what was started is on the screen.</para>
/// <para><strong>Starting it is still the decision to spend</strong> (D-143): this is a person's command, and the factory
/// never schedules itself. The time limit, the run's spend ceiling, is the person's to pick too, inside a range the
/// pipeline holds as well (D-241).</para>
/// </remarks>
public static class StartFactory
{
    /// <summary>The pipeline's name on Azure DevOps when nobody names another: what the setup guide asks it be called.</summary>
    public const string DefaultPipeline = "sdlc-factory";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddStartFactoryRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Query, Response>, Handler>();
    }

    /// <summary>Asks how the factory is started here.</summary>
    /// <param name="Buffer">The cycle buffer its series hands each wave, or null for the pipeline's own default.</param>
    /// <param name="Pipeline">The pipeline's name on Azure DevOps, or null for <see cref="DefaultPipeline"/>.</param>
    /// <param name="TimeLimit">The run's time limit in minutes, or null for the pipeline's own default.</param>
    /// <param name="Series">A paused series to continue, or null for the run to start one (D-252).</param>
    public sealed record Query(int? Buffer = null, string? Pipeline = null, int? TimeLimit = null, string? Series = null) : IRequest<Response>;

    /// <summary>The command that starts it.</summary>
    /// <param name="Platform">Where it runs.</param>
    /// <param name="Tool">The platform's CLI.</param>
    /// <param name="Arguments">Its arguments, one each.</param>
    public sealed record Response(Platform Platform, string Tool, IReadOnlyList<string> Arguments)
    {
        /// <summary>The command as a person would type it.</summary>
        public string Line => Tool + " " + string.Join(' ', Arguments.Select(argument => argument.Contains(' ', StringComparison.Ordinal) ? "\"" + argument + "\"" : argument));

        /// <summary>What a process starts: <see cref="Tool"/> found on the path, which on Windows is <c>az.cmd</c>.</summary>
        public string Executable => ToolPath.Resolve(Tool);
    }

    private sealed class Handler(SolutionRoot solution) : IRequestHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            Result<SolutionDocument> document = await SolutionDocument.ReadFile(root, cancellationToken).ConfigureAwait(false);

            if (document.IsFailed)
            {
                return document.ToResult<Response>();
            }

            if (document.Value.Platform == Platform.Local)
            {
                return Result.Fail<Response>("This solution is local: there is no platform to run a factory on. Give it a remote and re-run adoption with --platform first.");
            }

            string pipeline = Path.Combine(root, FactoryPipeline.PathOf(document.Value.Platform));

            if (!File.Exists(pipeline))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"There is no factory pipeline at {FactoryPipeline.PathOf(document.Value.Platform).Replace('\\', '/')}. Write it with 'sdlc factory', merge it, set it up as the guide says, then run this."));
            }

            if (request.Buffer is < 1)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"A wave has at least one cycle in progress at a time, and {request.Buffer} is not one. Leave --buffer out for {WaveRecord.DefaultBuffer}."));
            }

            if (request.TimeLimit is { } limit and (< FactoryPipeline.MinimumTimeLimit or > FactoryPipeline.MaximumTimeLimit))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"A run's time limit is its spend ceiling, {FactoryPipeline.MinimumTimeLimit} to {FactoryPipeline.MaximumTimeLimit} minutes, and {limit} is not inside it. Leave --timeout out for {FactoryPipeline.DefaultTimeLimit}."));
            }

            // A pipeline written before the time limit was a parameter takes no such input, and the platform would refuse it
            // with words about inputs. Only a limit asked for is passed, so leaving it out still starts an older pipeline.
            if (request.TimeLimit is not null
                && !(await File.ReadAllTextAsync(pipeline, cancellationToken).ConfigureAwait(false)).Contains(TimeLimitReference(document.Value.Platform), StringComparison.Ordinal))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The pipeline at {FactoryPipeline.PathOf(document.Value.Platform).Replace('\\', '/')} was written before a run's time limit could be picked. Write it again with 'sdlc factory' and merge it, as the upgrade pipeline does, or leave --timeout out for {FactoryPipeline.DefaultTimeLimit}."));
            }

            if (request.Series is { } named && !RunBranch.TryParse(RunBranch.SeriesPrefix + named, out _, out _))
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"A series is named by its id, as 20261215_2245_13, and '{named}' is not one."));
            }

            // Likewise a pipeline written before a run could continue a series (D-252).
            if (request.Series is not null
                && !(await File.ReadAllTextAsync(pipeline, cancellationToken).ConfigureAwait(false)).Contains(SeriesReference(document.Value.Platform), StringComparison.Ordinal))
            {
                return Result.Fail<Response>(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The pipeline at {FactoryPipeline.PathOf(document.Value.Platform).Replace('\\', '/')} was written before a run could continue a series. Write it again with 'sdlc factory' and merge it, as the upgrade pipeline does, or continue the series here with 'sdlc series run {request.Series}'."));
            }

            string integration = await SolutionDocument.IntegrationBranchOf(root, cancellationToken).ConfigureAwait(false);
            string buffer = (request.Buffer ?? WaveRecord.DefaultBuffer).ToString(CultureInfo.InvariantCulture);
            string? timeLimit = request.TimeLimit?.ToString(CultureInfo.InvariantCulture);

            return Result.Ok(document.Value.Platform == Platform.AzureDevOps
                ? new Response(Platform.AzureDevOps, "az", ["pipelines", "run", "--name", request.Pipeline ?? DefaultPipeline, "--branch", integration, "--parameters", "buffer=" + buffer, .. timeLimit is null ? (string[])[] : ["timeout=" + timeLimit], .. request.Series is null ? (string[])[] : ["series=" + request.Series]])
                : new Response(Platform.GitHub, "gh", ["workflow", "run", Path.GetFileName(FactoryPipeline.PathOf(Platform.GitHub)), "--ref", integration, "-f", "buffer=" + buffer, .. timeLimit is null ? (string[])[] : ["-f", "timeout=" + timeLimit], .. request.Series is null ? (string[])[] : ["-f", "series=" + request.Series]]));
        }

        private static string TimeLimitReference(Platform platform) => platform == Platform.AzureDevOps ? "parameters.timeout" : "inputs.timeout";

        private static string SeriesReference(Platform platform) => platform == Platform.AzureDevOps ? "parameters.series" : "inputs.series";
    }
}
