using System.Globalization;
using System.Text;
using Sdlc.Core.Series;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Runs;

/// <summary>
/// A wave as a person reads it: what it took, where each item stands, and what it found, took out, released or could not
/// plan. The same however the wave was run (D-234).
/// </summary>
public static class WaveReport
{
    /// <summary>The wave, from its record and its branch.</summary>
    /// <param name="record">Its record.</param>
    /// <param name="root">Its working copy.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The text, ending in a newline.</returns>
    public static async Task<string> Render(WaveRecord record, string root, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);

        Dictionary<string, IReadOnlyList<Cycles.CycleId>> started = await ReadSuccessors.Starts(root, cancellationToken).ConfigureAwait(false);
        StringBuilder text = new();
        string kind = record.Kind switch
        {
            WaveKind.Blocker => "a blocker wave: only what something else waits on",
            WaveKind.Given => "a planned wave: the cycles a person planned for it",
            _ => "a work wave: everything ready, nothing waiting on it",
        };

        text.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Wave {record.Id}, {kind}; at most {record.Buffer} cycle{(record.Buffer == 1 ? string.Empty : "s")} in progress at once; {(record.Closed is { } at ? $"closed {at:yyyy-MM-dd HH:mm} UTC" : "running, or stopped partway")}."));
        text.Append(Attention(record.Alerts));

        if (record.Items.Count == 0)
        {
            text.AppendLine("It took nothing: nothing in its pool was ready.");
            return text.ToString();
        }

        text.AppendLine();

        foreach (SeriesItem item in record.Items)
        {
            SeriesItem resolved = item.Cycle is null && item.Kind == SeriesItemKind.Successor && started.TryGetValue(item.Ref, out IReadOnlyList<Cycles.CycleId>? cycles) && cycles.Count > 0
                ? item with { Cycle = cycles.Order().Last().ToString() }
                : item;
            string cycle = resolved.Cycle is { } id && resolved.Kind == SeriesItemKind.Successor ? ", cycle " + id : string.Empty;
            text.AppendLine("  " + SeriesScope.Named(resolved.Kind, resolved.Ref) + cycle + " -- " + RunWave.StateOf(record, resolved, root));
        }

        foreach (Opened blocker in record.Opened)
        {
            text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Found a blocker: successor:{blocker.Successor}, which {blocker.For} is parked on; a wave of its own takes it first (D-235)."));
        }

        foreach (TakenOut cycle in record.TakenOut)
        {
            text.Append(TakenOutLines(cycle, "Taken out: "));
        }

        foreach (Stopped stopped in record.Stopped)
        {
            text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Needs a person: {stopped.Item} -- {stopped.Reason}"));
        }

        if (record.Released.Count > 0)
        {
            text.AppendLine("Released, never started, for a later wave: " + string.Join(", ", record.Released) + ".");
        }

        return text.ToString();
    }

    /// <summary>
    /// A take-out as a status shows it: how it stopped and its branch, then why and what a person must answer, when the
    /// judge noted them (D-249).
    /// </summary>
    /// <param name="cycle">The take-out.</param>
    /// <param name="lead">What its first line starts with; the lines after it are indented past where the lead starts.</param>
    /// <returns>The lines, each ending in a newline.</returns>
    public static string TakenOutLines(TakenOut cycle, string lead)
    {
        ArgumentNullException.ThrowIfNull(cycle);
        ArgumentNullException.ThrowIfNull(lead);

        StringBuilder text = new();
        string under = new string(' ', lead.Length - lead.TrimStart().Length) + "  ";
        text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{lead}{cycle.Cycle} -- {cycle.Reason} Branch: {cycle.Branch}{(cycle.Pushed ? ", pushed" : ", on this machine only")}."));

        if (cycle.Why is { } why)
        {
            text.AppendLine(under + "Why: " + why);
        }

        foreach (string question in cycle.Questions ?? [])
        {
            text.AppendLine(under + "A person answers: " + question);
        }

        return text.ToString();
    }

    /// <summary>
    /// The warnings and errors a run met, first and marked, so nobody reads a run's report without seeing what went wrong
    /// in it (D-239).
    /// </summary>
    /// <param name="alerts">What it met, oldest first, or null.</param>
    /// <param name="indent">What each line starts with.</param>
    /// <returns>The lines, each ending in a newline; nothing when it met none.</returns>
    public static string Attention(IEnumerable<RunAlert>? alerts, string indent = "")
    {
        List<RunAlert> met = [.. alerts ?? []];

        if (met.Count == 0)
        {
            return string.Empty;
        }

        StringBuilder text = new();
        text.AppendLine(indent + "Needs attention:");

        foreach (RunAlert alert in met)
        {
            text.AppendLine(Line(alert, indent + "  "));
        }

        return text.ToString();
    }

    /// <summary>One warning or error as a line reads.</summary>
    /// <param name="alert">It.</param>
    /// <param name="indent">What the line starts with.</param>
    /// <returns>The line, without a newline.</returns>
    public static string Line(RunAlert alert, string indent = "")
    {
        ArgumentNullException.ThrowIfNull(alert);

        return string.Create(CultureInfo.InvariantCulture, $"{indent}{(alert.Level == RunEventLevel.Error ? "ERROR" : "WARNING")} {alert.At:yyyy-MM-dd HH:mm} UTC: {alert.Message}");
    }
}
