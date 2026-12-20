using System.Text.Json;
using System.Text.Json.Serialization;
using FluentResults;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Series;

/// <summary>What started one item of a series' wave.</summary>
public enum SeriesItemKind
{
    /// <summary>A successor that was ready against the series branch: its intent is suggested and accepted unasked.</summary>
    Successor,

    /// <summary>A parked cycle whose predecessors passed on the series branch, taken back.</summary>
    Parked,

    /// <summary>A cycle a person approved and nothing has built, under <c>approval: required</c>.</summary>
    Approved,

    /// <summary>
    /// A cycle planned on the branch that no wave merged -- left planned, or taken out -- carried into a wave unasked, under
    /// <c>approval: none</c>: a series' own (D-247), or one an earlier run left out and is ready again (D-250).
    /// </summary>
    Planned,

    /// <summary>
    /// A cycle a run left out that a person steered since, on its plan branch: the wave takes its documents from there and
    /// reads them again before it builds, under <c>approval: none</c> (D-250).
    /// </summary>
    Steered,
}

/// <summary>One thing a wave took, and the cycle it became once there was one.</summary>
/// <param name="Kind">What started it.</param>
/// <param name="Ref">A successor's slug, or the cycle id of a parked or approved cycle.</param>
/// <param name="Cycle">The cycle it is, once known: a successor's is resolved when its intent records it as the lead.</param>
public sealed record SeriesItem(SeriesItemKind Kind, string Ref, string? Cycle);

/// <summary>One wave of a series: the wave it started, and what that wave carried once it finished.</summary>
/// <param name="Number">Its number, from one.</param>
/// <param name="Started">When it was started.</param>
/// <param name="Items">
/// What the wave carried, each with its cycle, copied from the wave's own record once it finished: the series' summary of
/// it, and what says which cycles the series ran. Empty while the wave runs.
/// </param>
/// <param name="Done">When it finished and was merged into the series, or null while it runs or stopped partway.</param>
/// <param name="Wave">The wave's id; its branch is <c>wave/&lt;id&gt;</c> and its record <c>.sdlc/waves/&lt;id&gt;/wave.json</c>. Null for a wave a series recorded before waves had records of their own.</param>
public sealed record SeriesWave(int Number, DateTimeOffset Started, IReadOnlyList<SeriesItem> Items, DateTimeOffset? Done = null, string? Wave = null);

/// <summary>One item on a series' list: what it may take, frozen when it starts (D-231).</summary>
/// <param name="Kind">What starts it.</param>
/// <param name="Ref">A successor's slug, or the cycle id of a parked or approved cycle.</param>
/// <param name="Wave">The wave it was forecast to be taken in when the series started: a forecast, never a promise.</param>
public sealed record SeriesScopeItem(SeriesItemKind Kind, string Ref, int Wave);

