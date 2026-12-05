using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core.Chain;
using Sdlc.Core.Cycles;

namespace Sdlc.Tests;

/// <summary>
/// The non-bypassable layer: what a pull-request check re-establishes from the repository.
/// </summary>
/// <remarks>
/// This is the only one of the three enforcement layers that is a guarantee, so the tests that matter
/// are the ones asserting it cannot be talked round -- and the one asserting it does not claim more than
/// it proves, because a check that overstated itself would stop a team looking for what it was not
/// providing.
/// </remarks>
[TestClass]
public sealed class VerifyChainTests
{
    [TestMethod]
    public void A_build_from_a_slicings_admission_carries_its_siblings_plans_and_nothing_judges_them_as_its_change()
    {
        // A build of one cycle in a slicing starts from slices/sandbox-<id>/plan, which holds every approved cycle the
        // sandbox admitted, so its pull request carries the siblings' planning paperwork too. That is admission, not
        // change: what admit composed is what the gate let through, and the siblings' documents are each judged by
        // their own cycle. The change's readers and the declared-files comparison never see them, because both leave
        // .sdlc/ out (D-187).
        Assert.IsTrue(CycleId.TryParse("20260929_1500_00", out CycleId? parsed));
        CycleId sibling = parsed.Value;
        string plan = ".sdlc/cycles/" + sibling + "/plan.md";

        Assert.IsTrue(Sdlc.Core.Evidence.DeclaredFiles.IsFrameworkOwned(plan), "A sibling's plan would be judged as this change.");
        Assert.IsTrue(VerifyChain.AdmitsAsPlan(sibling, [plan, ".sdlc/cycles/" + sibling + "/approval.md"]), "A sibling's paperwork is not read as planning.");
    }

    [TestMethod]
    public async Task A_complete_approved_cycle_holds()
    {
        using CycleWorkspace workspace = Sound();

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsTrue(verdict.Holds, Describe(verdict));
    }

    [TestMethod]
    public async Task Evidence_git_ignores_breaks_the_chain_and_names_the_file()
    {
        // D-161. The local check read coverage.json from the working tree and passed; a pattern in the
        // solution's ignore file had left it out of the commit, so the pipeline's checkout had none.
        using CycleWorkspace workspace = Sound();
        string coverage = $".sdlc/cycles/{workspace.Cycle.Id}/evidence/coverage.json";

        VerifyChain.Response verdict = await Check(workspace, new FakeRepository { IgnoredPaths = [coverage] }, ["src/Thing.cs"]);
        VerifyChain.ChainCheck committed = verdict.Checks.Single(check => check.Name == "git commits the evidence");

        Assert.IsFalse(committed.Passed);
        StringAssert.Contains(committed.Detail, coverage);
        StringAssert.Contains(committed.Detail, "git check-ignore -v");

        Assert.IsTrue((await Check(workspace, new FakeRepository(), ["src/Thing.cs"])).Checks.Single(check => check.Name == "git commits the evidence").Passed);
    }

