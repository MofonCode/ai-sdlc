using System.Globalization;
using System.Text;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Git;
using Sdlc.Core.Solutions;
using Sdlc.Core.Successors;

namespace Sdlc.Core.Runs;

/// <summary>
/// Writes a blocker a wave found and parks the cycle it holds up on it: <c>sdlc wave defer</c>, run by the wave
/// playbook when it judges a cycle that stopped (D-235).
/// </summary>
/// <remarks>
/// <para><strong>A blocker is a successor that blocks</strong>: work no cycle covered, which waits on nothing and so is
/// ready at once, written with <c>blocks:</c> naming the cycle it holds up. That cycle is parked on it, its spec and
/// plan kept and read again when it comes back. The next wave takes the blocker first, because something waits on it.</para>
/// <para><strong>A test that comes and goes is one case of it</strong> (D-216, D-232): named with <c>--test</c> and the
/// failing run's results, it is checked against the evidence -- the run shows the test failing, and some cycle's
/// recorded run shows it passing -- before anything is written.</para>
/// <para><strong>One new blocker per cycle.</strong> A cycle already parked once on a blocker a wave wrote is refused a
/// second: past one, a person looks.</para>
/// </remarks>
public static class WaveDefer
{
    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddWaveDeferRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Writes the blocker and parks the cycle on it.</summary>
    /// <param name="Cycle">The cycle held up.</param>
    /// <param name="Needs">The blocker's slug.</param>
    /// <param name="What">What the blocker must make possible, in a line: its heading and outcome.</param>
    /// <param name="Why">Why the cycle cannot go on without it.</param>
    /// <param name="Test">For a test that comes and goes, its name.</param>
    /// <param name="Results">For a test that comes and goes, the failing run's results file.</param>
    public sealed record Command(CycleId Cycle, string Needs, string What, string Why, string? Test = null, string? Results = null) : IRequest<Response>;

    /// <summary>What was written.</summary>
    /// <param name="Successor">The blocker's file, relative to the root.</param>
    /// <param name="Parked">The cycle's parked file, relative to the root.</param>
    public sealed record Response(string Successor, string Parked);

    private sealed class Handler(SolutionRoot solution, IRepository repository) : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string root = solution.Path;
            Cycle cycle = new(request.Cycle, root);

