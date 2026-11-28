using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core;
using Sdlc.Core.Git;
using Sdlc.Core.Runs;

namespace Sdlc.Cli;

/// <summary>
/// The container and the paths one invocation needs.
/// </summary>
/// <remarks>
/// Every command needs the same three things — where the solution is, where the library is, and a
/// mediator to dispatch through — so they are resolved in one place. A command that built its own
/// would be free to resolve the solution root differently, and two commands disagreeing about which
/// solution they are governing is a defect with no obvious symptom.
/// <para>
/// Opened through <see cref="Run"/> rather than returned from a factory, so the container's lifetime
/// belongs to the call rather than to whoever remembers to dispose it.
/// </para>
/// </remarks>
internal sealed class Workspace
{
    private readonly ServiceProvider _provider;

    private Workspace(ServiceProvider provider, string solutionRoot)
    {
        _provider = provider;
        SolutionRoot = solutionRoot;
    }

    /// <summary>The root of the solution being governed.</summary>
    public string SolutionRoot { get; }

    /// <summary>
    /// Opens a workspace, runs <paramref name="body"/> in it, and closes it.
    /// </summary>
    /// <remarks>
    /// <strong>A missing constraint library is no longer a reason not to open.</strong> It was: this
    /// refused before the body ran whenever no <c>CONSTRAINTS.md</c> was beside the binary or above
    /// it, which is every global install -- so <c>gate</c>, <c>status</c>, <c>verify-chain</c> and
    /// both hook paths failed over a file none of them reads. The binary now carries the library
    /// (D-41) and the one thing left to refuse is an override naming a file that is not there.
    /// </remarks>
    /// <param name="line">The command line, read for <c>--solution</c>.</param>
    /// <param name="body">What to do with the workspace.</param>
    /// <returns>What <paramref name="body"/> returned, or a failing exit code when the override is wrong.</returns>
    public static async Task<int> Run(CommandLine line, Func<Workspace, Task<int>> body)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(body);

        string solutionRoot = line.TryOption("solution", out string? root)
            ? Path.GetFullPath(root)
            : Directory.GetCurrentDirectory();

        return await RunAt(solutionRoot, body).ConfigureAwait(false);
    }

    /// <summary>
    /// Opens a workspace on another working copy of the same repository -- a sandbox, a build's worktree -- runs
    /// <paramref name="body"/> in it, and closes it.
    /// </summary>
    /// <remarks>
    /// For the one command that moves between working copies on a person's behalf, <c>build</c> (D-184, D-187): the
    /// admission is composed in the sandbox the plan was approved in, and the report read in the worktree the build
    /// wrote. Each through its own container, so no request is ever answered about one copy from another's files.
    /// </remarks>
    /// <param name="solutionRoot">The working copy's root.</param>
    /// <param name="body">What to do with the workspace.</param>
    /// <returns>What <paramref name="body"/> returned, or a failing exit code when the library override is wrong.</returns>
    public static async Task<int> RunAt(string solutionRoot, Func<Workspace, Task<int>> body)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(solutionRoot);
        ArgumentNullException.ThrowIfNull(body);

        // Null is a result, not an absence: it means the copy the binary carries. Only a configured
        // override pointing at nothing fails, and it fails rather than quietly binding a different set
        // of rules than the person asked for.
        if (!Locate.Library(out string? libraryPath, out string? why))
        {
            await Console.Error.WriteLineAsync(why).ConfigureAwait(false);
            return ExitCode.Failed;
        }

        ServiceProvider provider = Services(libraryPath, solutionRoot);

        await using (provider.ConfigureAwait(false))
        {
            return await body(new Workspace(provider, solutionRoot)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// What git already knows, as the container composed it.
    /// </summary>
    /// <remarks>
    /// <strong>The one service reached directly rather than through a request, and it is here rather
    /// than in each command for the reason the whole class exists.</strong> Asking git for the
    /// configured user name is not an application operation -- it decides nothing and cannot fail
    /// into a refusal; it pre-fills who is approving, on a draft a person then edits.
    /// <para>
    /// It is deliberately not a second implementation. <c>Sdlc.Cli</c> carried its own
    /// <c>Git.UserName</c>, shelling out to <c>git config user.name</c> a second time, and the copy
    /// never received either fix the one in <see cref="Sdlc.Core.Git.GitRepository"/> did: it
    /// redirected standard error and never read it while blocking in <c>ReadToEnd</c> with the
    /// timeout checked afterwards, which is the deadlock that implementation documents, and it threw
    /// git's own reason away on a failure. Going through the container also means the suite can
    /// substitute a name, which is what <c>FakeRepository</c> was always for.
    /// </para>
    /// <para>
    /// Exposed as this one service rather than a general <c>Service&lt;T&gt;()</c>, which would let
    /// any command pull anything out of the container and make "dispatch a request" a convention
    /// rather than the shape.
    /// </para>
    /// </remarks>
    public IRepository Repository => _provider.GetRequiredService<IRepository>();

    /// <summary>Dispatches a request through the mediator.</summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <typeparam name="TResponse">What it produces.</typeparam>
    /// <param name="request">The request.</param>
    /// <returns>The handler's result.</returns>
    public Task<Result<TResponse>> Send<TRequest, TResponse>(TRequest request)
        where TRequest : IRequest<TResponse> =>
        _provider.GetRequiredService<Mediator>().Send<TRequest, TResponse>(request);

    /// <summary>The services a working copy is answered with, and how a wave started from it runs in a working copy of its own.</summary>
    /// <param name="libraryPath">The global constraints' override, or null for the copy the binary carries.</param>
    /// <param name="solutionRoot">The working copy's root.</param>
    /// <returns>The provider, which the caller disposes.</returns>
    private static ServiceProvider Services(string? libraryPath, string solutionRoot) =>
        new ServiceCollection()
            .AddSingleton<IWaveRunner>(new WaveInItsWorktree(libraryPath))
            .AddSdlc(libraryPath, solutionRoot)
            .BuildServiceProvider();

    // A series starts each wave through this (D-234): the wave is answered from its own worktree, never from the series'.
    private sealed class WaveInItsWorktree(string? libraryPath) : IWaveRunner
    {
        public async Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken)
        {
            ServiceProvider provider = Services(libraryPath, worktree);

            await using (provider.ConfigureAwait(false))
            {
                return await provider.GetRequiredService<Mediator>()
                    .Send<RunWave.Command, RunWave.Response>(command, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
