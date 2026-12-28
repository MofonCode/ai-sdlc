using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Sdlc.Core.Runs;

/// <summary>Where a run's builds run: the machine, and the container engine its tests start containers on.</summary>
/// <remarks>
/// What a judge of a stopped build is told rather than left to guess (D-249): a real judge called a person's Docker
/// Desktop "the agent's rootless Docker", and asked how to rewire a cycle's networking that already passed on the factory.
/// A seam, so the suite stands in facts of its own rather than asking the machine it runs on.
/// </remarks>
public interface IHostFacts
{
    /// <summary>The facts, as the lines of a Markdown section headed <c>Where it ran</c>.</summary>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The section.</returns>
    Task<string> Describe(CancellationToken cancellationToken);
}

/// <summary>Reads the facts from this machine: its operating system, whether a pipeline runs it, and <c>docker info</c>.</summary>
public sealed class LocalHostFacts : IHostFacts
{
    // An engine that has not answered in this long is as good as none for a judge, and a wave must not wait on it.
    private static readonly TimeSpan _engineWait = TimeSpan.FromSeconds(20);

    // Read once: the machine does not change under a run, and a wave judges every stop with the same facts.
    private string? _described;

    /// <inheritdoc />
    public async Task<string> Describe(CancellationToken cancellationToken)
    {
        if (_described is not null)
        {
            return _described;
        }

        StringBuilder text = new();
        text.AppendLine("## Where it ran");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- Machine: {RuntimeInformation.OSDescription.Trim()} ({RuntimeInformation.OSArchitecture}), {Runner()}.");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Container engine: {await Engine(cancellationToken).ConfigureAwait(false)}");

        _described = text.ToString();
        return _described;
    }

    /// <summary>Whether a pipeline runs it -- the factory -- or a person's machine does.</summary>
    private static string Runner()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("TF_BUILD"), "True", StringComparison.OrdinalIgnoreCase))
        {
            return "an Azure Pipelines agent" + Named(Environment.GetEnvironmentVariable("AGENT_NAME"));
        }

        if (string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return "a GitHub Actions runner" + Named(Environment.GetEnvironmentVariable("RUNNER_NAME"));
        }

        return "a person's machine, not a pipeline";

        static string Named(string? name) => string.IsNullOrWhiteSpace(name) ? string.Empty : " (" + name.Trim() + ")";
    }

    /// <summary>What <c>docker info</c> says of the engine, or that none answered.</summary>
    private static async Task<string> Engine(CancellationToken cancellationToken)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        wait.CancelAfter(_engineWait);

        try
        {
            (int code, string said) = await LongProcess
                .Run("docker", ["info", "--format", "{{.OperatingSystem}}|{{.ServerVersion}}|{{.OSType}}|{{json .SecurityOptions}}"], Environment.CurrentDirectory, wait.Token)
                .ConfigureAwait(false);

            return code == 0 ? Described(said.Trim()) : "none answered: `docker info` " + (code == -1 ? "could not start." : "failed.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "none answered: `docker info` gave no answer in " + _engineWait.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.";
        }
    }

    /// <summary>The engine in a line, from <c>docker info</c>'s answer.</summary>
    /// <param name="info">What <c>docker info --format</c> printed: its operating system, version, OS type and security options, each split by a bar.</param>
    /// <returns>The line.</returns>
    public static string Described(string info)
    {
        ArgumentNullException.ThrowIfNull(info);

        string[] parts = info.Split('|');

        if (parts.Length < 4)
        {
            return "`docker info` answered `" + info + "`.";
        }

        bool desktop = parts[0].Contains("Docker Desktop", StringComparison.OrdinalIgnoreCase);
        bool rootless = parts[3].Contains("rootless", StringComparison.OrdinalIgnoreCase);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{(desktop ? "Docker Desktop" : "Docker Engine")} {parts[1]}, on {parts[0]} ({parts[2]} containers), {(rootless ? "rootless" : "not rootless")}.");
    }
}
