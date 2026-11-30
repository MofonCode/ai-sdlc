using System.Globalization;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Drafts;

namespace Sdlc.Core.Solutions;

/// <summary>
/// Writes a complete <c>solution.md</c> beside the real one, for a person to rename onto it.
/// </summary>
/// <remarks>
/// <para><strong>Why this exists: a block to paste is a block that does not get pasted.</strong>
/// Adoption prints the solution document for a person to place by hand, and in a real adoption it was
/// never placed — the file stayed on its shipped placeholder, "Replace this with a paragraph a
/// newcomer could read", and every plan in that solution was written against a document that said
/// nothing. Nothing failed, because nothing reads the prose; the cost lands on whoever needed to know
/// what the solution was for. A rename is one command and leaves no step to forget.</para>
///
/// <para><strong>The prose already there is carried through verbatim.</strong> That is what makes the
/// rename safe rather than destructive: a person who has written their paragraph gets it back
/// unchanged, so renaming the draft over the real file cannot cost them anything they wrote. Only a
/// placeholder is replaced, and then by a prompt rather than by invented prose — this knows what the
/// keys are and has nothing to say about what the solution is for.</para>
///
/// <para><strong>The keys are carried through as recorded, never recomputed.</strong> The origin
/// is a historical fact, the standard decides which conventions new work follows, and the platform
/// decides whether a pull-request check governs the merge (D-53). A draft that defaulted any of them
/// would reclassify a solution by being renamed. The exceptions are asked for by name, and the draft
/// says so in as many words: <c>--standard</c>, because which conventions new work follows is a team's
/// to revisit (D-77), and <c>--approval</c> and <c>--coverage-floor</c>, because an agent's edit of the
/// draft once left two approval keys (D-162). Any other line is not carried: the draft is written from
/// the keys it knows, so a key nothing reads stops existing there.</para>
///
/// <para><strong>The binary writes the draft, never a skill</strong> — the same rule
/// <see cref="Approvals.WriteApprovalDraft"/> is written under. Every agent write to
/// <c>solution.md</c> stays denied, and nothing here knows how to reach it; the rename is the act,
/// and an <c>sdlc write-solution</c> would be the exception D-09 refuses to create.</para>
/// </remarks>
public static class WriteSolutionDraft
{
    /// <summary>What the prompt starts with, so a document still carrying it can be told from real prose.</summary>
    public const string Placeholder = "<!-- Replace this comment";

    /// <summary>
    /// What adoption wrote before it wrote a draft, which a solution adopted then may still carry.
    /// </summary>
    /// <remarks>
    /// Recognised as well as <see cref="Placeholder"/>, and for a reason that was a real failure: the
    /// check used to know only this one, while the draft replaced it with the prompt. Renaming an
    /// unfilled draft into place therefore made the paragraph read as written, and <c>sdlc doctor</c>
    /// said nothing was left to place over a document that still said nothing.
    /// </remarks>
    public const string LegacyPlaceholder = "Replace this with a paragraph";

    /// <summary>
    /// What a solution document says where the prose has never been written: a prompt rather than
    /// invented prose.
    /// </summary>
    /// <remarks>
    /// This knows the keys and knows nothing about what the solution is for, so writing a paragraph here
    /// would be the tool asserting something only a person can say -- and a plausible-looking sentence
    /// nobody wrote is worse than a blank, because it reads as settled. One text, which adoption writes
    /// and the drafter writes, so there is one thing for <see cref="IsPlaceholder"/> to recognise.
    /// </remarks>
    public static string Prompt { get; } = string.Join(
        Environment.NewLine,
        [
            "# What this solution is",
            string.Empty,
            .. Hooks.ProtectedPaths.Note,
            string.Empty,
            Placeholder + ", and delete the rest of it once you have. Two or three",
            "     sentences a newcomer could read:",
            string.Empty,
            "       what the solution does, and who for;",
            "       what somebody would judge it on that no test checks -- the standard a reviewer",
            "       would send work back for;",
            "       anything every screen or every endpoint is expected to do.",
            string.Empty,
            "     Every plan written in this solution reads this. Nothing else says what good looks",
            "     like here, so a plan that finds a placeholder has been told nothing. -->",
        ]);

    /// <summary>Whether a solution document's prose is still the placeholder, in either wording.</summary>
    /// <param name="text">The document, or its body.</param>
    /// <returns>True when nobody has written the paragraph yet.</returns>
    public static bool IsPlaceholder(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Contains(Placeholder, StringComparison.Ordinal)
            || text.Contains(LegacyPlaceholder, StringComparison.Ordinal);
    }

