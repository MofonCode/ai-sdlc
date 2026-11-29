using System.Globalization;
using Sdlc.Core.Cycles;
using Sdlc.Core.Git;

namespace Sdlc.Core.Runs;

/// <summary>
/// A run's log: every event a wave or a series reports, one line each with its time and level, appended as it happens
/// to <c>.sdlc/logs/&lt;kind&gt;-&lt;id&gt;.log</c> in the main checkout, and handed on to whoever else is listening (D-239).
/// </summary>
/// <remarks>
/// <para><strong>For a person, never for a tool.</strong> Nothing the framework runs reads a log back to decide anything:
/// an ignored file a tool trusted would be state that can be stale or missing without anybody seeing it, the trap
/// <see cref="Reports.ReportFile"/> describes. What has to last -- a stop, a usage limit waited out, a push that failed --
/// is written to the wave's or the series' record as well, which is what a status and a pull request read.</para>
/// <para><strong>In the main checkout, not the run's worktree.</strong> A run's worktrees are removed as it goes and when
/// it is cleaned up; the main checkout is the one place a person always knows to look, whichever run is going.</para>
/// <para><strong>The folder ignores itself</strong>, as the reports folder does: its own <c>.gitignore</c>, so nothing of
/// the team's is touched and a log never reaches a build's diff as a file no plan declared.</para>
/// </remarks>
public sealed class RunLog : IProgress<RunEvent>
{
    /// <summary>The logs' folder, inside the framework's own.</summary>
    public const string DirectoryName = "logs";

    private static readonly string[] _ignore =
    [
        "# A run's log is for a person: nothing the framework runs reads it back.",
        "*",
        "!.gitignore",
    ];

    private readonly Lock _gate = new();
    private readonly IProgress<RunEvent>? _also;
    private readonly TimeProvider _clock;

    /// <summary>A log appending to a file, and handing each event on.</summary>
    /// <param name="path">The file; its folder is created, with its ignore file, when it is not there.</param>
    /// <param name="also">Who else hears each event -- the console -- or null.</param>
    /// <param name="clock">What stamps each line.</param>
    public RunLog(string path, IProgress<RunEvent>? also, TimeProvider clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(clock);

        Path = path;
        _also = also;
        _clock = clock;

        string directory = System.IO.Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string ignore = System.IO.Path.Combine(directory, ".gitignore");

        if (!File.Exists(ignore))
        {
            File.WriteAllLines(ignore, _ignore);
        }
    }

    /// <summary>The file it appends to.</summary>
    public string Path { get; }

    /// <summary>Where a run's log goes.</summary>
    /// <param name="mainCheckout">The repository's main checkout, from <see cref="MainCheckout"/>.</param>
    /// <param name="kind">A wave or a series.</param>
    /// <param name="id">The run's id.</param>
    /// <returns>The full path.</returns>
    public static string PathFor(string mainCheckout, RunKind kind, string id) =>
        System.IO.Path.Combine(mainCheckout, Cycle.SdlcDirectoryName, DirectoryName, (kind == RunKind.Series ? "series-" : "wave-") + id + ".log");

    /// <summary>The repository's main checkout, from any of its worktrees.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="root">A worktree of it.</param>
    /// <returns>The folder holding the repository's own <c>.git</c>, or the worktree itself when git cannot say.</returns>
    public static string MainCheckout(IRepository repository, string root)
    {
        ArgumentNullException.ThrowIfNull(repository);

        string? common = repository.CommonDirectory(root);

        return common is not null && string.Equals(System.IO.Path.GetFileName(common.TrimEnd('/', '\\')), ".git", StringComparison.OrdinalIgnoreCase)
            ? System.IO.Path.GetDirectoryName(common.TrimEnd('/', '\\'))!
            : root;
    }

    /// <summary>One event as its line reads.</summary>
    /// <param name="at">When.</param>
    /// <param name="value">The event.</param>
    /// <returns>The line, without its newline.</returns>
    public static string Line(DateTimeOffset at, RunEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);

        string level = value.Level switch
        {
            RunEventLevel.Error => "ERROR  ",
            RunEventLevel.Warning => "WARNING",
            _ => "INFO   ",
        };

        return string.Create(CultureInfo.InvariantCulture, $"{at.ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ} {level} {value.Message.ReplaceLineEndings(" ")}");
    }

    /// <inheritdoc />
    public void Report(RunEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);

        lock (_gate)
        {
            try
            {
                File.AppendAllText(Path, Line(_clock.GetUtcNow(), value) + Environment.NewLine);
            }
            catch (Exception unwritten) when (unwritten is IOException or UnauthorizedAccessException)
            {
                // A log that cannot be written is never a reason to stop a run; the event still reaches whoever listens.
            }
        }

        _also?.Report(value);
    }
}
