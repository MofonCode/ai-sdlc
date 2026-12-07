using System.Globalization;
using System.Text.RegularExpressions;

namespace Sdlc.Core;

/// <summary>What kind of trouble the host was in, rather than the work (D-239).</summary>
public enum HostTroubleKind
{
    /// <summary>A usage limit: waited out, then the step runs again.</summary>
    Limit,

    /// <summary>The service failed or could not be reached, or the process ended having done nothing: retried after a short wait.</summary>
    Unavailable,

    /// <summary>Nothing a wait mends -- signed out, no credit, no host to start: the run stops partway for a person.</summary>
    NeedsPerson,
}

/// <summary>
/// A process that ended because its host would not do the work -- a usage limit, a failed service, a sign-in -- told apart
/// from one that did the work and failed at it (D-239).
/// </summary>
/// <remarks>
/// <para><strong>Why it matters.</strong> A real series' processes all began exiting 1 at once when a usage limit was
/// reached. Each was recorded as an item that could not be planned, the series counted that as settling something, and it
/// started a wave a minute for two and a half hours with nothing to show. Host trouble is not a verdict on the item: the
/// step runs again once the host is back, and the person is told what happened.</para>
/// <para><strong>Read from what the host said.</strong> Claude Code's own message -- its JSON answer's result, or its
/// error output -- names a limit and often when it resets. A process that exited failing having committed nothing is
/// host trouble too, whatever it said: the step never got as far as the work.</para>
/// <para><strong>Strict about long text.</strong> A hand-back that discusses a rate limit -- a cycle about retries -- is
/// not a limit. The patterns are the host's own phrasings, and a long answer is matched only when the process did
/// nothing.</para>
/// </remarks>
/// <param name="Kind">What kind.</param>
/// <param name="Message">What the host said, or what was seen when it said nothing.</param>
/// <param name="Resets">When a limit resets, where the host said; null otherwise.</param>
public sealed partial record HostTrouble(HostTroubleKind Kind, string Message, DateTimeOffset? Resets)
{
    // A host's own message is a line or two; a hand-back longer than this is the work's, not the host's.
    private const int LongestHostMessage = 600;

    /// <summary>Whether a process's ending was its host's trouble, and which.</summary>
    /// <param name="exit">How it ended.</param>
    /// <param name="didNothing">Whether it committed nothing, so it never got as far as the work.</param>
    /// <param name="now">The time now, against which a reset given as a time of day is the next one.</param>
    /// <returns>The trouble, or null when the process ended on the work's account -- or succeeded.</returns>
    public static HostTrouble? Of(AgentExit exit, bool didNothing, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(exit);

        if (exit.NeverStarted)
        {
            return new HostTrouble(HostTroubleKind.NeedsPerson, exit.Problem ?? "claude could not be started.", null);
        }

        // A clean exit, a time limit and a stop asked for are each the run's own business, never the host's.
        if (exit.ExitCode == 0 || exit.TimedOut || exit.ExitCode == -1)
        {
            return null;
        }

        string text = string.Join(" ", new[] { exit.Said, exit.Problem }.OfType<string>().Select(part => part.Trim()).Where(part => part.Length > 0));
        bool hostSized = text.Length <= LongestHostMessage || didNothing;

        if (hostSized && SignedOut().IsMatch(text))
        {
            return new HostTrouble(HostTroubleKind.NeedsPerson, text, null);
        }

        if (hostSized && Limit().IsMatch(text))
        {
            return new HostTrouble(HostTroubleKind.Limit, text, ResetOf(text, now));
        }

        if (hostSized && Failed().IsMatch(text))
        {
            return new HostTrouble(HostTroubleKind.Unavailable, text, null);
        }

        return didNothing
            ? new HostTrouble(
                HostTroubleKind.Unavailable,
                text.Length > 0 ? text : string.Create(CultureInfo.InvariantCulture, $"claude exited {exit.ExitCode} having done nothing and said nothing."),
                null)
            : null;
    }

    /// <summary>When a limit resets, from the host's message.</summary>
    /// <param name="text">What it said.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The reset, or null when the message gives none that reads.</returns>
    /// <remarks>
    /// Two shapes: the older <c>usage limit reached|&lt;unix seconds&gt;</c>, and <c>resets 3am (America/New_York)</c>,
    /// a time of day in a zone, which is the next such time after now. A zone this machine does not know is read as its
    /// own.
    /// </remarks>
    public static DateTimeOffset? ResetOf(string text, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Epoch().Match(text) is { Success: true } epoch && long.TryParse(epoch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        if (TimeOfDay().Match(text) is not { Success: true } time)
        {
            return null;
        }

        int hour = int.Parse(time.Groups["hour"].Value, CultureInfo.InvariantCulture) % 12;
        int minute = time.Groups["minute"].Success ? int.Parse(time.Groups["minute"].Value, CultureInfo.InvariantCulture) : 0;
        hour += string.Equals(time.Groups["half"].Value, "pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0;

        if (minute > 59)
        {
            return null;
        }

        TimeZoneInfo zone = time.Groups["zone"].Success && TimeZoneInfo.TryFindSystemTimeZoneById(time.Groups["zone"].Value.Trim(), out TimeZoneInfo? named)
            ? named
            : TimeZoneInfo.Local;
        DateTime there = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        DateTime candidate = there.Date.AddHours(hour).AddMinutes(minute);

        if (candidate <= there)
        {
            candidate = candidate.AddDays(1);
        }

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(candidate, DateTimeKind.Unspecified), zone), TimeSpan.Zero);
    }

    [GeneratedRegex(@"invalid api key|please run /login|oauth token (?:has )?expired|authentication_error|credit balance is too low|not logged in", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SignedOut();

    // "You've hit your limit", "your session limit", "your weekly Opus limit": any few words before limit, either apostrophe.
    [GeneratedRegex(@"usage limit reached|you(?:'|’)ve hit your (?:[\w-]+ ){0,3}limit|you have hit your (?:[\w-]+ ){0,3}limit|\b(?:5-hour|weekly|session|usage|opus|sonnet) limit reached|limit (?:will )?resets?\b|rate_limit_error|API Error: 429", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Limit();

    [GeneratedRegex(@"API Error: (?:5\d\d|overloaded|Request timed out|Connection error)|overloaded_error|api_error|ECONNRESET|ETIMEDOUT|fetch failed", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Failed();

    [GeneratedRegex(@"limit reached\|(\d{9,11})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Epoch();

    [GeneratedRegex(@"resets?\s+(?:at\s+)?(?<hour>1[0-2]|0?[1-9])(?::(?<minute>\d{2}))?\s*(?<half>am|pm)(?:\s*\((?<zone>[^)]+)\))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfDay();
}