/// <summary>
/// A series' own record, <c>.sdlc/series/&lt;id&gt;/series.json</c>: the approval setting it started under, its list,
/// its cycle buffer, and each wave it started (D-234).
/// </summary>
/// <remarks>
/// <para><strong>Written only by the binary</strong>, committed on the series branch, so it reaches the integration
/// branch with the cycles it ran. It is a grouping, never a merged record: each cycle keeps its own folder, rounds,
/// verification and commits, and each wave its own record.</para>
/// <para><strong>A series orchestrates waves, never cycles.</strong> It starts each wave and hands it the list as its
/// pool; the wave chooses from it. When the wave finishes, the series merges it, tests the result, and copies what it
/// carried into its entry here, so membership lives in this one file.</para>
/// <para><strong>One abandonment covers every cycle that exists only in the series.</strong> A person who rejects the
/// series writes <c>abandoned.md</c> beside this file, and each cycle the record lists that the series opened reads as
/// abandoned, so a harvest can still learn from what was rejected. A cycle the series took from the integration branch
/// -- an approved or parked cycle opened before it started -- is not the series' to abandon: it stays as it stands
/// there, to be built again (D-208). A working copy tells the two apart by <see cref="Covers"/>, a cycle opened before
/// the series started; where git is asked, a cycle whose folder is on the integration branch is left out too.</para>
/// </remarks>
/// <param name="Id">The series' id, shaped as a cycle id.</param>
/// <param name="Started">When it started.</param>
/// <param name="Approval">The approval setting <c>solution.md</c> declared when it started.</param>
/// <param name="Waves">Each wave started, in order.</param>
/// <param name="Scope">
/// Its list: everything it may take, frozen when it starts (D-231), handed to each wave as its pool. A blocker a wave
/// writes joins it, because a cycle on it waits on that blocker. Null before the list was frozen.
/// </param>
/// <param name="Buffer">The cycle buffer it hands each wave (D-236).</param>
/// <param name="Stopped">Why it stopped before its pull request, or null.</param>
public sealed record SeriesRecord(string Id, DateTimeOffset Started, ApprovalRequirement Approval, IReadOnlyList<SeriesWave> Waves, IReadOnlyList<SeriesScopeItem>? Scope = null, int Buffer = Runs.WaveRecord.DefaultBuffer, string? Stopped = null)
{
    /// <summary>The directory every series' folder is in, inside the framework's.</summary>
    public const string DirectoryName = "series";

    /// <summary>The record's file name, in the series' folder.</summary>
    public const string FileName = "series.json";

    /// <summary>The file a person places to reject the series, in its folder.</summary>
    public const string AbandonedFileName = "abandoned.md";

    /// <summary>
    /// The warnings and errors the series met itself, between its waves -- a push that failed, a wave that could not
    /// start -- or null when it met none (D-239). Each wave keeps its own in its record.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Runs.RunAlert>? Alerts { get; init; }

    /// <summary>
    /// When it paused at its run's time limit, its open wave and branches pushed, or null while it runs or once it is
    /// finished (D-252). A paused series is open: it is continued with <c>sdlc series run</c> or cut short with
    /// <c>sdlc series finish</c>, and no other series starts while it stands.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Paused { get; init; }

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>A series' folder, relative to the root with forward slashes.</summary>
    /// <param name="id">The series.</param>
    /// <returns>The path.</returns>
    public static string RelativeDirectory(string id) => Cycle.SdlcDirectoryName + "/" + DirectoryName + "/" + id;

    /// <summary>Where a series' record lives.</summary>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="id">The series.</param>
    /// <returns>The path.</returns>
    public static string PathIn(string solutionRoot, string id) =>
        Path.Combine(solutionRoot, Cycle.SdlcDirectoryName, DirectoryName, id, FileName);

    /// <summary>Where a series' abandonment lives.</summary>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="id">The series.</param>
    /// <returns>The path.</returns>
    public static string AbandonedPathIn(string solutionRoot, string id) =>
        Path.Combine(solutionRoot, Cycle.SdlcDirectoryName, DirectoryName, id, AbandonedFileName);

    /// <summary>A series that has started no wave yet.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="started">When it started.</param>
    /// <param name="approval">The approval setting it starts under.</param>
    /// <param name="buffer">The cycle buffer it hands each wave.</param>
    /// <returns>The record.</returns>
    public static SeriesRecord Start(string id, DateTimeOffset started, ApprovalRequirement approval, int buffer = Runs.WaveRecord.DefaultBuffer) =>
        new(id, started, approval, [], Buffer: Math.Max(1, buffer));

    /// <summary>Reads a record's text.</summary>
    /// <param name="json">The text.</param>
    /// <param name="source">What to call it in an error.</param>
    /// <returns>The record, or why it cannot be read.</returns>
    public static Result<SeriesRecord> Parse(string json, string source)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            SeriesRecord? read = JsonSerializer.Deserialize<SeriesRecord>(json, _options);