            if (!File.Exists(cycle.PathOf(ArtifactKind.Plan)))
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"Cycle {request.Cycle} has no plan here, so there is nothing to park. Defer a cycle the wave planned."));
            }

            if (File.Exists(Parked.PathOf(cycle)))
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"Cycle {request.Cycle} is parked already."));
            }

            if (!Successor.IsSlug(request.Needs))
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"'{request.Needs}' is not a slug: lower-case letters and digits joined by single hyphens, as in client-retry."));
            }

            string path = Path.Combine(Successor.DirectoryOf(root), request.Needs + ".md");

            if (File.Exists(path))
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"A successor called {request.Needs} exists already. Name the blocker something else."));
            }

            // One new blocker per cycle: any wave's record, or a blocker still waiting, that already names it.
            bool before = (await WaveRecord.All(root, cancellationToken).ConfigureAwait(false)).Any(wave => wave.Opened.Any(opened => opened.For == request.Cycle.ToString()))
                || await Blocks(root, request.Cycle, cancellationToken).ConfigureAwait(false);

            if (before)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"Cycle {request.Cycle} was parked on a blocker a wave found once already, and a cycle gets one: a second needs a person to look. Leave it to be taken out, with what it needs as the reason."));
            }

            string evidence = string.Empty;

            if (request.Test is { } test)
            {
                Result<string> checkedOut = await Flaky(root, test, request.Results, cancellationToken).ConfigureAwait(false);

                if (checkedOut.IsFailed)
                {
                    return checkedOut.ToResult<Response>();
                }

                evidence = checkedOut.Value;
            }

            StringBuilder text = new();
            text.Append("---\nblocks: ").Append(request.Cycle).Append("\n---\n\n");
            text.Append("# ").Append(request.What.Trim()).Append("\n\n");
            text.Append("## Outcome\n\n").Append(request.What.Trim()).Append("\n\n");
            text.Append("## Why\n\n").Append(request.Why.Trim()).Append('\n');

            if (evidence.Length > 0)
            {
                text.Append('\n').Append(evidence).Append('\n');
            }

            Result<Successor> parsed = Successor.Parse(request.Needs, text.ToString());

            if (parsed.IsFailed)
            {
                return parsed.ToResult<Response>();
            }

            Directory.CreateDirectory(Successor.DirectoryOf(root));
            await File.WriteAllTextAsync(path, text.ToString(), cancellationToken).ConfigureAwait(false);

            Parked parked = new(
                [new SuccessorReference(null, request.Needs)],
                repository.CommitOf(root, "HEAD"),
                string.Create(CultureInfo.InvariantCulture, $"Needs successor:{request.Needs} first, found while building: {request.Why.Trim()}"));
            await File.WriteAllTextAsync(Parked.PathOf(cycle), parked.Text(), cancellationToken).ConfigureAwait(false);

            return Result.Ok(new Response(
                Successor.RelativePath(request.Needs),
                string.Join('/', Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName, request.Cycle.ToString(), Parked.FileName)));
        }

        private static async Task<bool> Blocks(string root, CycleId cycle, CancellationToken cancellationToken)
        {
            string folder = Successor.DirectoryOf(root);

            if (!Directory.Exists(folder))
            {
                return false;
            }

            foreach (string file in Directory.EnumerateFiles(folder, "*.md"))
            {
                if (Successor.Parse(Path.GetFileNameWithoutExtension(file), await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false)) is { IsSuccess: true } read
                    && read.Value.Blocks?.Contains(cycle) == true)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The evidence that a test comes and goes: failing in the given run, passing in a cycle's recorded one.</summary>
        private static async Task<Result<string>> Flaky(string root, string test, string? results, CancellationToken cancellationToken)
        {
            if (results is null || !File.Exists(results))
            {
                return Result.Fail<string>("A test that comes and goes is named with the failing run's results: --results <file>, as the build handed it back.");
            }

            Result<IReadOnlyList<RecordedTest>> run = TestSummaryReader.ReadTrx(await File.ReadAllTextAsync(results, cancellationToken).ConfigureAwait(false), results);

            if (run.IsFailed)
            {
                return run.ToResult<string>();
            }

            if (run.Value.FirstOrDefault(recorded => recorded.Outcome == TestOutcome.Failed && Names(recorded.Name, test)) is not { } failed)
            {
                return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"{test} did not fail in {results}, so nothing shows it comes and goes."));
            }

            string cycles = Path.Combine(root, Cycle.SdlcDirectoryName, Cycle.CyclesDirectoryName);

            foreach (string summary in Directory.Exists(cycles) ? [.. Directory.EnumerateFiles(cycles, RecordEvidence.SummaryFileName, SearchOption.AllDirectories).Order(StringComparer.Ordinal)] : Array.Empty<string>())
            {
                if (TestSummaryReader.Read(await File.ReadAllTextAsync(summary, cancellationToken).ConfigureAwait(false), summary) is { IsSuccess: true } read && read.Value.DidPass(test))
                {
                    string passedIn = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(summary))!);
                    return Result.Ok(string.Create(
                        CultureInfo.InvariantCulture,
                        $"{test} passed in cycle {passedIn}'s recorded run and failed in this one{(failed.Detail is { Length: > 0 } detail ? ": " + detail.Trim() : ".")} A failure that comes and goes is fixed in a cycle of its own, never rerun until green (D-216)."));
                }
            }

            return Result.Fail<string>(string.Create(CultureInfo.InvariantCulture, $"No cycle's recorded run shows {test} passing, so nothing shows it comes and goes rather than failing outright."));
        }

        private static bool Names(string recorded, string name)
        {
            string bare = recorded.Split('(')[0].Trim();
            return bare.Equals(name, StringComparison.Ordinal) || bare.EndsWith("." + name, StringComparison.Ordinal);
        }
    }
}
