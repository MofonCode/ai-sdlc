using System.Text.Json;
using System.Text.Json.Serialization;
using FluentResults;
using Sdlc.Core.Cycles;
using Sdlc.Core.Series;

namespace Sdlc.Core.Runs;

/// <summary>
/// A cycle a wave left out rather than merge: its verification stayed blocked, its build did not finish, its merge
/// conflicted, or the suite failed on the merged result (D-235).
/// </summary>
/// <remarks>
/// Taken out, not abandoned: its branch is pushed with its plan, code and findings, a harvest still reads it, and a person
/// starts a wave from it later. The wave carries on without it.
/// </remarks>
/// <param name="Cycle">The cycle.</param>
/// <param name="Reason">How it stopped, in a sentence the binary writes: no verdict, a blocked one, a conflict, a red suite.</param>
/// <param name="Branch">The branch its work is on.</param>
/// <param name="Pushed">Whether that branch reached the remote.</param>
public sealed record TakenOut(string Cycle, string Reason, string Branch, bool Pushed)
{
    /// <summary>
    /// Why it could not pass, in the judge's line: what the build met, which <see cref="Reason"/> cannot say. Null when
    /// nothing judged it, or the judge wrote no note.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Why { get; init; }

    /// <summary>What a person must answer before a later run can carry it through, each a question; null when none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Questions { get; init; }

    /// <summary>What its build handed back at the end, cut to a few lines; null when it said nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Said { get; init; }
}

/// <summary>A blocker a wave found: work no cycle covered, written as a successor that blocks the cycle it held up (D-235).</summary>
/// <param name="Successor">The successor's slug.</param>
/// <param name="For">The cycle it blocks, parked on it.</param>
public sealed record Opened(string Successor, string For);

/// <summary>An item a wave tried to plan and could not, which waits for a person (D-235).</summary>
/// <param name="Item">The item, as its key: <c>successor:&lt;slug&gt;</c> or a cycle id.</param>
/// <param name="Reason">Why, as the planning process handed it back.</param>
public sealed record Stopped(string Item, string Reason);

/// <summary>What a wave took, decided by the wave from its pool (D-236).</summary>
public enum WaveKind
{
    /// <summary>A list a person handed it, planned with them.</summary>
    Given,

    /// <summary>Only the ready items something else in its pool waits on.</summary>
    Blocker,

    /// <summary>Everything ready, none of it waited on.</summary>
    Work,
}