    /// <summary>The name the draft is written under, beside the file it is for.</summary>
    public const string DraftFileName = "solution.draft.md";

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddWriteSolutionDraftRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Command, DraftResult>, Handler>();
    }

    /// <summary>Asks for the solution document to be drafted to disk.</summary>
    /// <param name="Standard">
    /// The standard the draft should carry, when a person is changing it. Null carries the recorded
    /// one through, which is every draft but the one somebody asked to move. It is the one key that
    /// may move besides the approval and the coverage floor: the origin is a historical fact, and the platform changes with a pipeline
    /// that <c>sdlc init --platform</c> writes. An option here rather than on adoption, because
    /// adoption used to take it together with five .NET files and the two were never one decision
    /// (D-77).
    /// </param>
    /// <param name="Approval">
    /// The approval requirement the draft should carry, or null to carry the recorded one. An option, because
    /// an agent's edit of the draft once left it with two <c>approval:</c> keys (D-162).
    /// </param>
    /// <param name="CoverageFloor">The coverage floor the draft should carry, as a fraction, or null to carry it.</param>
    public sealed record Command(
        SolutionStandard? Standard = null,
        ApprovalRequirement? Approval = null,
        double? CoverageFloor = null) : IRequest<DraftResult>;

    private sealed class Handler(SolutionRoot solution) : IRequestHandler<Command, DraftResult>
    {
        /// <inheritdoc />
        public async Task<Result<DraftResult>> Handle(
            Command request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string path = SolutionDocument.PathIn(solution.Path);

            if (!File.Exists(path))
            {
                string waiting = Path.Combine(Path.GetDirectoryName(path) ?? solution.Path, DraftFileName);

                // Refused rather than drafted again over it: a draft adoption wrote is one a person may
                // already be filling in, and writing a fresh one would throw their paragraph away.
                return Result.Ok(DraftResult.Refused(File.Exists(waiting)
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{path} has not been placed yet. Adoption wrote its draft at {waiting}: fill in the paragraph there, then place it with 'mv -f \"{waiting}\" \"{path}\"'.")
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"There is no {path} to draft from. This solution has not been adopted yet, and 'sdlc init' is what drafts it.")));
            }

            Result<SolutionDocument> read = await SolutionDocument
                .ReadFile(solution.Path, cancellationToken)
                .ConfigureAwait(false);

            if (read.IsFailed)
            {
                return read.ToResult<DraftResult>();
            }

            SolutionDocument document = read.Value;
            string current = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            string body = BodyOf(current);
            bool untouched = IsPlaceholder(body);
            SolutionStandard standard = request.Standard ?? document.Standard;

            string draft = string.Join(
                Environment.NewLine,
                [
                    "---",
                    .. SolutionDocument.Keys(
                        document.Origin,
                        standard,
                        document.Platform,
                        document.IntegrationBranch,
                        document.Telemetry,
                        request.Approval ?? document.Approval,
                        request.CoverageFloor ?? document.CoverageFloor,
                        document.BuildTools,
                        document.SuiteCommand),

                    "---",
                    string.Empty,
                    untouched ? Prompt : WithNote(body.TrimEnd()),
                    string.Empty,
                ]);

            string draftPath = Path.Combine(
                Path.GetDirectoryName(path) ?? solution.Path,
                DraftFileName);

            await File.WriteAllTextAsync(draftPath, draft, cancellationToken).ConfigureAwait(false);

            return Result.Ok(DraftResult.Drafted(
                draft,
                Instructions(path, draftPath, untouched, document.Standard, standard, Moved(document, request))));
        }

        /// <summary>The person's prose with the guard note under its heading, when it has none yet.</summary>
        /// <remarks>
        /// The one addition a carried body takes, and only once: a solution adopted before documents
        /// carried the note gets it the next time it is drafted, and nothing it says is changed. Placed
        /// under the first heading when there is one, which is where adoption writes it.
        /// </remarks>
        private static string WithNote(string body)
        {
            if (body.Contains(Hooks.ProtectedPaths.Note[0], StringComparison.Ordinal))
            {
                return body;
            }

            string note = string.Join(Environment.NewLine, Hooks.ProtectedPaths.Note);
            string[] lines = body.ReplaceLineEndings().Split(Environment.NewLine);

            return lines[0].StartsWith("# ", StringComparison.Ordinal)
                ? string.Join(
                    Environment.NewLine,
                    [lines[0], string.Empty, note, string.Empty, .. lines.Skip(1).SkipWhile(string.IsNullOrWhiteSpace)])
                : note + Environment.NewLine + Environment.NewLine + body;
        }

        /// <summary>Everything after the frontmatter, which is the person's half of the file.</summary>
        /// <remarks>
        /// Found by the closing fence rather than by parsing, because the whole point is to carry the
        /// body through without understanding it. A file with no frontmatter is returned whole, which
        /// errs toward keeping what somebody wrote.
        /// </remarks>
        private static string BodyOf(string text)
        {
            string normalised = text.ReplaceLineEndings();
            string fence = "---" + Environment.NewLine;

            if (!normalised.StartsWith(fence, StringComparison.Ordinal))
            {
                return normalised;
            }

            int closing = normalised.IndexOf(
                Environment.NewLine + fence,
                StringComparison.Ordinal);

            return closing < 0
                ? normalised
                : normalised[(closing + Environment.NewLine.Length + fence.Length)..].TrimStart();
        }

        /// <summary>
        /// What the draft says about the keys, which is the half of it a rename can change.
        /// </summary>
        /// <remarks>
        /// Two different sentences, because they are opposite promises. An ordinary draft cannot
        /// reclassify the solution; one that was asked to move the standard does exactly that, and has
        /// to say which way and what follows from it rather than repeat the reassurance.
        /// </remarks>
        /// <summary>The approval and coverage floor moves the person asked for, one phrase each.</summary>
        private static List<string> Moved(SolutionDocument document, Command request)
        {
            List<string> moved = [];

            if (request.Approval is { } approval && approval != document.Approval)
            {
                moved.Add($"approval goes from {SolutionDocument.NameOf(document.Approval)} to {SolutionDocument.NameOf(approval)}");
            }

            if (request.CoverageFloor is { } floor && SolutionDocument.FloorName(floor) != SolutionDocument.FloorName(document.CoverageFloor))
            {
                moved.Add($"coverage_floor goes from {SolutionDocument.FloorName(document.CoverageFloor)} to {SolutionDocument.FloorName(floor)}");
            }

            return moved;
        }

        private static string[] Keys(SolutionStandard recorded, SolutionStandard drafted, IReadOnlyList<string> moved) =>
            recorded == drafted && moved.Count > 0
                ?
                [
                    "The draft changes what was asked for: " + string.Join("; ", moved) + ".",
                    "Every other key is carried through as recorded.",
                ]
                : recorded == drafted
                ?
                [
                    "The keys are carried through as recorded and not recomputed, so this cannot",
                    "reclassify the solution by being renamed. Which stack rules apply is not in this file:",
                    "the declared stack lists them, and 'sdlc draft techstack' is how that changes.",
                ]
                :
                [
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The draft changes one key: standard goes from {SolutionDocument.NameOf(recorded)} to {SolutionDocument.NameOf(drafted)}, because that"),
                    "was asked for. The origin and the platform are carried through as recorded.",
                    string.Empty,
                    drafted == SolutionStandard.Profile
                        ? "Renamed into place, every plan takes the profile's patterns by default and says why"
                        : "Renamed into place, every plan matches the surrounding code by default and says why",
                    drafted == SolutionStandard.Profile
                        ? "when it departs from them. It says nothing about the code already here, and it"
                        : "when it departs toward the profile. It says nothing about the code already here, and it",
                    "writes no file: the .NET build settings are rows in the declared stack, switched on",
                    "with 'sdlc draft techstack' and brought by a cycle whose plan declares them.",
                    .. moved.Count == 0 ? Array.Empty<string>() : [string.Empty, "It also changes what else was asked for: " + string.Join("; ", moved) + "."],
                ];

        private static string Instructions(
            string path,
            string draftPath,
            bool untouched,
            SolutionStandard recorded,
            SolutionStandard drafted,
            IReadOnlyList<string> moved) => string.Join(
            Environment.NewLine,
            [
                string.Create(CultureInfo.InvariantCulture, $"Written to {draftPath}"),
                string.Empty,
                "Place it by renaming it over the real file:",
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"    mv -f \"{draftPath}\" \"{path}\""),
                string.Empty,
                untouched
                    ? "The prose has never been written, so the draft carries a prompt where it goes. Fill"
                    : "The prose already there is carried through unchanged, so renaming costs you nothing",
                untouched
                    ? "that in before or after you rename -- either way, a plan that reads a placeholder has"
                    : "you wrote. Edit it in the draft or after the rename, whichever you prefer.",
                untouched ? "been told nothing about what good looks like here." : string.Empty,
                string.Empty,
                .. Keys(recorded, drafted, moved),
                string.Empty,
                "Nothing here places it. Every agent write to that file is denied, and the rename is the act.",
            ]);
    }
}
