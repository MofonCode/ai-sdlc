using System.Globalization;
using System.Runtime.InteropServices;
using FluentResults;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Runs;

/// <summary>What one run of a working copy's whole suite produced.</summary>
/// <param name="Built">Whether the suite ran: the build succeeded, or the solution's command wrote results. When false, no test ran.</param>
/// <param name="Results">Every results file the runner wrote, in path order.</param>
/// <param name="Log">What the build and the runner printed, for a refusal to quote.</param>
/// <param name="Stopped">
/// What stopped the suite before any test ran, in a phrase a refusal carries, when it was not the build failing.
/// </param>
/// <param name="Platform">
/// Where the tests ran, for the merge's evidence, when the runner knows it better than the machine running the series.
/// </param>
public sealed record SuiteRun(bool Built, IReadOnlyList<string> Results, string Log, string? Stopped = null, string? Platform = null);

/// <summary>Builds a working copy and runs its whole suite once, keeping the results files.</summary>
/// <remarks>
/// What a merge into a run's branch is checked by (D-234). A seam, so the suite can stand in a runner that answers from
/// what it was told rather than building a solution. The one registered reads the solution's own <c>suite_command</c>
/// from the working copy, and runs <see cref="DotnetSuiteRunner"/> when it names none (D-242).
/// </remarks>
public interface ISuiteRunner
{
    /// <summary>Builds the working copy, then runs its suite with its results written to a directory.</summary>
    /// <param name="workingDirectory">The working copy.</param>
    /// <param name="resultsDirectory">Where the runner writes its results files.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>What the run produced.</returns>
    Task<SuiteRun> Run(string workingDirectory, string resultsDirectory, CancellationToken cancellationToken);
}

/// <summary>
/// <c>dotnet build</c>, then <c>dotnet test --report-trx</c>: the same build and runner the pipeline the framework writes
/// uses, so a merge is held to what its pull request will be. What every solution that names no <c>suite_command</c> is
/// checked by (D-242).
/// </summary>
public sealed class DotnetSuiteRunner : ISuiteRunner
{
    /// <inheritdoc />
    public async Task<SuiteRun> Run(string workingDirectory, string resultsDirectory, CancellationToken cancellationToken)
    {
        (int built, string buildLog) = await LongProcess.Run("dotnet", ["build"], workingDirectory, cancellationToken).ConfigureAwait(false);

        if (built != 0)
        {
            return new SuiteRun(false, [], buildLog);
        }

        Directory.CreateDirectory(resultsDirectory);

        // Its exit code says only that something failed; which tests did is read from the results files.
        (_, string testLog) = await LongProcess
            .Run("dotnet", ["test", "--report-trx", "--results-directory", resultsDirectory], workingDirectory, cancellationToken)
            .ConfigureAwait(false);

        return new SuiteRun(
            true,
            [.. Directory.EnumerateFiles(resultsDirectory, "*.trx", SearchOption.AllDirectories).Order(StringComparer.Ordinal)],
            buildLog + testLog);
    }
}

/// <summary>
/// The suite a solution names in <c>suite_command</c> when it has one, and <see cref="DotnetSuiteRunner"/> when it has
/// none (D-242).
/// </summary>
/// <remarks>
/// Read from the working copy being checked, so the merge result's own solution document decides. One that cannot be
/// read runs no suite at all rather than the native one: a solution whose decisions come from its own command would
/// otherwise be held, for one mistyped line, to a run on a machine it says decides nothing.
/// </remarks>
internal sealed class SolutionSuiteRunner : ISuiteRunner
{
    /// <inheritdoc />
    public async Task<SuiteRun> Run(string workingDirectory, string resultsDirectory, CancellationToken cancellationToken)
    {
        Result<SolutionDocument> solution = await SolutionDocument.ReadFile(workingDirectory, cancellationToken).ConfigureAwait(false);

        if (solution.IsFailed)
        {
            return new SuiteRun(
                false,
                [],
                string.Join(Environment.NewLine, solution.Errors.Select(error => error.Message)),
                "its solution document could not be read, so no suite ran");
        }

        ISuiteRunner runner = solution.Value.SuiteCommand is { } command ? new CommandSuiteRunner(command) : new DotnetSuiteRunner();

        return await runner.Run(workingDirectory, resultsDirectory, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// The command a solution names in <c>suite_command</c>, run without a shell from the root of the working copy being
/// checked, writing its results files where <see cref="ResultsVariable"/> names (D-242).
/// </summary>
/// <remarks>
/// <para><strong>The command decides where the suite runs</strong>, a container on another operating system as readily
/// as this machine, so a solution whose decisions come only from one platform's run is checked by that run. The
/// framework starts it and reads what it wrote, and nothing else.</para>
/// <para><strong>Its exit code is not the verdict.</strong> Which tests failed is read from the results files, as it is
/// for the native runner; no results file means the suite did not run, never that nothing failed.</para>
/// </remarks>
/// <param name="commandLine">The command line, its words separated by single spaces, the first a bare command name.</param>
internal sealed class CommandSuiteRunner(string commandLine) : ISuiteRunner
{
    /// <summary>The variable naming the absolute, empty directory the command writes its TRX files into.</summary>
    public const string ResultsVariable = "SDLC_SUITE_RESULTS";

    /// <summary>The variable naming the commit being checked: the merge commit, checked out in the working copy.</summary>
    public const string CommitVariable = "SDLC_SUITE_COMMIT";

    /// <inheritdoc />
    public async Task<SuiteRun> Run(string workingDirectory, string resultsDirectory, CancellationToken cancellationToken)
    {
        string results = Path.GetFullPath(resultsDirectory);

        if (Directory.Exists(results))
        {
            Directory.Delete(results, recursive: true);
        }

        Directory.CreateDirectory(results);

        Dictionary<string, string> environment = new(StringComparer.Ordinal) { [ResultsVariable] = results };
        (int found, string head) = await LongProcess.Git(workingDirectory, cancellationToken, "rev-parse", "HEAD").ConfigureAwait(false);

        if (found == 0)
        {
            environment[CommitVariable] = head.Trim();
        }

        string[] words = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        (int exit, string log) = await LongProcess.Run(words[0], words[1..], workingDirectory, cancellationToken, environment).ConfigureAwait(false);

        List<string> written = [.. Directory.EnumerateFiles(results, "*.trx", SearchOption.AllDirectories).Order(StringComparer.Ordinal)];

        return written.Count == 0
            ? new SuiteRun(
                false,
                [],
                log,
                string.Create(CultureInfo.InvariantCulture, $"suite_command '{commandLine}' wrote no results file (exit code {exit}), so the suite did not run"))
            : new SuiteRun(
                true,
                written,
                log,
                Platform: string.Create(
                    CultureInfo.InvariantCulture,
                    $"suite_command '{commandLine}', started on {RuntimeInformation.OSDescription.Trim()} {RuntimeInformation.OSArchitecture}"));
    }
}
