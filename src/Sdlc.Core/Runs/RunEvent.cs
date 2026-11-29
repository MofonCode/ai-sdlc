namespace Sdlc.Core.Runs;

/// <summary>How much a run's event asks of the person reading it (D-239).</summary>
public enum RunEventLevel
{
    /// <summary>Where the run has got to: a wave started, a round written, a cycle merged.</summary>
    Info,

    /// <summary>Something went wrong that the run carried on past: a command refused, an item stopped, a push that failed.</summary>
    Warning,

    /// <summary>Something that stopped the run, or holds it: a usage limit, a host that will not start, a wave stopped partway.</summary>
    Error,
}

/// <summary>One thing a run reports as it happens, for whoever is waiting on it (D-239).</summary>
/// <param name="Level">How much it asks of them.</param>
/// <param name="Message">What happened, in a sentence a person reads without the record open.</param>
public sealed record RunEvent(RunEventLevel Level, string Message);

/// <summary>
/// A warning or an error a run recorded, kept in its record so a status and its pull request show it after the run's
/// log is gone (D-239).
/// </summary>
/// <param name="At">When it happened.</param>
/// <param name="Level">Warning or error.</param>
/// <param name="Message">What happened.</param>
public sealed record RunAlert(DateTimeOffset At, RunEventLevel Level, string Message);

/// <summary>Reports a run's events at each level, to whoever is listening -- or to nobody.</summary>
public static class RunEvents
{
    /// <summary>Reports where the run has got to.</summary>
    /// <param name="progress">Who is listening, or null.</param>
    /// <param name="message">What happened.</param>
    public static void Info(this IProgress<RunEvent>? progress, string message) => progress?.Report(new RunEvent(RunEventLevel.Info, message));

    /// <summary>Reports something that went wrong and that the run carried on past.</summary>
    /// <param name="progress">Who is listening, or null.</param>
    /// <param name="message">What happened.</param>
    public static void Warning(this IProgress<RunEvent>? progress, string message) => progress?.Report(new RunEvent(RunEventLevel.Warning, message));

    /// <summary>Reports something that stopped the run or holds it.</summary>
    /// <param name="progress">Who is listening, or null.</param>
    /// <param name="message">What happened.</param>
    public static void Error(this IProgress<RunEvent>? progress, string message) => progress?.Report(new RunEvent(RunEventLevel.Error, message));
}
