namespace Sdlc.Core.Runs;

/// <summary>
/// When a run with a time limit stops starting work, and when it stops what is running, before whatever holds the
/// limit ends it outright (D-252).
/// </summary>
/// <remarks>
/// <para><strong>Two fixed margins before the limit.</strong> A pipeline's job ends at its timeout with no warning and
/// nothing after it runs, so a run that waited for the limit would lose its open wave's record and every branch not yet
/// pushed. Forty-five minutes before it, nothing new starts: a build takes most of an hour, and one started later would
/// only be stopped. What is running then finishes if it can, until ten minutes before the limit, when it is stopped and
/// its branch pushed -- a run loses at most the step in hand (D-233) -- leaving the time to push the wave and the series.</para>
/// <para><strong>The margins are not a setting.</strong> Nobody has asked to tune them, and a run that is paused early
/// loses nothing: it is continued.</para>
/// </remarks>
public static class RunDeadline
{
    /// <summary>How long before the limit nothing new starts.</summary>
    public static readonly TimeSpan StopStartingBefore = TimeSpan.FromMinutes(45);

    /// <summary>How long before the limit what is still running is stopped and pushed.</summary>
    public static readonly TimeSpan StopAllBefore = TimeSpan.FromMinutes(10);

    /// <summary>When nothing new starts.</summary>
    /// <param name="until">The run's limit.</param>
    /// <returns>The time.</returns>
    public static DateTimeOffset StopStarting(DateTimeOffset until) => until - StopStartingBefore;

    /// <summary>When what is running is stopped.</summary>
    /// <param name="until">The run's limit.</param>
    /// <returns>The time.</returns>
    public static DateTimeOffset StopAll(DateTimeOffset until) => until - StopAllBefore;
}