            if (read is null || string.IsNullOrWhiteSpace(read.Id))
            {
                return Result.Fail<SeriesRecord>(source + ": the series record names no series.");
            }

            // An absent list is an empty one, and an absent buffer the default, so a record written before a key existed
            // still reads; keys an older release wrote are left unread.
            return Result.Ok(read with
            {
                Waves = [.. (read.Waves ?? []).Select(wave => wave with { Items = wave.Items ?? [] })],
                Buffer = read.Buffer < 1 ? Runs.WaveRecord.DefaultBuffer : read.Buffer,
            });
        }
        catch (JsonException error)
        {
            return Result.Fail<SeriesRecord>(source + ": the series record does not parse: " + error.Message);
        }
    }

    /// <summary>Reads a series' record from a working copy.</summary>
    /// <param name="solutionRoot">The working copy's root.</param>
    /// <param name="id">The series.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The record, or why there is none.</returns>
    public static async Task<Result<SeriesRecord>> Read(string solutionRoot, string id, CancellationToken cancellationToken)
    {
        string path = PathIn(solutionRoot, id);

        return File.Exists(path)
            ? Parse(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false), path)
            : Result.Fail<SeriesRecord>($"There is no record of series {id} at {path}. Run this in the series' worktree, on series/{id}.");
    }

    /// <summary>The record as the file holds it.</summary>
    /// <returns>Its JSON.</returns>
    public string Write() => JsonSerializer.Serialize(this, _options) + "\n";

    /// <summary>The record with a wave started.</summary>
    /// <param name="started">When.</param>
    /// <param name="wave">The wave's id.</param>
    /// <returns>The new record.</returns>
    public SeriesRecord WithWave(DateTimeOffset started, string wave) =>
        this with { Waves = [.. Waves, new SeriesWave(Waves.Count + 1, started, [], Wave: wave)] };

    /// <summary>What names an item on a series' list or in a wave, the way the backlog names it.</summary>
    /// <param name="kind">What starts it.</param>
    /// <param name="reference">A successor's slug, or a cycle id.</param>
    /// <returns><c>successor:&lt;slug&gt;</c> for a successor, else the cycle id.</returns>
    public static string KeyOf(SeriesItemKind kind, string reference) =>
        kind == SeriesItemKind.Successor ? "successor:" + reference : reference;

    /// <summary>The record with one more warning or error.</summary>
    /// <param name="alert">What happened.</param>
    /// <returns>The new record.</returns>
    public SeriesRecord WithAlert(Runs.RunAlert alert) => this with { Alerts = [.. Alerts ?? [], alert] };

    /// <summary>The record with its list frozen.</summary>
    /// <param name="scope">Everything it may take, in order.</param>
    /// <returns>The new record.</returns>
    public SeriesRecord WithScope(IReadOnlyList<SeriesScopeItem> scope) => this with { Scope = scope };

    /// <summary>The record with its last wave merged, and what that wave carried copied in.</summary>
    /// <param name="done">When.</param>
    /// <param name="items">What the wave carried, each with its cycle.</param>
    /// <returns>The new record, the same one when it has no wave or its last is already done.</returns>
    public SeriesRecord WithWaveDone(DateTimeOffset done, IReadOnlyList<SeriesItem> items) =>
        Waves.Count == 0 || Waves[^1].Done is not null
            ? this
            : this with { Waves = [.. Waves.Take(Waves.Count - 1), Waves[^1] with { Done = done, Items = items }] };

    /// <summary>The record with what each wave was handed to take from: its list, and every blocker a wave wrote for a cycle on it.</summary>
    /// <param name="blockers">The keys of the blockers its waves wrote, as <c>successor:&lt;slug&gt;</c>.</param>
    /// <param name="cycles">Every cycle its waves carried, which stays its to take back once parked.</param>
    /// <returns>The pool's keys.</returns>
    public IReadOnlyList<string> Pool(IEnumerable<string> blockers, IEnumerable<string> cycles) =>
        [.. (Scope ?? []).Select(item => KeyOf(item.Kind, item.Ref)).Concat(blockers).Concat(cycles).Distinct(StringComparer.Ordinal)];

    /// <summary>The record with each successor item's cycle filled in from the intents that record it as their lead.</summary>
    /// <remarks>
    /// <strong>Only a cycle opened once its wave was taken resolves an item.</strong> A slug can have been started
    /// before -- by a cycle since abandoned, or by one the series never took -- and taking that one would put a cycle
    /// in the series that it never ran.
    /// </remarks>
    /// <param name="started">Each started slug, with every live cycle whose intent records it as the lead, oldest first.</param>
    /// <returns>The record, the same one when nothing resolved.</returns>
    public SeriesRecord Resolved(IReadOnlyDictionary<string, IReadOnlyList<CycleId>> started)
    {
        ArgumentNullException.ThrowIfNull(started);

        return this with
        {
            Waves =
            [
                .. Waves.Select(wave => wave with
                {
                    Items =
                    [
                        .. wave.Items.Select(item => item.Cycle is null
                            && item.Kind == SeriesItemKind.Successor
                            && started.TryGetValue(item.Ref, out IReadOnlyList<CycleId>? cycles)
                            && cycles.Order().Where(cycle => NotBefore(cycle, wave.Started)).Select(cycle => (CycleId?)cycle).FirstOrDefault() is { } first
                                ? item with { Cycle = first.ToString() }
                                : item),
                    ],
                }),
            ],
        };
    }

    /// <summary>
    /// Whether this series' abandonment can cover a cycle: one it opened, never one opened before it started, which it
    /// can only have taken from the integration branch (D-208).
    /// </summary>
    /// <param name="cycle">The cycle.</param>
    /// <returns>True when the cycle was opened no earlier than the series started, to the second.</returns>
    public bool Covers(CycleId cycle) => NotBefore(cycle, Started);

    /// <summary>Whether a cycle was opened no earlier than a moment, to the second its id records.</summary>
    private static bool NotBefore(CycleId cycle, DateTimeOffset moment) =>
        cycle.Opened >= new DateTimeOffset(moment.UtcDateTime.Year, moment.UtcDateTime.Month, moment.UtcDateTime.Day, moment.UtcDateTime.Hour, moment.UtcDateTime.Minute, moment.UtcDateTime.Second, TimeSpan.Zero);

    /// <summary>Every cycle the record names, resolved or named by id, once each, in wave order.</summary>
    [JsonIgnore]
    public IReadOnlyList<CycleId> Cycles =>
    [
        .. Waves.SelectMany(wave => wave.Items)
            .Select(item => item.Cycle ?? (item.Kind == SeriesItemKind.Successor ? null : item.Ref))
            .Select(text => CycleId.TryParse(text, out CycleId? id) ? id : null)
            .OfType<CycleId>()
            .Distinct(),
    ];

    /// <summary>Whether the record lists a cycle: by its id, or as the successor its intent records as its lead.</summary>
    /// <remarks>
    /// A slug matches only an item whose cycle is not yet resolved, and only a cycle opened once that item's wave was
    /// taken: an item that names its cycle lists that one alone, and a cycle opened before the wave -- an older start
    /// of the same successor -- is not the one the series ran.
    /// </remarks>
    /// <param name="cycle">The cycle.</param>
    /// <param name="lead">Its intent's <c>lead:</c>, when it has one.</param>
    /// <returns>True when it does.</returns>
    public bool Lists(CycleId cycle, string? lead)
    {
        string id = cycle.ToString();
        string? slug = lead is not null && lead.StartsWith(SuccessorReference.Prefix, StringComparison.Ordinal)
            ? lead[SuccessorReference.Prefix.Length..].Trim()
            : null;

        return Waves.Any(wave => wave.Items.Any(item =>
            string.Equals(item.Cycle, id, StringComparison.Ordinal)
            || (item.Kind != SeriesItemKind.Successor && string.Equals(item.Ref, id, StringComparison.Ordinal))
            || (item.Kind == SeriesItemKind.Successor
                && item.Cycle is null
                && slug is not null
                && string.Equals(item.Ref, slug, StringComparison.Ordinal)
                && NotBefore(cycle, wave.Started))));
    }

    /// <summary>Whether a successor item is still unresolved, so membership may need a cycle's intent read.</summary>
    [JsonIgnore]
    internal bool HasUnresolved => Waves.Any(wave => wave.Items.Any(item => item.Kind == SeriesItemKind.Successor && item.Cycle is null));

    /// <summary>
    /// The abandonment of a series that lists a cycle and covers it, in the working copy the cycle is in, or null when
    /// none does.
    /// </summary>
    /// <remarks>
    /// File reads only, and none at all where no series has been rejected: this is asked of every cycle wherever
    /// abandonment is. A cycle opened before the series started is never covered (<see cref="Covers"/>): it came from
    /// the integration branch, and a working copy holding the integration branch's version of it must not read it as
    /// abandoned because a rejected series' folder was brought in beside it.
    /// </remarks>
    /// <param name="cycle">The cycle.</param>
    /// <returns>The series' <c>abandoned.md</c>, or null.</returns>
    internal static string? AbandoningSeries(Cycle cycle) =>
        ListingSeries(cycle, abandonedOnly: true) is { } folder ? Path.Combine(folder, AbandonedFileName) : null;

    /// <summary>
    /// The folder of a series whose record, in the working copy the cycle is in, lists the cycle; null when none does.
    /// </summary>
    /// <remarks>
    /// File reads only, and none at all where no series has run. A cycle a series lists was opened unattended, so its
    /// intent may keep the lines nobody confirmed marked <c>(inferred)</c> for the run's report (see
    /// <see cref="Cycle.InSeries"/>).
    /// </remarks>
    /// <param name="cycle">The cycle.</param>
    /// <param name="abandonedOnly">Whether to look only at series a person has rejected.</param>
    /// <returns>The series' folder, or null.</returns>
    internal static string? ListingSeries(Cycle cycle, bool abandonedOnly)
    {
        string all = Path.Combine(cycle.SolutionRoot, Cycle.SdlcDirectoryName, DirectoryName);

        if (!Directory.Exists(all))
        {
            return null;
        }

        string? lead = null;
        bool leadRead = false;

        foreach (string folder in Directory.EnumerateDirectories(all).Order(StringComparer.Ordinal))
        {
            string abandoned = Path.Combine(folder, AbandonedFileName);
            string record = Path.Combine(folder, FileName);

            if ((abandonedOnly && !File.Exists(abandoned)) || !File.Exists(record))
            {
                continue;
            }

            if (Parse(File.ReadAllText(record), record).ValueOrDefault is not { } series)
            {
                continue;
            }

            if (!leadRead)
            {
                string intent = cycle.PathOf(ArtifactKind.Intent);
                lead = File.Exists(intent) ? LeadOf(File.ReadAllText(intent), intent) : null;
                leadRead = true;
            }

            if (WithOpenWave(series, cycle.SolutionRoot).Lists(cycle.Id, lead) && (!abandonedOnly || series.Covers(cycle.Id)))
            {
                return folder;
            }
        }

        return null;
    }

    /// <summary>
    /// The record with its open wave's items read from that wave's own record, where the series' copy has none yet.
    /// </summary>
    /// <remarks>
    /// A wave's items reach the series' record only when the wave closes, so while it runs a cycle it planned was listed
    /// nowhere the series looks, and its intent's <c>(inferred)</c> marks were refused as if a person had been asked (D-251).
    /// </remarks>
    private static SeriesRecord WithOpenWave(SeriesRecord series, string root) => series with
    {
        Waves =
        [
            .. series.Waves.Select(wave => wave is { Done: null, Wave: { } open, Items.Count: 0 }
                && Runs.WaveRecord.PathIn(root, open) is { } path
                && File.Exists(path)
                && Runs.WaveRecord.Parse(File.ReadAllText(path), path).ValueOrDefault is { } record
                    ? wave with { Items = record.Items }
                    : wave),
        ],
    };

    /// <summary>The series ids this clone knows of: its own series branches and the remote's, and the folders here.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="root">The solution's root.</param>
    /// <returns>Each id once, in order.</returns>
    internal static IReadOnlyList<string> KnownIds(IRepository repository, string root)
    {
        string all = Path.Combine(root, Cycle.SdlcDirectoryName, DirectoryName);
        IEnumerable<string> here = Directory.Exists(all) ? Directory.EnumerateDirectories(all).Select(Path.GetFileName).OfType<string>() : [];

        return
        [
            .. repository.Branches(root, RunBranch.SeriesPrefix)
                .Select(branch => RunBranch.TryParse(branch.StartsWith("origin/", StringComparison.Ordinal) ? branch["origin/".Length..] : branch, out RunKind kind, out string? id) && kind == RunKind.Series ? id : null)
                .OfType<string>()
                .Concat(here)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Every series folder in a working copy whose record lists at least one cycle, with the cycles it lists there:
    /// those it names by id, and those whose intent records a successor it took as the lead.
    /// </summary>
    /// <remarks>
    /// Read before a close deletes any cycle's folder, because an unresolved successor item is matched through the
    /// intent, which goes with the folder. A folder whose record cannot be read is left out, and so stays. A rejected
    /// series lists only the cycles its abandonment covers: one it took from the integration branch stays there, to be
    /// built again, and does not hold the series' folder back.
    /// </remarks>
    /// <param name="root">The working copy's root.</param>
    /// <returns>Each series' id and its cycles, in id order.</returns>
    internal static IReadOnlyList<(string Id, IReadOnlyList<CycleId> Cycles)> Folders(string root)
    {
        string all = Path.Combine(root, Cycle.SdlcDirectoryName, DirectoryName);

        if (!Directory.Exists(all))
        {
            return [];
        }

        List<(CycleId Id, string? Lead)> cycles = [];

        foreach (Cycle cycle in CycleIndex.All(root))
        {
            string intent = cycle.PathOf(ArtifactKind.Intent);
            cycles.Add((cycle.Id, File.Exists(intent) ? LeadOf(File.ReadAllText(intent), intent) : null));
        }

        List<(string Id, IReadOnlyList<CycleId> Cycles)> folders = [];

        foreach (string folder in Directory.EnumerateDirectories(all).Order(StringComparer.Ordinal))
        {
            string record = Path.Combine(folder, FileName);

            if (!File.Exists(record) || Parse(File.ReadAllText(record), record).ValueOrDefault is not { } series)
            {
                continue;
            }

            bool rejected = File.Exists(Path.Combine(folder, AbandonedFileName));

            IReadOnlyList<CycleId> listed =
            [
                .. series.Cycles
                    .Concat(cycles.Where(cycle => series.Lists(cycle.Id, cycle.Lead)).Select(cycle => cycle.Id))
                    .Where(cycle => !rejected || series.Covers(cycle))
                    .Distinct()
                    .Order(),
            ];

            if (listed.Count > 0)
            {
                folders.Add((Path.GetFileName(folder), listed));
            }
        }

        return folders;
    }

    /// <summary>An intent's <c>lead:</c>, or null.</summary>
    internal static string? LeadOf(string intent, string source) =>
        Frontmatter.Read(intent, source) is { IsSuccess: true } split && Frontmatter.Key(split.Value.Yaml, "lead") is { } lead
            ? lead.Trim()
            : null;
}
