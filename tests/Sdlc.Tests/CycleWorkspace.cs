using System.Globalization;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Solutions;

namespace Sdlc.Tests;

/// <summary>
/// A scratch solution on disk, for exercising the parts of the gate that read files.
/// </summary>
/// <remarks>
/// The gate's whole job is to read what is actually on disk and recompute from it, so testing it
/// against an in-memory abstraction would test something else. This builds a real directory under the
/// temp path and removes it afterwards.
/// </remarks>
internal sealed class CycleWorkspace : IDisposable
{
    private CycleWorkspace(string root, CycleId id)
    {
        Root = root;
        Cycle = new Cycle(id, root);
    }

    /// <summary>The scratch solution's root.</summary>
    public string Root { get; }

    /// <summary>The cycle under test.</summary>
    public Cycle Cycle { get; }

    /// <summary>Creates a workspace holding one cycle's directory.</summary>
    /// <param name="id">The cycle id to use, defaulting to a fixed one so output is comparable.</param>
    /// <returns>The workspace.</returns>
    public static CycleWorkspace Create(string id = "20260929_1456_32")
    {
        Assert.IsTrue(CycleId.TryParse(id, out CycleId? parsed), $"'{id}' is not a cycle id.");

        string root = Path.Combine(Path.GetTempPath(), "sdlc-tests", Guid.NewGuid().ToString("N"));
        CycleWorkspace workspace = new(root, parsed.Value);

        Directory.CreateDirectory(workspace.Cycle.Directory);
        return workspace;
    }

    /// <summary>Another cycle in the same solution, for a branch that carries several.</summary>
    /// <remarks>Not to be disposed: the workspace it was made from owns the directory.</remarks>
    /// <param name="id">The other cycle's id.</param>
    /// <returns>A workspace on the same root, for that cycle.</returns>
    public CycleWorkspace Beside(string id)
    {
        Assert.IsTrue(CycleId.TryParse(id, out CycleId? parsed), $"'{id}' is not a cycle id.");

        CycleWorkspace other = new(Root, parsed.Value);
        Directory.CreateDirectory(other.Cycle.Directory);
        return other;
    }

    /// <summary>
    /// Writes one artifact, shaped the way the schema asks for.
    /// </summary>
    /// <remarks>
    /// Schema-valid rather than minimal, because a fixture that would be rejected by the schema makes
    /// every test built on it prove less than it looks like it proves -- and the chain check reads shape.
    /// </remarks>
    /// <param name="kind">Which document.</param>
    /// <param name="body">What to put in each section, which is what moves its hash.</param>
    public void WriteArtifact(ArtifactKind kind, string body = "content")
    {
        List<string> lines =
        [
            "---",
            "cycle: " + Cycle.Id,
        ];

        foreach (string key in ArtifactSchema.BodyKeysOf(kind))
        {
            lines.Add(key + ": " + key switch
            {
                "type" => "feature addition",
                "tier" => "local",
                "outcome" => "pass",
                _ => throw new InvalidOperationException("unknown body key " + key),
            });
        }

        lines.AddRange("---", string.Empty, "# " + Cycle.NameOf(kind), string.Empty);

        foreach (string section in ArtifactSchema.BodySectionsOf(kind))
        {
            lines.AddRange("## " + section, string.Empty, body, string.Empty);
        }

        lines.Add("## " + ArtifactSchema.OpenSection);

        WriteRaw(Cycle.PathOf(kind), string.Join('\n', lines) + "\n");
    }

    /// <summary>
    /// Writes a spec carrying a given number of numbered acceptance criteria.
    /// </summary>
    /// <param name="criteria">How many criteria, which may be none.</param>
    public void WriteSpec(int criteria)
    {
        List<string> lines =
        [
            "---",
            "cycle: " + Cycle.Id,
            "---",
            string.Empty,
            "# a spec",
            string.Empty,
            "## Acceptance criteria",
            string.Empty,
        ];

        for (int number = 1; number <= criteria; number++)
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{number}. Something observable happens, checked by asking for it."));
        }

        lines.AddRange(
            string.Empty,
            "## Out of scope",
            string.Empty,
            "Nothing else.",
            string.Empty,
            "## " + ArtifactSchema.OpenSection);

