using System.Collections.Concurrent;
using System.Globalization;

namespace Sdlc.Core.Runs;

/// <summary>
/// Watches a wave's running steps and says what each has done as it lands, and that the wave is alive while nothing has
/// (D-239).
/// </summary>
/// <remarks>
/// <para><strong>Read from the commits each step already makes.</strong> A planning process commits each document and
/// each round as it writes it -- <c>spec round 2</c>, <c>plan round 3, clean</c> -- and a build commits as it goes, each on
/// a branch of its own. The watch reads those branches every half minute and reports each new commit, so a person sees
/// documents written and rounds passing without the binary knowing anything about the stages.</para>
/// <para><strong>A heartbeat when nothing lands.</strong> Every ten minutes it names what is running, for how long, and
/// the last thing each did -- or what the wave is waiting on. A series branch moves only when a wave merges, and a person
/// who read only that once took a working wave for a hung one.</para>
/// <para><strong>It only reads.</strong> It never writes a branch or a record, so it runs beside the driver without a
/// lock, and stopping it loses nothing.</para>
/// </remarks>
internal sealed class WaveWatch : IAsyncDisposable
{
    private static readonly TimeSpan _poll = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _heartbeat = TimeSpan.FromMinutes(10);

    private readonly string _root;
    private readonly IProgress<RunEvent>? _progress;
    private readonly TimeProvider _clock;
    private readonly ConcurrentDictionary<string, Watched> _steps = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private volatile WaitNote? _waiting;

    /// <summary>Starts watching.</summary>
    /// <param name="root">The wave's working copy, whose repository holds every step's branch.</param>
    /// <param name="progress">Who hears it.</param>
    /// <param name="clock">What says how long a step has run.</param>
    public WaveWatch(string root, IProgress<RunEvent>? progress, TimeProvider clock)
    {
        _root = root;
        _progress = progress;
        _clock = clock;
        _loop = progress is null ? Task.CompletedTask : Task.Run(Loop);
    }

    /// <summary>Starts watching one step's branch.</summary>
    /// <param name="key">The step, as the driver keys it.</param>
    /// <param name="label">What a person calls it: <c>planning successor:x</c>, <c>building cycle y</c>.</param>
    /// <param name="branch">The branch it commits to.</param>
    /// <param name="from">The commit to read from: what it already had, so only what it does now is told.</param>
    public void Add(string key, string label, string branch, string? from) =>
        _steps[key] = new Watched(label, branch, from, _clock.GetUtcNow());

    /// <summary>Stops watching one step.</summary>
    /// <param name="key">The step.</param>
    public void Remove(string key) => _steps.TryRemove(key, out _);

    /// <summary>Says the wave is waiting -- on a usage limit -- until a time, or is no longer.</summary>
    /// <param name="until">Until when, or null when it is not waiting.</param>
    /// <param name="what">What it waits on.</param>
    public void Waiting(DateTimeOffset? until, string? what) =>
        _waiting = until is { } at ? new WaitNote(at, what ?? "the host") : null;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);

        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopping it is how it ends.
        }

        _stop.Dispose();
    }

    private async Task Loop()
    {
        DateTimeOffset beat = _clock.GetUtcNow();

        while (!_stop.IsCancellationRequested)
        {
            await Task.Delay(_poll, _stop.Token).ConfigureAwait(false);

            foreach ((string key, Watched step) in _steps)
            {
                string? last = await Read(key, step).ConfigureAwait(false);

                if (last is not null)
                {
                    beat = _clock.GetUtcNow();
                }
            }

            if (_clock.GetUtcNow() - beat >= _heartbeat)
            {
                beat = _clock.GetUtcNow();
                _progress.Info(Heartbeat(beat));
            }
        }
    }

    /// <summary>Reports each commit a step made since it was last read, and keeps where it got to.</summary>
    private async Task<string?> Read(string key, Watched step)
    {
        (int found, string head) = await LongProcess.Git(_root, _stop.Token, "rev-parse", "--verify", "--quiet", step.Branch).ConfigureAwait(false);

        if (found != 0 || head.Trim().Length == 0 || string.Equals(head.Trim(), step.From, StringComparison.Ordinal))
        {
            return null;
        }

        string? last = null;

        if (step.From is { } from)
        {
            (int listed, string subjects) = await LongProcess.Git(_root, _stop.Token, "log", "--reverse", "--no-merges", "--format=%s", from + ".." + head.Trim()).ConfigureAwait(false);

            if (listed == 0)
            {
                foreach (string subject in subjects.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    _progress.Info(step.Label + ": " + subject);
                    last = subject;
                }
            }
        }

        _steps.TryUpdate(key, step with { From = head.Trim(), Last = last ?? step.Last }, step);
        return last;
    }

    private string Heartbeat(DateTimeOffset now)
    {
        List<string> running =
        [
            .. _steps.Values
                .OrderBy(step => step.Since)
                .Select(step => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{step.Label} ({(int)(now - step.Since).TotalMinutes} min{(step.Last is { } last ? ", last: " + last : string.Empty)})")),
        ];

        string waiting = _waiting is { } wait && wait.Until > now
            ? string.Create(CultureInfo.InvariantCulture, $" Waiting until {wait.Until:HH:mm} UTC for {wait.For}.")
            : string.Empty;

        return running.Count > 0
            ? "Still working: " + string.Join("; ", running) + "." + waiting
            : "Nothing running." + waiting;
    }

    private sealed record WaitNote(DateTimeOffset Until, string For);

    private sealed record Watched(string Label, string Branch, string? From, DateTimeOffset Since, string? Last = null);
}
