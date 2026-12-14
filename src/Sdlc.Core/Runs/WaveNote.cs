using System.Globalization;
using System.Text.Json;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Solutions;

namespace Sdlc.Core.Runs;

/// <summary>
/// Writes why a wave takes a cycle out and what a person must answer to carry it through: <c>sdlc wave note</c>, run by
/// the wave playbook when it judges a cycle that stopped and finds no blocker to write (D-249).
/// </summary>
/// <remarks>
/// <para><strong>The binary says how a cycle stopped; only language says why.</strong> A take-out's reason is the
/// binary's sentence -- no verdict, a blocked one, a conflict, a red suite -- and what the build met lives in what it
/// handed back. The judge, which reads that, writes it here as one line and the questions a later run needs answered,
/// so the run's report says what to do rather than only that it stopped.</para>
/// <para><strong>Written where the wave asked, never into the solution.</strong> The wave names a file of its own for
/// the note, reads it into the take-out it records, and removes it: nothing is committed by this command.</para>
/// </remarks>
public static class WaveNote
{
    /// <summary>The most questions a note carries: past this, the questions are a plan of their own.</summary>
    public const int MostQuestions = 5;

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
    };

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddWaveNoteRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, Response>, Handler>();
    }

    /// <summary>Writes the note.</summary>
    /// <param name="Cycle">The cycle the wave takes out.</param>
    /// <param name="Note">The file the wave named for it.</param>
    /// <param name="Why">Why it could not pass, in a line.</param>
    /// <param name="Questions">What a person must answer before a later run can carry it through.</param>
    public sealed record Command(CycleId Cycle, string Note, string Why, IReadOnlyList<string> Questions) : IRequest<Response>;

    /// <summary>The note as written, and as the wave reads it back.</summary>
    /// <param name="Cycle">The cycle.</param>
    /// <param name="Why">Why it could not pass.</param>
    /// <param name="Questions">What a person must answer, in the order given.</param>
    public sealed record Response(string Cycle, string Why, IReadOnlyList<string> Questions);

    /// <summary>Reads the note a judge wrote for a cycle, when it wrote one that names it.</summary>
    /// <param name="path">The file the wave named.</param>
    /// <param name="cycle">The cycle it judged.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The note, or null when there is none, it does not parse, or it names another cycle.</returns>
    public static async Task<Response?> Read(string path, CycleId cycle, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            Response? read = JsonSerializer.Deserialize<Response>(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false), _options);

            return read is { Why.Length: > 0 } && string.Equals(read.Cycle, cycle.ToString(), StringComparison.Ordinal)
                ? read with { Questions = read.Questions ?? [] }
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class Handler(SolutionRoot solution) : IRequestHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (!new Cycle(request.Cycle, solution.Path).Exists)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"No cycle {request.Cycle} here. Note a cycle the wave is taking out."));
            }

            if (string.IsNullOrWhiteSpace(request.Note))
            {
                return Result.Fail<Response>("Where does the note go? --note names the file the wave handed the step.");
            }

            string why = OneLine(request.Why);

            if (why.Length == 0)
            {
                return Result.Fail<Response>("Why could it not pass? --why says it in a line a person reads without the build's log.");
            }

            List<string> questions = [.. request.Questions.Select(OneLine).Where(question => question.Length > 0)];

            if (questions.Count > MostQuestions)
            {
                return Result.Fail<Response>(string.Create(CultureInfo.InvariantCulture, $"{questions.Count} questions, and a note carries at most {MostQuestions}: ask the ones a person must answer first."));
            }

            Response note = new(request.Cycle.ToString(), why, questions);
            string path = Path.GetFullPath(request.Note);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(note, _options) + "\n", cancellationToken).ConfigureAwait(false);

            return Result.Ok(note);
        }

        private static string OneLine(string? text) =>
            string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
