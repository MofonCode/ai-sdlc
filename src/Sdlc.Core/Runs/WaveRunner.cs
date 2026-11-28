using FluentResults;

namespace Sdlc.Core.Runs;

/// <summary>Runs a wave in its own worktree, as <c>sdlc wave run</c> there would, for whatever started it (D-234).</summary>
/// <remarks>
/// A series starts waves through this and never runs a wave's logic itself: the wave gets a working copy of its own,
/// rooted at its worktree, and hands back its record as it would to a person.
/// </remarks>
public interface IWaveRunner
{
    /// <summary>Runs a wave in its worktree, and waits for it to close or stop.</summary>
    /// <param name="worktree">The wave's worktree, on <c>wave/&lt;id&gt;</c>.</param>
    /// <param name="command">What to run.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The wave as it ended, or why it could not run.</returns>
    Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken);
}

/// <summary>
/// What a host that gives no way to run a wave in its own worktree answers: a refusal, so a series asked of it says why
/// rather than running a wave against the wrong working copy. The binary gives one; a test gives its own.
/// </summary>
internal sealed class NoWaveRunner : IWaveRunner
{
    /// <inheritdoc />
    public Task<Result<RunWave.Response>> Run(string worktree, RunWave.Command command, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Fail<RunWave.Response>("This host has no way to run a wave in its own worktree, so a series cannot start one here. Run 'sdlc series run'."));
}