/// <summary>
/// A wave's own record, <c>.sdlc/waves/&lt;id&gt;/wave.json</c>, written only by the binary: what it took and why,
/// its one setting, and how each item ended where git cannot say it (D-234, D-235, D-236).
/// </summary>
/// <remarks>
/// <para><strong>The same however the wave is run.</strong> A wave never knows whether a person or a series started
/// it, so its record is the whole of what it hands back: a person reads it through its report, and a series reads it to
/// decide what comes next.</para>
/// <para><strong>Git says the rest.</strong> An item is merged when its cycle's passing verdict is on the wave's branch,
/// in progress while its cycle branch exists unmerged, parked while its parked file is there. This records only what
/// git cannot show: what was taken out, released, stopped, and the blockers the wave opened.</para>
/// </remarks>
/// <param name="Id">The wave's id, shaped as a cycle id; its branch is <c>wave/&lt;id&gt;</c>.</param>
/// <param name="Buffer">The most cycles in progress at once, planning or building.</param>
/// <param name="Kind">What it took: a given list, blockers, or work.</param>
/// <param name="Items">What it took, in the order it carries them, frozen when it was taken.</param>
/// <param name="TakenOut">What it left out, in the order it did.</param>
/// <param name="Released">The items it never started because it closed on a new blocker, back to the pool.</param>
/// <param name="Opened">The blockers it found and wrote, each with the cycle it parked on it.</param>
/// <param name="Stopped">The items it could not plan, each waiting for a person.</param>
/// <param name="Closed">When it finished, or null while it is still running or stopped partway.</param>
public sealed record WaveRecord(
    string Id,
    int Buffer,
    WaveKind Kind,
    IReadOnlyList<SeriesItem> Items,
    IReadOnlyList<TakenOut> TakenOut,
    IReadOnlyList<string> Released,
    IReadOnlyList<Opened> Opened,
    IReadOnlyList<Stopped> Stopped,
    DateTimeOffset? Closed = null)
{
    /// <summary>The cycle buffer when nobody says (D-236).</summary>
    public const int DefaultBuffer = 2;

    /// <summary>
    /// The warnings and errors it met -- a usage limit waited out, a push that failed, a build refused a command -- or null
    /// when it met none (D-239). Kept here so a status and the pull request show them once the run's log is gone.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RunAlert>? Alerts { get; init; }

    /// <summary>
    /// When it paused at its run's time limit, everything it had pushed, or null while it is running, closed or stopped
    /// for another reason (D-252). Running it again clears it and takes up where it paused.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Paused { get; init; }

    /// <summary>The waves' folder's name, under <c>.sdlc/</c>.</summary>
    public const string DirectoryName = "waves";

    /// <summary>The record's file name, in the wave's folder.</summary>
    public const string FileName = "wave.json";

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>A wave that has taken nothing yet.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="buffer">Its cycle buffer.</param>
    /// <returns>The record.</returns>
    public static WaveRecord Start(string id, int buffer = DefaultBuffer) =>
        new(id, Math.Max(1, buffer), WaveKind.Work, [], [], [], [], []);

    /// <summary>A wave's folder, relative to the root.</summary>
    /// <param name="id">The wave's id.</param>
    /// <returns>The path, with forward slashes.</returns>
    public static string RelativeDirectory(string id) => Cycle.SdlcDirectoryName + "/" + DirectoryName + "/" + id;

    /// <summary>Where a wave's record lives.</summary>
    /// <param name="solutionRoot">The working copy.</param>
    /// <param name="id">The wave's id.</param>
    /// <returns>The full path.</returns>
    public static string PathIn(string solutionRoot, string id) =>
        Path.Combine(solutionRoot, Cycle.SdlcDirectoryName, DirectoryName, id, FileName);

    /// <summary>Reads a wave's record, when it has one.</summary>
    /// <param name="solutionRoot">The working copy.</param>
    /// <param name="id">The wave's id.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The record, null when it has none yet, or why what is there cannot be read.</returns>
    public static async Task<Result<WaveRecord?>> Read(string solutionRoot, string id, CancellationToken cancellationToken)
    {
        string path = PathIn(solutionRoot, id);

        return File.Exists(path)
            ? Parse(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false), path).Map<WaveRecord?>(record => record)
            : Result.Ok<WaveRecord?>(null);
    }

    /// <summary>Every wave record a working copy carries, in id order: what waves before this one opened and took out.</summary>
    /// <param name="solutionRoot">The working copy.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The records that read; one that does not is left out.</returns>
    public static async Task<IReadOnlyList<WaveRecord>> All(string solutionRoot, CancellationToken cancellationToken)
    {
        string folder = Path.Combine(solutionRoot, Cycle.SdlcDirectoryName, DirectoryName);
        List<WaveRecord> records = [];

        if (!Directory.Exists(folder))
        {
            return records;
        }

        foreach (string directory in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
        {
            string path = Path.Combine(directory, FileName);

            if (File.Exists(path) && Parse(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false), path) is { IsSuccess: true } read)
            {
                records.Add(read.Value);
            }
        }

        return records;
    }

    /// <summary>Reads a record's text.</summary>
    /// <param name="json">The text.</param>
    /// <param name="source">Where it came from, for the refusal.</param>
    /// <returns>The record, or why it cannot be read.</returns>
    public static Result<WaveRecord> Parse(string json, string source)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            WaveRecord? read = JsonSerializer.Deserialize<WaveRecord>(json, _options);

            return read is null || string.IsNullOrWhiteSpace(read.Id)
                ? Result.Fail<WaveRecord>(source + ": the wave record names no wave.")
                : Result.Ok(read with
                {
                    Buffer = read.Buffer < 1 ? DefaultBuffer : read.Buffer,
                    Items = read.Items ?? [],
                    TakenOut = read.TakenOut ?? [],
                    Released = read.Released ?? [],
                    Opened = read.Opened ?? [],
                    Stopped = read.Stopped ?? [],
                });
        }
        catch (JsonException error)
        {
            return Result.Fail<WaveRecord>(source + ": the wave record does not parse: " + error.Message);
        }
    }

    /// <summary>Writes the record into its folder.</summary>
    /// <param name="solutionRoot">The working copy.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>A task.</returns>
    public async Task Write(string solutionRoot, CancellationToken cancellationToken)
    {
        string path = PathIn(solutionRoot, Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(this, _options) + "\n", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The record with one more warning or error.</summary>
    /// <param name="alert">What happened.</param>
    /// <returns>The new record.</returns>
    public WaveRecord WithAlert(RunAlert alert) => this with { Alerts = [.. Alerts ?? [], alert] };

    /// <summary>What the wave took out of a cycle, when it did.</summary>
    /// <param name="cycle">The cycle's id.</param>
    /// <returns>The record of it, or null.</returns>
    public TakenOut? TakenOutOf(string? cycle) =>
        cycle is null ? null : TakenOut.LastOrDefault(taken => string.Equals(taken.Cycle, cycle, StringComparison.Ordinal));

    /// <summary>The key an item goes by: <c>successor:&lt;slug&gt;</c> for a successor, the cycle id otherwise.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(SeriesItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return SeriesRecord.KeyOf(item.Kind, item.Ref);
    }

    /// <summary>
    /// What the wave did, in a few words a series or a person reads: how many merged, parked, taken out, released and
    /// stopped. A wave that did none of these made no progress.
    /// </summary>
    /// <param name="merged">How many of its items merged, which only its branch can say.</param>
    /// <param name="parked">How many it parked.</param>
    /// <returns>True when it merged something or settled why something cannot go on.</returns>
    public bool MadeProgress(int merged, int parked) =>
        merged > 0 || parked > 0 || TakenOut.Count > 0 || Stopped.Count > 0 || Opened.Count > 0;
}