        WriteRaw(Cycle.PathOf(ArtifactKind.Spec), string.Join('\n', lines) + "\n");
    }

    /// <summary>
    /// Writes a plan whose proof section cites a given number of criteria.
    /// </summary>
    /// <param name="proofs">How many proof entries, numbered from one.</param>
    public void WritePlan(int proofs)
    {
        List<string> lines =
        [
            "---",
            "cycle: " + Cycle.Id,
            "tier: local",
            "---",
            string.Empty,
            "# a plan",
            string.Empty,
            "## Shape and departures",
            string.Empty,
            "No departure from the declared defaults.",
            string.Empty,
            "## Files",
            string.Empty,
            "| File | Change |",
            "|---|---|",
            "| `src/Thing.cs` | new |",
            string.Empty,
            "## Areas",
            string.Empty,
            "- none: `src/Thing.cs`",
            string.Empty,
            "## Proof",
            string.Empty,
        ];

        for (int number = 1; number <= proofs; number++)
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{number}. `Thing_does_the_thing_{number}` asserts it."));
        }

        lines.AddRange(
            string.Empty,
            "## Risk",
            string.Empty,
            "One file, reversible.",
            string.Empty,
            "## " + ArtifactSchema.OpenSection);

        WriteRaw(Cycle.PathOf(ArtifactKind.Plan), string.Join('\n', lines) + "\n");
    }

    /// <summary>
    /// Writes a normalised test summary in which the plan's named tests passed.
    /// </summary>
    /// <param name="proofs">How many of them, matching WritePlan.</param>
    /// <param name="failing">Which proof numbers should record a failure instead.</param>
    public void WriteTestSummary(int proofs, params int[] failing)
    {
        List<RecordedTest> tests = [];

        for (int number = 1; number <= proofs; number++)
        {
            tests.Add(new RecordedTest(
                string.Create(CultureInfo.InvariantCulture, $"Thing.Tests.Thing_does_the_thing_{number}"),
                failing.Contains(number) ? TestOutcome.Failed : TestOutcome.Passed,
                failing.Contains(number) ? "it did not" : null));
        }

        Directory.CreateDirectory(Cycle.EvidenceDirectory);

        WriteRaw(
            Path.Combine(Cycle.EvidenceDirectory, "tests.json"),
            TestSummaryReader.Write(new TestSummary(
                Cycle.Id.ToString(),
                DateTimeOffset.UnixEpoch,
                tests)));
    }

    /// <summary>
    /// Writes the coverage evidence a build records (D-103): by default, every changed line covered and the
    /// baseline held.
    /// </summary>
    /// <param name="changedCoverable">Coverable lines the change added.</param>
    /// <param name="changedCovered">Of those, the ones a test ran.</param>
    /// <param name="rate">The whole codebase's rate, as covered lines per thousand.</param>
    /// <param name="baseline">The baseline at the base commit, or null for the first measurement.</param>
    public void WriteCoverage(int changedCoverable = 10, int changedCovered = 10, int rate = 800, double? baseline = 0.8)
    {
        Directory.CreateDirectory(Cycle.EvidenceDirectory);

        WriteRaw(
            Path.Combine(Cycle.EvidenceDirectory, Sdlc.Core.Evidence.Coverage.SummaryFileName),
            Sdlc.Core.Evidence.Coverage.Write(new Sdlc.Core.Evidence.CoverageSummary(changedCoverable, changedCovered, 1000, rate, baseline)));
    }

    /// <summary>Writes a verify document with a given outcome.</summary>
    /// <param name="outcome">pass, blocked or escalated.</param>
    /// <param name="outcome">The outcome value, written raw so a test can quote it.</param>
    /// <param name="alsoInFrontmatter">
    /// Extra frontmatter lines, for the shapes a line scan used to mishandle -- a comment, or a block
    /// scalar whose text contains <c>outcome:</c>.
    /// </param>
    public void WriteVerify(string outcome, params string[] alsoInFrontmatter)
    {
        List<string> lines =
        [
            "---",
            "cycle: " + Cycle.Id,
            .. alsoInFrontmatter,
            "outcome: " + outcome,
            "---",
            string.Empty,
            "# a verify",
            string.Empty,
            "## Criteria",
            string.Empty,
        ];

        // Adjudicates every criterion the spec on disk actually states, rather than a fixed one. This
        // wrote a single entry for as long as nothing compared the two, and a verify that adjudicates
        // one of three criteria and records a pass is the exact shape `every criterion is adjudicated`
        // refuses -- so the fixture was building an invalid document and the suite could not see it.
        // Read rather than passed in, so a test that writes more criteria cannot drift from its verify.
        foreach (int number in AdjudicatedCriteria())
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{number}. Met. Thing_does_the_thing_{number} passed."));
        }

        lines.AddRange(string.Empty, "## " + ArtifactSchema.OpenSection);

        WriteRaw(Cycle.PathOf(ArtifactKind.Verify), string.Join('\n', lines) + "\n");
    }

    /// <summary>
    /// Writes a verify document that adjudicates only the criteria named, for the gap in between.
    /// </summary>
    /// <param name="outcome">The outcome value.</param>
    /// <param name="numbers">Which criteria to adjudicate. Anything the spec states and this omits is
    /// what `every criterion is adjudicated` refuses.</param>
    public void WriteVerifyAdjudicating(string outcome, params int[] numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);

        List<string> lines =
        [
            "---",
            "cycle: " + Cycle.Id,
            "outcome: " + outcome,
            "---",
            string.Empty,
            "# a verify",
            string.Empty,
            "## Criteria",
            string.Empty,
        ];

        foreach (int number in numbers)
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{number}. Met. Thing_does_the_thing_{number} passed."));
        }

        lines.AddRange(string.Empty, "## " + ArtifactSchema.OpenSection);

        WriteRaw(Cycle.PathOf(ArtifactKind.Verify), string.Join('\n', lines) + "\n");
    }

    /// <summary>
    /// The criterion numbers a verify document should adjudicate: whatever the spec on disk states.
    /// </summary>
    /// <remarks>
    /// Falls back to a single criterion where no spec has been written, which is the shape of the tests
    /// that write a verify alone to exercise the outcome key.
    /// </remarks>
    /// <returns>The numbers, in order.</returns>
    private IReadOnlyList<int> AdjudicatedCriteria()
    {
        string spec = Cycle.PathOf(ArtifactKind.Spec);

        if (!File.Exists(spec))
        {
            return [1];
        }

        IReadOnlyDictionary<int, string> criteria = ArtifactSections.NumberedItems(
            File.ReadAllText(spec),
            "Acceptance criteria");

        return criteria.Count == 0 ? [1] : [.. criteria.Keys.Order()];
    }

    /// <summary>Writes all three planning documents.</summary>
    public void WriteAllArtifacts()
    {
        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            WriteArtifact(kind);
        }
    }

    /// <summary>Writes an interrogation round that found nothing.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    public void WriteCleanRound(ArtifactKind kind, int round = 1, string? upstream = null) =>
        WriteRound(kind, round, findings: string.Empty, upstream);

    /// <summary>Writes a clean round that records the document it judged, as rounds have since D-101.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    public void WriteJudgedCleanRound(ArtifactKind kind, int round = 1) =>
        WriteRound(kind, round, findings: string.Empty, subject: HashOf(kind));

    /// <summary>Writes an interrogation round holding one open blocking finding.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    /// <param name="id">The finding's id.</param>
    /// <param name="cites">The constraint it cites.</param>
    /// <param name="heading">
    /// The cited rule's own line. A citation carries one beside the id, so a helper that omitted it
    /// would write rounds the reader rejects.
    /// </param>
    public void WriteBlockingRound(
        ArtifactKind kind,
        int round = 1,
        string id = "F_01",
        string cites = "CON_06",
        string heading = "a plan's proof is adequate to the criterion it claims to prove")
    {
        WriteRound(kind, round, string.Create(
            CultureInfo.InvariantCulture,
            $$"""
              {
                "id": "{{id}}",
                "severity": "blocking",
                "disposition": "open",
                "cites": { "id": "{{cites}}", "heading": "{{heading}}" },
                "statement": "something that must be answered.",
                "locus": "somewhere",
                "remedy": "answer it."
              }
              """));
    }

    /// <summary>Writes an interrogation round holding one non-blocking finding.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    /// <param name="id">The finding's id, which keeps its value across rounds.</param>
    /// <param name="cites">The constraint it cites, or null for one that cites nothing.</param>
    /// <param name="disposition">Where it has got to.</param>
    /// <param name="heading">The cited rule's own line, which a citation always carries.</param>
    public void WriteSuggestionRound(
        ArtifactKind kind,
        int round = 1,
        string id = "F_02",
        string? cites = "CON_12",
        string disposition = "open",
        string heading = "a criterion's check is one the solution's testing layers can run")
    {
        string citation = cites is null
            ? string.Empty
            : string.Create(
                CultureInfo.InvariantCulture,
                $"\"cites\": {{ \"id\": \"{cites}\", \"heading\": \"{heading}\" }},");

        WriteRound(kind, round, string.Create(
            CultureInfo.InvariantCulture,
            $$"""
              {
                "id": "{{id}}",
                "severity": "suggestion",
                "disposition": "{{disposition}}",
                {{citation}}
                "statement": "something worth doing that nothing forbids."
              }
              """));
    }

    /// <summary>Writes a round in which a finding has been answered.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    /// <param name="id">The finding's id, which keeps its value across rounds.</param>
    /// <param name="cites">
    /// The constraint it cites. It has to match the round that raised it: a relapse is read off the
    /// cited rule, so answering one rule a different rule had objected to records no transition at all.
    /// </param>
    public void WriteAnsweredRound(
        ArtifactKind kind,
        int round,
        string id = "F_01",
        string cites = "CON_06")
    {
        WriteRound(kind, round, string.Create(
            CultureInfo.InvariantCulture,
            $$"""
              {
                "id": "{{id}}",
                "severity": "blocking",
                "disposition": "answered",
                "cites": { "id": "{{cites}}", "heading": "the rule {{cites}} states, in one line" },
                "statement": "something that was answered."
              }
              """));
    }

    /// <summary>Writes a raw round, for cases the helpers do not cover.</summary>
    /// <param name="kind">The artifact interrogated.</param>
    /// <param name="round">The round number.</param>
    /// <param name="findings">The findings array's contents, without its brackets.</param>
    /// <param name="upstream">
    /// The upstream hash to record. Null records the real hash of the upstream on disk, which is what
    /// an interrogation does; passing a value is how a test makes a round look judged against an
    /// upstream that has since changed.
    /// </param>
    /// <param name="conflicts">
    /// The conflicts array's contents, without its brackets, or null to omit the key -- which is what a
    /// round with no conflict looks like, and the normal case.
    /// </param>
    /// <param name="release">The release that wrote the round, or null to omit it, as a round from before D-131.</param>
    /// <param name="at">When the round was recorded, or null for the fixed time every fixture shares.</param>
    public void WriteRound(
        ArtifactKind kind,
        int round,
        string findings,
        string? upstream = null,
        string? conflicts = null,
        string? release = null,
        string? subject = null,
        string? at = null)
    {
        Directory.CreateDirectory(Cycle.FindingsDirectory);

        // An intent has no upstream, so its rounds record none. Everything below it records the hash of
        // the document above as it stands when the round runs.
        string recorded = Cycle.UpstreamOf(kind) is { } above
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"\"upstream_sha256\": \"{upstream ?? HashOf(above)}\",")
            : string.Empty;

        File.WriteAllText(
            Cycle.FindingsPath(kind, round),
            string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                  {
                    "framework_version": "1.0.0",
                    "cycle": "{{Cycle.Id}}",
                    "artifact": "{{Cycle.NameOf(kind)}}.md",
                    {{recorded}}
                    "interrogated_at": "{{at ?? "2026-10-01T10:00:00Z"}}",
                    "round": {{round}},
                    {{(release is null ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"\"release\": \"{release}\","))}}
                    {{(subject is null ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"\"subject_sha256\": \"{subject}\","))}}
                    {{(conflicts is null ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"\"conflicts\": [{conflicts}],"))}}
                    "findings": [{{findings}}]
                  }
                  """));
    }

    /// <summary>
    /// Writes a file verbatim, for a shape the typed helpers deliberately cannot produce.
    /// </summary>
    /// <param name="path">Where to write it.</param>
    /// <param name="content">What to write.</param>
    public static void WriteRaw(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>The canonical hash of one artifact as it stands on disk.</summary>
    /// <param name="kind">The artifact.</param>
    /// <returns>Its hash, or a placeholder when it has not been written.</returns>
    public string HashOf(ArtifactKind kind)
    {
        string path = Cycle.PathOf(kind);
        return File.Exists(path)
            ? Sdlc.Core.Artifacts.ContentHash.Of(File.ReadAllText(path))
            : "0000000000000000000000000000000000000000000000000000000000000000";
    }

    /// <summary>Writes an approval ledger holding one decision.</summary>
    /// <param name="decision">The decision, as it is written in the file.</param>
    /// <param name="hashes">
    /// Each document's recorded hash. Null records the real hash of what is on disk, which is the
    /// normal case; passing a value is how a test makes a document look edited after approval.
    /// </param>
    /// <param name="reason">The reason, required on anything but an approval.</param>
    public void WriteApproval(
        string decision = "approved",
        IReadOnlyDictionary<ArtifactKind, string>? hashes = null,
        string? reason = null,
        IReadOnlyDictionary<ArtifactKind, Sdlc.Core.Approvals.RoundAnchor>? rounds = null)
    {
        List<string> lines =
        [
            "---",
            string.Create(CultureInfo.InvariantCulture, $"cycle: {Cycle.Id}"),
            "decisions:",
            string.Create(CultureInfo.InvariantCulture, $"  - decision: {decision}"),
            "    by: Peter Almanzar",
            "    at: 2026-10-01T12:00:00Z",
            "    hashes:",
        ];

        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            string hash = hashes is not null && hashes.TryGetValue(kind, out string? given)
                ? given
                : Sdlc.Core.Artifacts.ContentHash.Of(File.ReadAllText(Cycle.PathOf(kind)));

            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"      {Cycle.FileNameOf(kind)}: {hash}"));
        }

        if (rounds is not null)
        {
            lines.Add("    rounds:");

            foreach ((ArtifactKind kind, Sdlc.Core.Approvals.RoundAnchor anchor) in rounds)
            {
                lines.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"      {Cycle.FileNameOf(kind)}: {{ round: {anchor.Round}, sha256: {anchor.Sha256} }}"));
            }
        }

        if (reason is not null)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"    reason: {reason}"));
        }

        lines.Add("---");

        File.WriteAllText(Cycle.ApprovalPath, string.Join('\n', lines) + "\n");
    }

    /// <summary>Records that the cycle was abandoned, with a reason, as a person would.</summary>
    public void Abandon() => File.WriteAllText(
        Cycle.AbandonedPath,
        string.Create(
            CultureInfo.InvariantCulture,
            $"---\ncycle: {Cycle.Id}\nby: Peter Almanzar\nat: 2026-10-01T12:00:00Z\n---\n\n# Why this cycle stopped\n\nSuperseded by a narrower intent.\n"));

    /// <summary>Writes the solution document.</summary>
    /// <param name="origin">Where the code came from.</param>
    /// <param name="legacyProfile">
    /// A <c>profile</c> line, as a solution adopted before the declared stack listed its own rules may
    /// still carry. Nothing reads it. Null writes the three keys adoption writes now.
    /// </param>
    /// <param name="approval">An <c>approval</c> line's value, or null to leave the key out.</param>
    /// <param name="coverageFloor">A <c>coverage_floor</c> line's value, or null to leave the key out.</param>
    public void WriteSolution(SolutionOrigin origin, string? legacyProfile = null, string? approval = null, string? coverageFloor = null) => WriteRaw(
        SolutionDocument.PathIn(Root),
        string.Create(
            CultureInfo.InvariantCulture,
            $"---\n{(legacyProfile is null ? string.Empty : "profile: " + legacyProfile + "\n")}origin: {SolutionDocument.NameOf(origin)}\n{(approval is null ? string.Empty : "approval: " + approval + "\n")}{(coverageFloor is null ? string.Empty : "coverage_floor: " + coverageFloor + "\n")}---\n\n# a solution\n"));


    /// <summary>
    /// Places a declared stack, as a person would by renaming a draft.
    /// </summary>
    /// <param name="text">
    /// What the file holds. Null is the framework's default: its rows, and every shipped stack rule on.
    /// </param>
    public void WriteTechStack(string? text = null) => WriteRaw(
        Path.Combine(Root, Cycle.SdlcDirectoryName, Cycle.TechStackFileName),
        text ?? Sdlc.Core.Init.Templates.TechStack());

    /// <summary>
    /// Writes a solution constraints file holding the numbered constraints given.
    /// </summary>
    /// <remarks>
    /// Takes the numbers rather than a count, so a test can leave a gap -- which is the case that
    /// matters, because a gap is the record of a removed constraint rather than a free id.
    /// </remarks>
    /// <param name="numbers">The LOC_ numbers to write.</param>
    public void WriteSolutionConstraints(params int[] numbers)
    {
        List<string> lines = ["# This solution's own constraints", string.Empty];

        foreach (int number in numbers)
        {
            lines.AddRange(
                string.Create(CultureInfo.InvariantCulture, $"## LOC_{number:00} — rule {number}"),
                string.Empty,
                "**Applies to:** a plan, at approval.",
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"**Forbids:** something {number} rules out."),
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"**Why:** the cost rule {number} avoids."),
                string.Empty);
        }

        WriteRaw(
            Path.Combine(Root, Cycle.SdlcDirectoryName, "constraints.md"),
            string.Join('\n', lines));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                // Git writes its objects read-only, and a workspace a test committed in holds some.
                foreach (string file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(Root, recursive: true);
            }
        }
        catch (IOException)
        {
            // A scratch directory left behind under the temp path is not worth failing a test over.
        }
    }
}
