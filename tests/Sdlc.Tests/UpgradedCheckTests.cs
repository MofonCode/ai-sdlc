using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core.Approvals;
using Sdlc.Core.Chain;
using Sdlc.Core.Cycles;
using Sdlc.Core.Evidence;
using Sdlc.Core.Git;

namespace Sdlc.Tests;

/// <summary>
/// A check a newer release added or tightened, refusing a cycle that passed under an older one: said so, and accepted
/// by a person in the approval ledger rather than rebuilt for (D-237).
/// </summary>
[TestClass]
public sealed class UpgradedCheckTests
{
    private const string Id = "20261121_0900_00";
    private const string Base = "0000000000000000000000000000000000000000";
    private const string Head = "1111111111111111111111111111111111111111";
    private const string Outcome = "the change was verified";
    private static readonly CheckChanges.Change _tightened = new(Outcome, "0.61", "a verdict now has to say pass in so many words");

    [TestMethod]
    [DataRow("0.59.3", "0.61")]
    [DataRow("0.60.0-local", "0.61")]
    public void A_check_changed_in_a_later_line_than_the_one_that_judged_the_cycle_is_named(string judged, string expected)
    {
        Assert.AreEqual(expected, CheckChanges.ChangedSince(Outcome, judged, [_tightened])?.Release);
    }

    [TestMethod]
    [DataRow("0.61.2")]
    [DataRow("0.62.0")]
    [DataRow(null)]
    public void A_cycle_judged_by_that_line_or_later_or_by_no_recorded_release_accepts_nothing(string? judged)
    {
        Assert.IsNull(CheckChanges.ChangedSince(Outcome, judged, [_tightened]));
        Assert.IsNull(CheckChanges.ChangedSince("another check", "0.59.0", [_tightened]), "Only the check that changed.");
        Assert.AreEqual("0.61.0", CheckChanges.Newer("0.59.3", "0.61.0"));
        Assert.AreEqual("0.59.3", CheckChanges.Newer("0.59.3", null));
    }

    [TestMethod]
    public void An_accepted_checks_entry_names_its_checks_and_never_stands_in_place_of_the_approval()
    {
        string text = Ledger(withAcceptance: true);

        ApprovalLedger ledger = ApprovalLedger.Read(text, "approval.md").Value;

        Assert.IsTrue(ledger.IsApproved, "The approval before it still stands.");
        CollectionAssert.AreEquivalent(new[] { Outcome }, ledger.AcceptedChecks.ToArray());

        Result<ApprovalLedger> empty = ApprovalLedger.Read(text.Replace("    checks:\n      - \"" + Outcome + "\"\n", string.Empty, StringComparison.Ordinal), "approval.md");
        Assert.IsTrue(empty.IsFailed, "An entry that accepts nothing is refused.");
        StringAssert.Contains(empty.Errors[0].Message, "accepts no check");
    }

    [TestMethod]
    public async Task A_check_a_newer_release_tightened_refuses_the_cycle_saying_so_until_a_person_accepts_it()
    {
        using CycleWorkspace workspace = Sound(release: "0.59.3");
        workspace.WriteVerify(outcome: "blocked");

        VerifyChain.ChainCheck refused = (await Chain(workspace)).Checks.Single(check => check.Name == Outcome);
        Assert.IsFalse(refused.Passed);
        StringAssert.Contains(refused.Detail, "changed in 0.61");
        StringAssert.Contains(refused.Detail, "after this cycle was judged under 0.59.3");
        StringAssert.Contains(refused.Detail, "sdlc draft approval " + Id + " --accept-check \"" + Outcome + "\"");

        CycleWorkspace.WriteRaw(workspace.Cycle.ApprovalPath, Ledger(withAcceptance: true, workspace));
        VerifyChain.ChainCheck accepted = (await Chain(workspace)).Checks.Single(check => check.Name == Outcome);

        Assert.IsTrue(accepted.Passed, accepted.Detail);
        StringAssert.Contains(accepted.Detail, "accepted by a person");
    }

    [TestMethod]
    public async Task A_cycle_judged_again_under_the_newer_release_is_held_to_the_check_as_it_now_stands()
    {
        using CycleWorkspace workspace = Sound(release: "0.61.0");
        workspace.WriteVerify(outcome: "blocked");
        CycleWorkspace.WriteRaw(workspace.Cycle.ApprovalPath, Ledger(withAcceptance: true, workspace));

        VerifyChain.ChainCheck check = (await Chain(workspace)).Checks.Single(check => check.Name == Outcome);

        Assert.IsFalse(check.Passed, "An acceptance waives nothing the cycle got wrong under the rules it was judged by.");
        Assert.IsFalse(check.Detail.Contains("accept-check", StringComparison.Ordinal));
    }

    private static CycleWorkspace Sound(string release)
    {
        var workspace = CycleWorkspace.Create(Id);
        workspace.WriteArtifact(ArtifactKind.Intent);
        workspace.WriteSpec(criteria: 2);
        workspace.WritePlan(proofs: 2);
        workspace.WriteVerify(outcome: "pass");
        workspace.WriteTestSummary(proofs: 2);
        workspace.WriteCoverage();

        foreach (ArtifactKind kind in Cycle.PlanningDocuments)
        {
            workspace.WriteRound(kind, 1, findings: string.Empty, release: release);
        }

        workspace.WriteApproval();
        CycleWorkspace.WriteRaw(Path.Combine(workspace.Cycle.EvidenceDirectory, RecordEvidence.BaseFileName), Base + "\n");
        CycleWorkspace.WriteRaw(Path.Combine(workspace.Cycle.EvidenceDirectory, RecordEvidence.HeadFileName), Head + "\n");
        return workspace;
    }

    /// <summary>The approval as written, with an accepted_checks entry after it when asked.</summary>
    private static string Ledger(bool withAcceptance, CycleWorkspace? workspace = null)
    {
        string approval = workspace is null
            ? "---\ncycle: " + Id + "\ndecisions:\n  - decision: approved\n    by: Peter Almanzar\n    at: 2026-10-01T12:00:00Z\n    hashes:\n      intent.md: a\n      spec.md: b\n      plan.md: c\n---\n"
            : File.ReadAllText(workspace.Cycle.ApprovalPath).Replace("\r\n", "\n", StringComparison.Ordinal);

        if (!withAcceptance)
        {
            return approval;
        }

        string accepting = "  - decision: accepted_checks\n    by: Peter Almanzar\n    at: 2026-11-28T12:00:00Z\n    checks:\n      - \"" + Outcome + "\"\n    reason: the check changed after this cycle passed\n";
        int close = approval.LastIndexOf("---", StringComparison.Ordinal);
        return approval[..close] + accepting + approval[close..];
    }

    private static async Task<VerifyChain.Response> Chain(CycleWorkspace workspace)
    {
        var git = new FakeRepository();
        git.CommittedBetween[(Base, Head)] = ["src/Thing.cs"];
        git.CommittedBetween[(Head, "HEAD")] = [];

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(git));
        Result<VerifyChain.Response> verdict = await gate.Send<VerifyChain.Query, VerifyChain.Response>(
            new VerifyChain.Query(workspace.Cycle.Id, ["src/Thing.cs", ".sdlc/cycles/" + Id + "/verify.md"], null, [_tightened]));

        Assert.IsTrue(verdict.IsSuccess, string.Join("; ", verdict.Errors.Select(e => e.Message)));
        return verdict.Value;
    }
}
