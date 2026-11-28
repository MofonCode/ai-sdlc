using Sdlc.Core.Series;

namespace Sdlc.Tests;

/// <summary>A series' record as a test needs it: a wave that carried the given items, as a series records one once it merged.</summary>
internal static class SeriesRecords
{
    /// <summary>The record with a wave that carried these items, not yet merged.</summary>
    /// <param name="record">The record.</param>
    /// <param name="started">When the wave started.</param>
    /// <param name="items">What it carried.</param>
    /// <returns>The new record.</returns>
    public static SeriesRecord Carrying(this SeriesRecord record, DateTimeOffset started, IReadOnlyList<SeriesItem> items) =>
        record with { Waves = [.. record.Waves, new SeriesWave(record.Waves.Count + 1, started, items)] };

    /// <summary>The record with its last wave merged, keeping what it carried.</summary>
    /// <param name="record">The record.</param>
    /// <param name="done">When.</param>
    /// <returns>The new record.</returns>
    public static SeriesRecord Merged(this SeriesRecord record, DateTimeOffset done) =>
        record.WithWaveDone(done, record.Waves[^1].Items);
}