    [TestMethod]
    public async Task A_cycle_with_no_directory_says_there_is_no_chain_rather_than_listing_checks()
    {
        using var workspace = CycleWorkspace.Create();
        Assert.IsTrue(CycleId.TryParse("20991231_2359_59", out CycleId? absent));

        using var gate = Gate.For(workspace.Root);

        Result<VerifyChain.Response> result = await gate
            .Send<VerifyChain.Query, VerifyChain.Response>(new VerifyChain.Query(absent.Value));

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.Value.Holds);
        Assert.AreEqual(
            1,
            result.Value.Checks.Count,
            "Five failing checks about a cycle that does not exist is five times the noise of one.");
    }

    [TestMethod]
    public async Task Every_failing_check_is_reported_rather_than_the_first()
    {
        // A pull request sent back once with three problems costs less than three round trips, and the
        // checks are independent of each other.
        using CycleWorkspace workspace = Sound();
        File.Delete(workspace.Cycle.ApprovalPath);
        workspace.WriteVerify(outcome: "blocked");

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsTrue(verdict.Failures.Count >= 2, Describe(verdict));
        Assert.IsTrue(
            verdict.Failures.Any(check => check.Name.Contains("gate", StringComparison.Ordinal)),
            Describe(verdict));
        Assert.IsTrue(
            verdict.Failures.Any(check => check.Name.Contains("verified", StringComparison.Ordinal)),
            Describe(verdict));
    }

    [TestMethod]
    public async Task A_criterion_added_after_the_plan_has_no_proof_and_fails()
    {
        using CycleWorkspace workspace = Sound();
        workspace.WriteSpec(criteria: 4);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proof = verdict.Checks.Single(check => check.Name.Contains("proof", StringComparison.Ordinal));

        Assert.IsFalse(proof.Passed, proof.Detail);
        StringAssert.Contains(proof.Detail, "criteria with no proof: 4");
    }

    [TestMethod]
    public async Task A_proof_citing_a_criterion_the_spec_no_longer_has_fails()
    {
        // The other direction, and the one easier to miss: a criterion deleted or renumbered after the
        // plan was written leaves a proof that looks complete and is proving something else.
        using CycleWorkspace workspace = Sound();
        workspace.WriteSpec(criteria: 2);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proof = verdict.Checks.Single(check => check.Name.Contains("proof", StringComparison.Ordinal));

        Assert.IsFalse(proof.Passed, proof.Detail);
        StringAssert.Contains(proof.Detail, "the spec does not have: 3");
    }

    [TestMethod]
    public async Task A_spec_with_no_numbered_criteria_fails_rather_than_passing_vacuously()
    {
        // Comparing two empty sets succeeds, which would make a spec asserting nothing the easiest spec
        // to get through the chain.
        using CycleWorkspace workspace = Sound();
        workspace.WriteSpec(criteria: 0);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proof = verdict.Checks.Single(check => check.Name.Contains("proof", StringComparison.Ordinal));

        Assert.IsFalse(proof.Passed, proof.Detail);
        StringAssert.Contains(proof.Detail, "cannot be met");
    }

    [TestMethod]
    [DataRow("blocked")]
    [DataRow("escalated")]
    public async Task Only_a_pass_merges(string outcome)
    {
        using CycleWorkspace workspace = Sound();
        workspace.WriteVerify(outcome);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck verified = verdict.Checks.Single(check => check.Name.Contains("verified", StringComparison.Ordinal));

        Assert.IsFalse(verified.Passed);
        StringAssert.Contains(verified.Detail, outcome);
    }

    [TestMethod]
    [DataRow("\"pass\"", DisplayName = "quoted")]
    [DataRow("PASS", DisplayName = "upper case")]
    public async Task A_pass_the_schema_accepts_is_a_pass_to_the_chain(string outcome)
    {
        // A quoted scalar is valid YAML and ArtifactSchema accepted it, while the chain check compared
        // the raw text after `outcome:` and saw the quotes. So a legitimately passing cycle could not
        // merge, and `pr-ready` read the outcome through the same check and agreed with the wrong
        // answer. Both now go through Frontmatter.Key. F-06. The quoted row holds that the chain still
        // asks that reader, whose own cases -- quotes, padding, comments, block scalars -- are
        // FrontmatterTests'; the upper-case one is the chain's comparison, not the reader's.
        using CycleWorkspace workspace = Sound();
        workspace.WriteVerify(outcome);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck verified = verdict.Checks
            .Single(check => check.Name.Contains("verified", StringComparison.Ordinal));

        Assert.IsTrue(verified.Passed, verified.Detail);
    }

    [TestMethod]
    public async Task A_missing_verify_document_fails_the_chain_without_also_failing_the_outcome()
    {
        // One problem reported once. A missing document that also failed the outcome check would read as
        // two defects and send somebody looking for the second.
        using CycleWorkspace workspace = Sound();
        File.Delete(workspace.Cycle.PathOf(ArtifactKind.Verify));

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsFalse(verdict.Holds);
        Assert.IsFalse(
            verdict.Checks.Any(check => check.Name.Contains("verified", StringComparison.Ordinal)),
            Describe(verdict));
    }

    [TestMethod]
    public async Task A_stale_round_fails_the_chain_even_though_every_hash_matches()
    {
        // The case the three approval hashes cannot catch: they prove three documents were approved, not
        // that the spec was derived from this intent.
        using CycleWorkspace workspace = Sound();
        workspace.WriteArtifact(ArtifactKind.Intent, "a different problem entirely");
        workspace.WriteApproval();

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck gate = verdict.Checks.Single(check => check.Name.Contains("gate", StringComparison.Ordinal));

        Assert.IsFalse(gate.Passed);
        StringAssert.Contains(gate.Detail, "StaleRound");
    }

    [TestMethod]
    public async Task A_criterion_the_verify_does_not_adjudicate_breaks_the_chain()
    {
        // The exit D-03 names, pointed at the one artifact CON_14 does not cover. A criterion whose
        // proof did not reach is recorded under `## Open` as a limit of the proof rather than
        // adjudicated as unmet, and before this check every other one still passed: the plan has its
        // proof entry, the hashes match, the rounds are current and the outcome says pass. CON_08 does
        // not reach it either -- it governs claims in the criteria section, not absences recorded
        // elsewhere -- and verify is the last judgement before the pull request, so nothing downstream catches
        // what D-27 assumes something will.
        using CycleWorkspace workspace = Sound();

        workspace.WriteVerifyAdjudicating("pass", 1, 2);

        VerifyChain.Response response = await Check(workspace);

        VerifyChain.ChainCheck adjudicated = response.Checks.Single(check => check.Name == "every criterion is adjudicated");

        Assert.IsFalse(adjudicated.Passed, adjudicated.Detail);
        StringAssert.Contains(adjudicated.Detail, "3", "The refusal has to name which criterion.");
        StringAssert.Contains(
            adjudicated.Detail,
            "not moved to '## Open'",
            "And say what the author should have done instead, or it reads as a format complaint.");
    }

    [TestMethod]
    public async Task A_verify_that_adjudicates_every_criterion_holds()
    {
        // The other half, and the one that matters for whether this check is safe to put in the
        // non-bypassable layer: a verify doing its job must not be refused by it.
        using CycleWorkspace workspace = Sound();

        VerifyChain.Response response = await Check(workspace);

        VerifyChain.ChainCheck adjudicated = response.Checks.Single(check => check.Name == "every criterion is adjudicated");

        Assert.IsTrue(adjudicated.Passed, adjudicated.Detail);
        StringAssert.Contains(adjudicated.Detail, "3 criteria");
    }

    [TestMethod]
    public async Task The_chain_says_what_it_cannot_prove_even_when_it_holds()
    {
        // Stated on a pass rather than only on a failure: a team reads this at the moment they are
        // deciding how much the green tick was worth.
        using CycleWorkspace workspace = Sound();

        string rendered = ChainRenderer.Render(await Check(workspace));

        StringAssert.Contains(rendered, "The chain holds.");
        StringAssert.Contains(rendered, "cannot prove a second person approved");
        StringAssert.Contains(rendered, "Code-owner review");
    }

    [TestMethod]
    public async Task The_rendered_report_is_ascii_and_names_every_failure_at_the_end()
    {
        // A pipeline log is read in a web view, truncated from the top, and not reliably UTF-8.
        using CycleWorkspace workspace = Sound();
        workspace.WriteVerify(outcome: "blocked");

        string rendered = ChainRenderer.Render(await Check(workspace));

        Assert.IsTrue(rendered.All(char.IsAscii), rendered);
        StringAssert.Contains(rendered, "The chain does not hold.");
        Assert.IsTrue(
            rendered.LastIndexOf("the change was verified", StringComparison.Ordinal)
            > rendered.IndexOf("the change was verified", StringComparison.Ordinal),
            "A failure named only at the top is lost in a truncated log.");
    }

    [TestMethod]
    public async Task A_deleted_findings_directory_fails_the_chain()
    {
        // The layer the promise rests on. verify-chain delegates the gate to ApprovalGate's handler,
        // so F-04's two holes were holes here too: moving findings/ aside left the chain holding and
        // `pr-ready` saying the cycle was verified. Asserted here as well as at the gate, because this
        // is the check nothing can get past.
        using CycleWorkspace workspace = Sound();

        Assert.IsTrue((await Check(workspace)).Holds, "The chain holds to start with.");

        Directory.Delete(workspace.Cycle.FindingsDirectory, recursive: true);

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsFalse(verdict.Holds, Describe(verdict));
    }

    [TestMethod]
    public async Task A_round_file_damaged_to_nothing_fails_the_chain()
    {
        using CycleWorkspace workspace = Sound();
        await File.WriteAllTextAsync(
            workspace.Cycle.FindingsPath(ArtifactKind.Spec, 1),
            "{}",
            TestContext.CancellationToken);

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsFalse(verdict.Holds, Describe(verdict));
    }

    /// <summary>The test context, for the cancellation token the analysers require to be passed on.</summary>
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("dependabot/nuget/Serilog-4.1.0")]
    [DataRow("revert-1234-bad-merge")]
    [DataRow("hotfix/prod-down")]
    [DataRow("main")]
    public void A_branch_that_is_not_a_cycle_is_told_so_as_a_verdict(string reference)
    {
        // The pipeline hands github.head_ref in on every pull request, so this command meets branches
        // nobody opened as a cycle. It used to report them as a malformed argument, which on a bot's
        // pull request reads as a misconfigured tool -- and the response to a misconfigured tool is to
        // delete the step, which is the only layer nobody can bypass. D-45, F-28.
        string rendered = ChainRenderer.RenderUngoverned(reference);

        StringAssert.Contains(rendered, reference, "A reader has to see which branch this was about.");
        StringAssert.Contains(rendered, "no chain", "It says what is wrong in governance terms.");
        StringAssert.Contains(rendered, "branch policy", "And names the exemption that is a decision.");
        StringAssert.Contains(
            rendered,
            "not the same as deleting this step",
            "The one response that must not look equivalent is deleting the check.");

        Assert.IsFalse(
            rendered.Contains("is not a cycle id. They are written", StringComparison.Ordinal),
            "That is the usage complaint this replaces.");

        Assert.IsTrue(rendered.All(char.IsAscii), rendered);
    }

    [TestMethod]
    [DataRow("2026-10-01T10:00:00Z", false)]
    [DataRow("2026-10-04T10:00:00Z", true)]
    public async Task After_a_reopen_the_verdict_has_to_follow_the_approval_that_stands(string verifiedAt, bool holds)
    {
        // A reopen leaves the evidence and the verdict in place while the documents change; a verdict
        // judged before the new approval adjudicated documents nobody approves any more.
        using CycleWorkspace workspace = Sound();
        string hashes = string.Join('\n', Cycle.PlanningDocuments.Select(kind =>
            $"      {Cycle.FileNameOf(kind)}: {workspace.HashOf(kind)}"));
        CycleWorkspace.WriteRaw(workspace.Cycle.ApprovalPath, $"""
            ---
            cycle: {workspace.Cycle.Id}
            decisions:
              - decision: approved
                by: Peter Almanzar
                at: 2026-10-01T09:00:00Z
                hashes:
            {hashes}
              - decision: reopened
                by: Peter Almanzar
                at: 2026-10-02T09:00:00Z
                hashes:
            {hashes}
                reason: the plan draws its own tables.
              - decision: approved
                by: Peter Almanzar
                at: 2026-10-03T09:00:00Z
                hashes:
            {hashes}
            ---

            """);
        CycleWorkspace.WriteRaw(workspace.Cycle.FindingsPath(ArtifactKind.Verify, 1), $$"""
            { "framework_version": "1.0.0", "cycle": "{{workspace.Cycle.Id}}", "artifact": "verify.md",
              "upstream_sha256": "{{workspace.HashOf(ArtifactKind.Plan)}}", "interrogated_at": "{{verifiedAt}}",
              "round": 1, "findings": [] }
            """);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck follows = verdict.Checks.Single(check => check.Name == "the verdict follows the approval that stands");
        Assert.AreEqual(holds, follows.Passed, follows.Detail);
    }

    [TestMethod]
    public async Task A_cycle_that_followed_its_plan_is_asked_nothing_about_deviations()
    {
        using CycleWorkspace workspace = Sound();

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsFalse(verdict.Checks.Any(check => check.Name.Contains("deviation", StringComparison.Ordinal)), Describe(verdict));
    }

    [TestMethod]
    [DataRow(null, null, DisplayName = "recorded")]
    [DataRow(true, null, DisplayName = "accepted before D-181")]
    [DataRow(false, "Fix the fixture instead.", DisplayName = "declined before D-181")]
    public async Task Nothing_waits_for_a_deviation_to_be_answered_before_the_pull_request(bool? accepted, string? note)
    {
        // D-181: the pull request leads with the deviations and merging it accepts them, so the check asks only
        // that each is sound. An answer from before D-181 is still read, and changes nothing here.
        using CycleWorkspace workspace = Sound();
        string sha = Deviate(workspace);

        if (accepted is { } answer)
        {
            AnswerDeviation(workspace, sha, answer, note);
        }

        VerifyChain.Response verdict = await Check(workspace);

        Assert.IsFalse(verdict.Checks.Any(check => check.Name == "every deviation is answered"), Describe(verdict));
        Assert.IsFalse(verdict.Checks.Any(check => check.Name == "the verdict follows the deviations declined"), Describe(verdict));
        Assert.IsTrue(verdict.Checks.Single(check => check.Name == "the deviations are sound").Passed, Describe(verdict));
    }

    [TestMethod]
    public async Task A_criterion_the_build_narrowed_on_its_own_is_refused()
    {
        // D-179: what done means is the spec's, and a deviation never changes it.
        using CycleWorkspace workspace = Sound();
        CycleWorkspace.WriteRaw(Sdlc.Core.Deviations.DeviationsFile.PathOf(workspace.Cycle), $"""
            ## DEV_01 — Criterion 1 is narrowed to the happy path

            Kind: criterion
            Departs from: spec.md, Acceptance criteria
            > cycle: {workspace.Cycle.Id}
            Blocker: the failure path cannot be reached in the test host
            Deviation: only the happy path is proved.
            Why: the host has no way to fail.
            Successor: failure-path — the rest of criterion 1

            """);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck sound = verdict.Checks.Single(check => check.Name == "the deviations are sound");
        Assert.IsFalse(sound.Passed);
        StringAssert.Contains(sound.Detail, "never changes what done means");
    }

    private static string Deviate(CycleWorkspace workspace)
    {
        CycleWorkspace.WriteRaw(Sdlc.Core.Deviations.DeviationsFile.PathOf(workspace.Cycle), $"""
            ## DEV_01 — A file the plan did not declare is changed

            Kind: plan
            Departs from: plan.md, Files
            > cycle: {workspace.Cycle.Id}
            Blocker: a test fails two runs in three
            Deviation: another file is changed too.
            Why: the fault is there.

            """);

        return Sdlc.Core.Deviations.DeviationsFile.Parse(
            File.ReadAllText(Sdlc.Core.Deviations.DeviationsFile.PathOf(workspace.Cycle)),
            "deviations.md").Value.Single().Sha256;
    }

    private static void AnswerDeviation(CycleWorkspace workspace, string sha, bool accepted, string? note)
    {
        string ledger = File.ReadAllText(workspace.Cycle.ApprovalPath).TrimEnd();
        CycleWorkspace.WriteRaw(
            workspace.Cycle.ApprovalPath,
            ledger[..^3]
                + "  - decision: deviations\n    by: Peter Almanzar\n    at: 2026-10-02T12:00:00Z\n    deviations:\n"
                + $"      - id: DEV_01\n        sha256: {sha}\n        accepted: {(accepted ? "true" : "false")}\n        note: \"{note}\"\n---\n");
    }

    [TestMethod]
    [DataRow(true, true, DisplayName = "a round over the old hash, on a checkout holding the log")]
    [DataRow(false, false, DisplayName = "a round over the new hash, on a clean checkout without it")]
    public async Task The_build_log_is_out_of_the_evidence_hash_and_a_round_over_the_old_one_still_holds(
        bool withBuildLog,
        bool logCommitted)
    {
        // The build log is not committed (D-92), so the pull-request check, on a clean checkout, could
        // never match a hash over it. A round recorded before it left the hash read a cycle that committed
        // its log, so that round is recomputed under the old reading rather than sent back.
        using CycleWorkspace workspace = Sound();
        string log = Path.Combine(workspace.Cycle.EvidenceDirectory, Sdlc.Core.Evidence.RecordEvidence.BuildLogFileName);
        CycleWorkspace.WriteRaw(log, "Build succeeded.");

        string? judged = await Sdlc.Core.Findings.RecordRound.EvidenceHash(
            workspace.Cycle,
            CancellationToken.None,
            withBuildLog,
            withCoverage: !withBuildLog);
        WriteVerifyRound(workspace, judged!);

        if (!logCommitted)
        {
            File.Delete(log);
        }

        VerifyChain.Response verdict = await Check(workspace);
        VerifyChain.ChainCheck read = verdict.Checks.Single(check => check.Name == "the verify was judged against this evidence");

        Assert.IsTrue(read.Passed, read.Detail);
    }

    [TestMethod]
    public async Task A_round_over_the_hash_before_coverage_joined_it_still_holds_and_replaced_coverage_does_not()
    {
        // D-161. The coverage summary joined the hash when the adjudicator began reading it. A round recorded
        // before is recomputed without it; a round recorded after notices coverage recorded again.
        using CycleWorkspace workspace = Sound();
        workspace.WriteCoverage();

        string? before = await Sdlc.Core.Findings.RecordRound.EvidenceHash(workspace.Cycle, CancellationToken.None, withCoverage: false);
        WriteVerifyRound(workspace, before!);
        Assert.IsTrue((await Check(workspace)).Checks.Single(check => check.Name == "the verify was judged against this evidence").Passed);

        string? after = await Sdlc.Core.Findings.RecordRound.EvidenceHash(workspace.Cycle, CancellationToken.None);
        Assert.AreNotEqual(before, after, "The coverage summary is in the hash.");
        WriteVerifyRound(workspace, after!);
        workspace.WriteCoverage(rate: 700);

        VerifyChain.ChainCheck read = (await Check(workspace)).Checks.Single(check => check.Name == "the verify was judged against this evidence");
        Assert.IsFalse(read.Passed, read.Detail);
    }

    [TestMethod]
    [DataRow(8, true, DisplayName = "eight characters, as the pull-request check's clone shortened them")]
    [DataRow(9, true, DisplayName = "nine characters, as a working copy shortened them")]
    [DataRow(9, false, DisplayName = "nine characters, from before the proofs' sources joined the hash")]
    public async Task A_round_over_a_patch_whose_object_ids_its_clone_shortened_still_holds(int length, bool withSources)
    {
        // D-244. The patch now carries object ids in full. A round recorded before hashed them as its own clone
        // shortened them, which depends on how many objects that clone held, so it is recomputed at each length.
        using CycleWorkspace workspace = Sound();
        CycleWorkspace.WriteRaw(Path.Combine(workspace.Cycle.EvidenceDirectory, Sdlc.Core.Evidence.RecordEvidence.BaseFileName), "base\n");
        CycleWorkspace.WriteRaw(Path.Combine(workspace.Cycle.EvidenceDirectory, Sdlc.Core.Evidence.RecordEvidence.HeadFileName), "head\n");
        FakeRepository repository = new()
        {
            CommittedPatch = "diff --git a/src/Thing.cs b/src/Thing.cs\nindex 1234567890" + new string('a', 30) + "..fedcba9876" + new string('b', 30) + " 100644\n",
        };

        string? judged = await Sdlc.Core.Findings.RecordRound.EvidenceHash(
            workspace.Cycle,
            CancellationToken.None,
            repository: repository,
            root: workspace.Root,
            withSources: withSources,
            shortenedTo: length);
        WriteVerifyRound(workspace, judged!);
        VerifyChain.ChainCheck read = (await Check(workspace, repository, ["src/Thing.cs"]))
            .Checks.Single(check => check.Name == "the verify was judged against this evidence");
        Assert.IsTrue(read.Passed, read.Detail);

        repository.CommittedPatch = repository.CommittedPatch.Replace("index 1234567", "index 7654321", StringComparison.Ordinal);
        read = (await Check(workspace, repository, ["src/Thing.cs"]))
            .Checks.Single(check => check.Name == "the verify was judged against this evidence");
        Assert.IsFalse(read.Passed, "A patch that differs inside the shortened ids is another change: " + read.Detail);
    }

    [TestMethod]
    public async Task A_round_over_another_run_still_fails_under_either_reading()
    {
        using CycleWorkspace workspace = Sound();
        CycleWorkspace.WriteRaw(
            Path.Combine(workspace.Cycle.EvidenceDirectory, Sdlc.Core.Evidence.RecordEvidence.BuildLogFileName),
            "Build succeeded.");
        WriteVerifyRound(workspace, new string('a', 64));

        VerifyChain.Response verdict = await Check(workspace);
        VerifyChain.ChainCheck read = verdict.Checks.Single(check => check.Name == "the verify was judged against this evidence");

        Assert.IsFalse(read.Passed, read.Detail);
        StringAssert.Contains(read.Detail, "Interrogate the verify again");
    }

    [TestMethod]
    [DataRow(false, "changed only after", DisplayName = "placed after the verify")]
    [DataRow(true, "changed before", DisplayName = "changed before the verify")]
    public async Task When_the_rule_files_changed_against_the_verify_is_reported_and_never_refused(
        bool changedBeforeVerify,
        string says)
    {
        // A person changes these files inside a cycle for reasons of their own -- the stack
        // row a plan calls for, a decision amended mid-build -- and git cannot tell the two apart. So the
        // order is said, and the chain holds either way (D-113). One real solution's second cycle did both.
        using CycleWorkspace workspace = Sound();
        FakeRepository repository = Placing(workspace, changedBeforeVerify ? [".sdlc/decisions.md", "src/Thing.cs"] : ["src/Thing.cs"]);

        VerifyChain.Response verdict = await Check(workspace, repository, [".sdlc/decisions.md", "src/Thing.cs"]);
        VerifyChain.ChainCheck order = verdict.Checks.Single(check => check.Name.Contains("records it carries", StringComparison.Ordinal));

        Assert.IsTrue(order.Passed, order.Detail);
        StringAssert.Contains(order.Detail, ".sdlc/decisions.md " + says);
    }

    [TestMethod]
    public async Task Records_with_no_verify_written_say_the_order_cannot_be_shown()
    {
        using CycleWorkspace workspace = Sound();
        FakeRepository repository = new() { Committed = [] };

        VerifyChain.Response verdict = await Check(workspace, repository, [".sdlc/constraints.md"]);
        VerifyChain.ChainCheck order = verdict.Checks.Single(check => check.Name.Contains("records it carries", StringComparison.Ordinal));

        Assert.IsTrue(order.Passed, order.Detail);
        StringAssert.Contains(order.Detail, "no commit wrote");
    }

    [TestMethod]
    public async Task A_pull_request_that_places_no_record_says_nothing_about_them()
    {
        using CycleWorkspace workspace = Sound();
        FakeRepository repository = Placing(workspace, ["src/Thing.cs"]);

        VerifyChain.Response verdict = await Check(workspace, repository, ["src/Thing.cs"]);

        Assert.IsFalse(verdict.Checks.Any(check => check.Name.Contains("records it carries", StringComparison.Ordinal)), Describe(verdict));
    }

    private static FakeRepository Placing(CycleWorkspace workspace, IReadOnlyList<string> beforeVerify)
    {
        FakeRepository repository = new() { Committed = beforeVerify };
        repository.Touched["HEAD:.sdlc/cycles/" + workspace.Cycle.Id + "/verify.md"] =
            ("0f1e2d3c4b5a69788796a5b4c3d2e1f00f1e2d3c", DateTimeOffset.UnixEpoch);
        return repository;
    }

    private static async Task<VerifyChain.Response> Check(
        CycleWorkspace workspace,
        FakeRepository repository,
        IReadOnlyList<string> changed)
    {
        using var gate = Gate.For(
            workspace.Root,
            services => services.AddSingleton<Sdlc.Core.Git.IRepository>(repository));

        Result<VerifyChain.Response> result = await gate
            .Send<VerifyChain.Query, VerifyChain.Response>(new VerifyChain.Query(workspace.Cycle.Id, changed, "base"));

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private static void WriteVerifyRound(CycleWorkspace workspace, string evidence) =>
        CycleWorkspace.WriteRaw(
            workspace.Cycle.FindingsPath(ArtifactKind.Verify, 1),
            $$"""
              {
                "framework_version": "1.0.0",
                "cycle": "{{workspace.Cycle.Id}}",
                "artifact": "verify.md",
                "upstream_sha256": "{{workspace.HashOf(ArtifactKind.Plan)}}",
                "evidence_sha256": "{{evidence}}",
                "interrogated_at": "2026-10-01T10:00:00Z",
                "round": 1,
                "findings": []
              }
              """);

    private static CycleWorkspace Sound()
    {
        var workspace = CycleWorkspace.Create();

        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.WriteSpec(criteria: 3);
        workspace.WritePlan(proofs: 3);
        workspace.WriteVerify(outcome: "pass");
        workspace.WriteTestSummary(proofs: 3);
        workspace.WriteCoverage();

        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            workspace.WriteCleanRound(kind);
        }

        workspace.WriteApproval();
        return workspace;
    }

    [TestMethod]
    public async Task A_proof_whose_named_test_failed_fails_the_chain()
    {
        // This is the check that blocks. A proof entry existing is bookkeeping; the criterion is met when
        // the test it names passed, read from the evidence rather than from anything verify claims.
        using CycleWorkspace workspace = Sound();
        workspace.WriteTestSummary(proofs: 3, failing: 2);

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proven = verdict.Checks.Single(check => check.Name.Contains("named test", StringComparison.Ordinal));

        Assert.IsFalse(proven.Passed, proven.Detail);
        StringAssert.Contains(proven.Detail, "proof 2");
    }

    [TestMethod]
    public async Task A_chain_with_no_test_summary_at_all_fails_rather_than_passing()
    {
        // A proof nothing ran is not a proof, and a chain that held without one would mean "approved"
        // rather than "met".
        using CycleWorkspace workspace = Sound();
        File.Delete(Path.Combine(workspace.Cycle.EvidenceDirectory, "tests.json"));

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proven = verdict.Checks.Single(check => check.Name.Contains("named test", StringComparison.Ordinal));

        Assert.IsFalse(proven.Passed);
        StringAssert.Contains(proven.Detail, "rather than 'met'");
    }

    [TestMethod]
    public async Task A_proof_that_names_no_test_is_reported_rather_than_skipped()
    {
        // "Covered by the integration suite" commits to nothing a reader can check, which is the shape an
        // inadequate proof takes when it is written in good faith.
        using CycleWorkspace workspace = Sound();

        string plan = workspace.Cycle.PathOf(ArtifactKind.Plan);
        string text = await File.ReadAllTextAsync(plan);

        CycleWorkspace.WriteRaw(
            plan,
            text.Replace(
                "3. `Thing_does_the_thing_3` asserts it.",
                "3. Covered by the integration suite.",
                StringComparison.Ordinal));

        VerifyChain.Response verdict = await Check(workspace);

        VerifyChain.ChainCheck proven = verdict.Checks.Single(check => check.Name.Contains("named test", StringComparison.Ordinal));

        Assert.IsFalse(proven.Passed, proven.Detail);
        StringAssert.Contains(proven.Detail, "proof 3 names no test");
    }

    [TestMethod]
    public async Task A_plan_alone_is_admitted_without_a_verify()
    {
        // D-87: a plan reaches the integration branch before it is built, so its pull request has no
        // verify to show. Held to everything a plan can be held to, and nothing a build produces.
        using CycleWorkspace workspace = Planned();

        VerifyChain.Response verdict = await Check(workspace, PlanningPaths(workspace));

        Assert.IsTrue(verdict.Admission, Describe(verdict));
        Assert.IsTrue(verdict.Holds, Describe(verdict));
        Assert.IsFalse(
            verdict.Checks.Any(check => check.Name.Contains("verified", StringComparison.Ordinal)),
            "The admission check asks for no verify: " + Describe(verdict));
    }

    [TestMethod]
    public async Task A_plan_admitted_without_an_approval_does_not_hold()
    {
        using CycleWorkspace workspace = Planned();
        File.Delete(workspace.Cycle.ApprovalPath);

        VerifyChain.Response verdict = await Check(workspace, PlanningPaths(workspace));

        Assert.IsTrue(verdict.Admission, Describe(verdict));
        Assert.IsFalse(verdict.Holds, "A plan nobody approved is not admitted: " + Describe(verdict));
    }

    [TestMethod]
    public async Task A_plan_a_local_build_argued_is_not_admitted()
    {
        // D-135: a plan argued on a build nobody published is a test run as much as a build is.
        using CycleWorkspace workspace = Planned();
        workspace.WriteRound(ArtifactKind.Spec, 2, findings: string.Empty, release: "0.36.7-local");

        VerifyChain.Response verdict = await Check(workspace, PlanningPaths(workspace));

        Assert.IsTrue(verdict.Admission, Describe(verdict));
        Assert.IsFalse(verdict.Holds, Describe(verdict));
        StringAssert.Contains(
            verdict.Failures.Single(check => check.Name == VerifyChain.PublishedCheck).Detail,
            "spec round 2 was written by 0.36.7-local");
    }

    [TestMethod]
    public async Task A_chain_no_local_build_touched_says_nothing_about_local_builds()
    {
        // Silent when it holds: a line about test runs on every pull request would be read past.
        using CycleWorkspace workspace = Planned();

        VerifyChain.Response verdict = await Check(workspace, PlanningPaths(workspace));

        Assert.IsFalse(verdict.Checks.Any(check => check.Name == VerifyChain.PublishedCheck), Describe(verdict));
    }

    [TestMethod]
    public async Task One_file_outside_the_plan_brings_back_the_full_chain()
    {
        // The diff decides, not the branch name: a plan's pull request carrying one source file is held
        // to the whole chain, and with no verify it fails.
        using CycleWorkspace workspace = Planned();

        VerifyChain.Response verdict = await Check(
            workspace,
            [.. PlanningPaths(workspace), "src/Orders/OrderService.cs"]);

        Assert.IsFalse(verdict.Admission, Describe(verdict));
        Assert.IsFalse(verdict.Holds, Describe(verdict));
    }

    [TestMethod]
    [DataRow("verify.md")]
    [DataRow("evidence/tests.json")]
    public void A_build_is_not_planning_paperwork(string inside)
    {
        Assert.IsTrue(CycleId.TryParse("20260929_1456_32", out CycleId? id));

        Assert.IsFalse(VerifyChain.AdmitsAsPlan(id.Value, [".sdlc/cycles/20260929_1456_32/" + inside]));
    }

    [TestMethod]
    public void A_pull_request_changing_only_records_is_one_nothing_is_built_for()
    {
        // D-227: brought up to date, whatever carries it -- a plan, a harvest, successors -- takes the merge.
        Assert.IsTrue(VerifyChain.RecordsOnly([".sdlc/successors/totals.md"]));
        Assert.IsTrue(VerifyChain.RecordsOnly([".sdlc\\harvested.json", ".sdlc/decisions.md", "/.sdlc/cycles/20260929_1456_32/plan.md"]));
    }

    [TestMethod]
    public void Only_records_of_work_in_progress_skip_the_build_and_the_tests()
    {
        // D-229: a plan, a slicing with its successors, a started successor's file going, a series' record.
        Assert.IsTrue(VerifyChain.NothingToTest(["/.sdlc/cycles/20260929_1456_32/plan.md", ".sdlc\\cycles\\20260929_1456_32\\findings\\plan.json"], []));
        Assert.IsTrue(VerifyChain.NothingToTest([".sdlc/cycles/20260929_1456_32/intent.md", ".sdlc/successors/totals.md"], [".sdlc/successors/totals.md"]));
        Assert.IsTrue(VerifyChain.NothingToTest([".sdlc/series/20261121_0930_15/abandoned.md"], []));

        // What a solution's tests may read is built and tested before it merges.
        Assert.IsFalse(VerifyChain.NothingToTest([".sdlc/decisions.md"], []), "A person's decisions can be what a test reads.");
        Assert.IsFalse(VerifyChain.NothingToTest([".sdlc/cycles/20260929_1456_32/plan.md", ".sdlc/constraints.md"], []));
        Assert.IsFalse(VerifyChain.NothingToTest([".sdlc/theme.json"], []));
        Assert.IsFalse(VerifyChain.NothingToTest([".sdlc/harvested.json"], []));
        Assert.IsFalse(
            VerifyChain.NothingToTest([".sdlc/cycles/20260929_1456_32/plan.md"], [".sdlc/cycles/20260929_1456_32/plan.md"]),
            "A harvest's close deletes the cycles a test may count on.");
        Assert.IsFalse(VerifyChain.NothingToTest([".sdlc/successors/totals.md", "src/Orders/OrderService.cs"], []));
        Assert.IsFalse(VerifyChain.NothingToTest([], []), "An empty diff skips nothing.");
    }

    [TestMethod]
    public void One_path_outside_the_records_runs_everything()
    {
        Assert.IsFalse(VerifyChain.RecordsOnly([".sdlc/successors/totals.md", "src/Orders/OrderService.cs"]));
        Assert.IsFalse(VerifyChain.RecordsOnly([".config/dotnet-tools.json"]), "Moving the pin changes what judges the records.");
        Assert.IsFalse(VerifyChain.RecordsOnly([".sdlcx/notes.md"]));
        Assert.IsFalse(VerifyChain.RecordsOnly([]), "An empty diff skips nothing.");
    }

    [TestMethod]
    public async Task An_abandoned_cycle_is_admitted_as_a_record_with_no_approval_asked()
    {
        // D-146: a cycle stopped in a sandbox reaches the integration branch as the record of a choice. Nothing is
        // built from it, so no approval or proof is asked of it.
        using var workspace = CycleWorkspace.Create();
        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.WriteCleanRound(ArtifactKind.Intent);
        workspace.Abandon();

        VerifyChain.Response verdict = await Check(
            workspace,
            [".sdlc/cycles/" + workspace.Cycle.Id + "/intent.md", ".sdlc/cycles/" + workspace.Cycle.Id + "/abandoned.md"]);

        Assert.IsTrue(verdict.Admission, Describe(verdict));
        Assert.IsTrue(verdict.Holds, Describe(verdict));
    }

    [TestMethod]
    public async Task An_abandonment_does_not_carry_code_past_the_check()
    {
        using var workspace = CycleWorkspace.Create();
        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.Abandon();

        VerifyChain.Response verdict = await Check(
            workspace,
            [".sdlc/cycles/" + workspace.Cycle.Id + "/abandoned.md", "src/Orders/OrderService.cs"]);

        Assert.IsFalse(verdict.Admission, Describe(verdict));
        Assert.IsFalse(verdict.Holds, Describe(verdict));
    }

    [TestMethod]
    public void Another_cycles_plan_and_an_empty_diff_are_not_admitted()
    {
        Assert.IsTrue(CycleId.TryParse("20260929_1456_32", out CycleId? id));

        Assert.IsFalse(VerifyChain.AdmitsAsPlan(id.Value, [".sdlc/cycles/20260929_1456_33/plan.md"]));
        Assert.IsFalse(VerifyChain.AdmitsAsPlan(id.Value, []));
        Assert.IsTrue(VerifyChain.AdmitsAsPlan(
            id.Value,
            [".sdlc\\cycles\\20260929_1456_32\\findings\\plan.r1.json", ".sdlc/cycles/20260929_1456_32/approval.md"]));
    }

    private static CycleWorkspace Planned()
    {
        var workspace = CycleWorkspace.Create();

        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.WriteSpec(criteria: 3);
        workspace.WritePlan(proofs: 3);

        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            workspace.WriteCleanRound(kind);
        }

        workspace.WriteApproval();
        return workspace;
    }

    private static string[] PlanningPaths(CycleWorkspace workspace)
    {
        string root = ".sdlc/cycles/" + workspace.Cycle.Id + "/";
        return [root + "intent.md", root + "spec.md", root + "plan.md", root + "approval.md", root + "findings/plan.r1.json"];
    }

    private static async Task<VerifyChain.Response> Check(CycleWorkspace workspace, IReadOnlyList<string> changed)
    {
        using var gate = Gate.For(workspace.Root);

        Result<VerifyChain.Response> result = await gate
            .Send<VerifyChain.Query, VerifyChain.Response>(new VerifyChain.Query(workspace.Cycle.Id, changed));

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private static async Task<VerifyChain.Response> Check(CycleWorkspace workspace)
    {
        using var gate = Gate.For(workspace.Root);

        Result<VerifyChain.Response> result = await gate
            .Send<VerifyChain.Query, VerifyChain.Response>(new VerifyChain.Query(workspace.Cycle.Id));

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private static string Describe(VerifyChain.Response verdict) =>
        string.Join("; ", verdict.Checks.Select(c => (c.Passed ? "ok " : "NO ") + c.Name + ": " + c.Detail));
}
