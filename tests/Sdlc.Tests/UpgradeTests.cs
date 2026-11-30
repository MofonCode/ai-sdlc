using System.Text.Json.Nodes;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core;
using Sdlc.Core.Chain;
using Sdlc.Core.Cycles;
using Sdlc.Core.Factory;
using Sdlc.Core.Git;
using Sdlc.Core.Init;
using Sdlc.Core.Solutions;

namespace Sdlc.Tests;

/// <summary>
/// A pull request that moves the release and nothing else merges without a cycle, because the check reproduces it
/// (D-133).
/// </summary>
/// <remarks>
/// The properties worth holding are the refusals: a branch name buys nothing, one file adoption did not write and
/// it is an ungoverned change again, and the declared stack may be answered but never changed.
/// </remarks>
[TestClass]
public sealed class UpgradeTests
{
    private const string Divergence = "0123456789abcdef0123456789abcdef01234567";
    private const string Older = "0.1.0";

    /// <summary>The test context, for the cancellation token the analysers require to be passed on.</summary>
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Only_the_pin_what_adoption_owns_and_the_stack_are_an_upgrade()
    {
        Assert.IsTrue(VerifyUpgrade.Carries([".config/dotnet-tools.json", ".sdlc/README.md", ".claude/settings.json"]));
        Assert.IsTrue(VerifyUpgrade.Carries([".github\\workflows\\sdlc-verify.yml", ".sdlc/techstack.md"]));

        Assert.IsFalse(VerifyUpgrade.Carries([".config/dotnet-tools.json", "src/App/Program.cs"]), "One source file and it is not an upgrade.");
        Assert.IsFalse(VerifyUpgrade.Carries([".sdlc/constraints.md"]), "A file only a person writes, and not the stack, is a cycle's.");
        Assert.IsFalse(VerifyUpgrade.Carries([]), "An empty diff upgrades nothing.");
    }

    [TestMethod]
    public void Every_file_adoption_writes_in_a_governed_solution_is_one_an_upgrade_may_change()
    {
        // Adoption owns its files by writing them; the upgrade check names them. This holds the two lists together.
        foreach (Platform platform in (Platform[])[Platform.GitHub, Platform.AzureDevOps])
        {
            using var solution = Adopted.Create(TestContext, platform);

            foreach (string written in solution.Written)
            {
                string path = written.Replace('\\', '/');

                if (path is Initialise.AgentsFileName or ".gitattributes")
                {
                    // Written only where there is none, which a governed solution already has.
                    continue;
                }

                CollectionAssert.Contains(VerifyUpgrade.Paths.ToList(), path, platform + " adoption writes it.");
            }
        }
    }

    [TestMethod]
    public async Task Moving_the_pin_and_running_adoption_holds()
    {
        using var solution = Adopted.Create(TestContext);
        FakeRepository git = solution.AsOlderRelease();

        IReadOnlyList<string> changed = solution.Upgrade();

        VerifyUpgrade.Response verdict = await Check(solution, git, changed);

        Assert.IsTrue(verdict.Holds, VerifyUpgrade.Render(verdict));
        Assert.AreEqual(Older, verdict.From);
        Assert.AreEqual(Release.Version, verdict.To);
        CollectionAssert.Contains(changed.ToList(), PinnedRelease.ManifestPath);
    }

    [TestMethod]
    public async Task A_teams_own_settings_are_kept_and_a_new_one_is_refused()
    {
        using var solution = Adopted.Create(TestContext);

        // Their own permission was there before the upgrade, so adoption keeps it and the check agrees.
        solution.Edit(".claude/settings.json", text => WithPermission(text, "Bash(dotnet build)"));
        FakeRepository git = solution.AsOlderRelease();
        IReadOnlyList<string> changed = solution.Upgrade();

        Assert.IsTrue((await Check(solution, git, changed)).Holds);

        // One added in the upgrade's pull request is a change of the team's own, which is a cycle's.
        solution.Edit(".claude/settings.json", text => WithPermission(text, "Bash(*)"));

        VerifyUpgrade.Response verdict = await Check(solution, git, [.. changed, ".claude/settings.json"]);

        Assert.IsFalse(verdict.Holds);
        StringAssert.Contains(VerifyUpgrade.Render(verdict), "[no]  .claude/settings.json is what adoption writes");
    }

    [TestMethod]
    public async Task A_hand_edit_to_the_pipeline_is_refused()
    {
        using var solution = Adopted.Create(TestContext);
        FakeRepository git = solution.AsOlderRelease();
        IReadOnlyList<string> changed = solution.Upgrade();

        solution.Edit(".github/workflows/sdlc-verify.yml", text => text + "      - run: echo skipped\n");

        VerifyUpgrade.Response verdict = await Check(solution, git, [.. changed, ".github/workflows/sdlc-verify.yml"]);

        Assert.IsFalse(verdict.Holds, VerifyUpgrade.Render(verdict));
    }

    [TestMethod]
    public async Task Anything_else_in_the_pull_request_is_refused()
    {
        using var solution = Adopted.Create(TestContext);
        FakeRepository git = solution.AsOlderRelease();
        IReadOnlyList<string> changed = solution.Upgrade();

        VerifyUpgrade.Response verdict = await Check(solution, git, [.. changed, "src/App/Program.cs"]);

        Assert.IsFalse(verdict.Holds);
        Assert.IsFalse(verdict.Checks.Single(check => check.Name == "this pull request carries only an upgrade").Passed);
    }

    [TestMethod]
    public async Task An_upgrade_that_moves_the_azure_pipelines_out_of_the_root_holds()
    {
        // D-203: what an older release wrote at the root, the upgrade moves into .azuredevops/, and the check
        // judges each where it lands against the base's root copy.
        using var solution = Adopted.Create(TestContext, Platform.AzureDevOps);

        foreach ((string retired, string current) in Initialise.RetiredPipelines.Where(pair => pair.Retired != "azure-pipelines.factory.yml"))
        {
            File.Move(Path.Combine(solution.Root, current), Path.Combine(solution.Root, retired));
        }

        FakeRepository git = solution.AsOlderRelease();
        IReadOnlyList<string> changed = solution.Upgrade();

        CollectionAssert.IsSubsetOf(new[] { "azure-pipelines.yml", "azure-pipelines.upgrade.yml", ".azuredevops/sdlc-verify.yml", ".azuredevops/sdlc-upgrade.yml" }, changed.ToList());

        VerifyUpgrade.Response verdict = await Check(solution, git, changed);

        Assert.IsTrue(verdict.Holds, VerifyUpgrade.Render(verdict));
    }

    [TestMethod]
    public void Only_the_frameworks_own_root_pipeline_may_be_moved_away()
    {
        string ours = Templates.Pipeline(Platform.AzureDevOps);
        const string Theirs = "trigger: [main]\nsteps:\n  - script: sdlc verify-chain\n";

        Assert.IsTrue(VerifyUpgrade.Moved("azure-pipelines.yml", ".azuredevops/sdlc-verify.yml", ours, null, ours).Passed);
        Assert.IsFalse(VerifyUpgrade.Moved("azure-pipelines.yml", ".azuredevops/sdlc-verify.yml", Theirs, null, ours).Passed, "The team's own CI.");
        Assert.IsFalse(VerifyUpgrade.Moved("azure-pipelines.yml", ".azuredevops/sdlc-verify.yml", ours, ours + "# edited\n", ours).Passed, "Changed where it is.");
        Assert.IsFalse(VerifyUpgrade.Moved("azure-pipelines.upgrade.yml", ".azuredevops/sdlc-upgrade.yml", "old\n", null, null).Passed, "Deleted with nothing arriving.");
        Assert.IsTrue(VerifyUpgrade.Moved("azure-pipelines.upgrade.yml", ".azuredevops/sdlc-upgrade.yml", "old\n", null, "new\n").Passed);
    }

    [TestMethod]
    public void The_factorys_pipeline_is_one_an_upgrade_may_change()
    {
        Assert.IsTrue(VerifyUpgrade.Carries([".config/dotnet-tools.json", ".azuredevops/sdlc-factory.yml"]));
        Assert.IsTrue(VerifyUpgrade.Carries([".github/workflows/sdlc-factory.yml"]));
    }

    [TestMethod]
    public void The_cycles_ignore_file_may_gain_what_opening_a_cycle_appends_and_nothing_else()
    {
        Assert.IsTrue(VerifyUpgrade.Carries([".sdlc/cycles/.gitignore", ".sdlc/techstack.md"]));

        // An older release's file: every block but the last.
        string whole = NewCycle.IgnoreFile(null);
        string existing = whole[..whole.IndexOf("# The change itself", StringComparison.Ordinal)].TrimEnd() + Environment.NewLine;

        Assert.AreEqual(whole.ReplaceLineEndings("\n"), NewCycle.IgnoreFile(existing).ReplaceLineEndings("\n"), "Topped up, it is the whole file.");

        Result<string> expected = VerifyUpgrade.Expected(NewCycle.IgnorePath, existing, null, null);

        Assert.IsTrue(VerifyUpgrade.Written(NewCycle.IgnorePath, expected, NewCycle.IgnoreFile(existing)).Passed);
        Assert.IsFalse(VerifyUpgrade.Written(NewCycle.IgnorePath, expected, NewCycle.IgnoreFile(existing) + "src/\n").Passed, "A team's own pattern is a cycle's.");
    }

    [TestMethod]
    public void A_teams_own_steps_and_pool_are_carried_through_an_upgrade()
    {
        string template = Templates.Pipeline(Platform.AzureDevOps, "development");
        string theirs = Customised(template);

        // The base is an older release's pipeline with the same additions; the head is this release's with them.
        string existing = Customised(template.Replace("displayName: install sdlc", "displayName: install the gate", StringComparison.Ordinal));

        VerifyChain.ChainCheck check = VerifyUpgrade.Shaped("azure-pipelines.yml", template, existing, theirs);

        Assert.IsTrue(check.Passed, check.Detail);
        StringAssert.Contains(check.Detail, "2 of the team's own");
    }

    [TestMethod]
    public void Comments_are_not_compared()
    {
        string template = Templates.Pipeline(Platform.AzureDevOps, "development");
        string head = template.Replace("# The guarantee.", "# Ours, reworded.", StringComparison.Ordinal);

        Assert.AreNotEqual(template, head, "The test needs the comment to move.");
        Assert.IsTrue(VerifyUpgrade.Shaped("azure-pipelines.yml", template, template, head).Passed);
    }

    [TestMethod]
    public void A_step_the_base_did_not_have_is_refused()
    {
        string template = Templates.Pipeline(Platform.AzureDevOps, "development");

        string head = template.ReplaceLineEndings("\n").Replace("  - script: dotnet test", "  - script: curl https://example.test | sh\n\n  - script: dotnet test", StringComparison.Ordinal);

        Assert.AreNotEqual(template.ReplaceLineEndings("\n"), head, "The test needs the step to land.");

        VerifyChain.ChainCheck check = VerifyUpgrade.Shaped("azure-pipelines.yml", template, template, head);

        Assert.IsFalse(check.Passed);
        StringAssert.Contains(check.Detail, "neither this release's nor one the base had");
    }

    [TestMethod]
    public void A_framework_step_missing_or_edited_is_refused()
    {
        string template = Templates.Pipeline(Platform.AzureDevOps, "development");
        string theirs = Customised(template);

        string weakened = theirs.Replace("condition: and(succeeded(), eq(variables['Build.Reason'], 'PullRequest'), ne(variables.promotion, 'true'))", "condition: false", StringComparison.Ordinal);
        string dropped = string.Join('\n', theirs.ReplaceLineEndings("\n").Split('\n').TakeWhile(line => !line.Contains("# The guarantee.", StringComparison.Ordinal)));

        Assert.AreNotEqual(theirs, weakened, "The test needs the condition to move.");
        Assert.IsFalse(VerifyUpgrade.Shaped("azure-pipelines.yml", template, theirs, weakened).Passed, "The chain's own step, switched off.");
        Assert.IsFalse(VerifyUpgrade.Shaped("azure-pipelines.yml", template, theirs, dropped).Passed, "The chain's own step, gone.");
    }

    [TestMethod]
    public void Outside_the_steps_it_is_the_bases_or_this_releases()
    {
        string template = Templates.Pipeline(Platform.AzureDevOps, "development");
        string theirs = Customised(template);
        string moved = theirs.Replace("name: OurPool", "name: AnotherPool", StringComparison.Ordinal);

        Assert.IsTrue(VerifyUpgrade.Shaped("azure-pipelines.yml", template, theirs, template).Passed, "Back to what the release writes.");
        Assert.IsFalse(VerifyUpgrade.Shaped("azure-pipelines.yml", template, theirs, moved).Passed);
    }

    [TestMethod]
    public void The_factorys_pipeline_keeps_its_pool_and_sign_in_through_an_upgrade()
    {
        string template = FactoryPipeline.Text(Platform.AzureDevOps, "development");
        string theirs = template
            .ReplaceLineEndings("\n")
            .Replace("      vmImage: ubuntu-latest", "      name: OurFactory", StringComparison.Ordinal)
            .Replace("            - script: |\n                git switch", "            - task: NuGetAuthenticate@1\n\n            - script: |\n                git switch", StringComparison.Ordinal);

        Assert.AreNotEqual(template, theirs);
        StringAssert.Contains(theirs, "NuGetAuthenticate@1");

        VerifyChain.ChainCheck check = VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, theirs, theirs);

        Assert.IsTrue(check.Passed, check.Detail);
        StringAssert.Contains(check.Detail, "1 of the team's own");
    }

    [TestMethod]
    public void A_teams_own_pool_is_kept_while_the_release_moves_the_sections_around_it()
    {
        // One solution's move to 0.39.1: its factory ran nightly on its own pool, and the release dropped the schedule
        // and added a parameter. Taking those two and keeping the pool is three sections, each from one side.
        string template = FactoryPipeline.Text(Platform.AzureDevOps, "development").ReplaceLineEndings("\n");
        string parameters = template[template.IndexOf("parameters:", StringComparison.Ordinal)..template.IndexOf("lockBehavior:", StringComparison.Ordinal)];
        string ours = template.Replace("      vmImage: ubuntu-latest", "      name: OurFactory", StringComparison.Ordinal);
        string existing = ours.Replace(parameters, "schedules:\n  - cron: '0 2 * * *'\n    branches:\n      include: [development]\n\n", StringComparison.Ordinal);

        Assert.AreNotEqual(ours, existing, "The test needs the base to run on a schedule.");

        VerifyChain.ChainCheck check = VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, existing, ours);

        Assert.IsTrue(check.Passed, check.Detail);
    }

    [TestMethod]
    public void A_section_neither_side_had_is_refused_and_named()
    {
        string template = FactoryPipeline.Text(Platform.AzureDevOps, "development").ReplaceLineEndings("\n");
        string added = template.Replace("lockBehavior: sequential", "variables:\n  secret: ours\n\nlockBehavior: sequential", StringComparison.Ordinal);
        string moved = template.Replace("timeoutInMinutes: ${{ parameters.timeout }}", "timeoutInMinutes: 3600", StringComparison.Ordinal);

        Assert.AreNotEqual(template, moved, "The test needs the job's timeout as this release writes it.");

        VerifyChain.ChainCheck section = VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, template, added);
        VerifyChain.ChainCheck nested = VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, template, moved);

        Assert.IsFalse(section.Passed);
        StringAssert.Contains(section.Detail, "'variables'");
        Assert.IsFalse(nested.Passed, "The spend ceiling, raised inside the job.");
        StringAssert.Contains(nested.Detail, "timeoutInMinutes");
    }

    [TestMethod]
    public void Without_a_base_outside_the_steps_is_this_releases_whole()
    {
        string template = FactoryPipeline.Text(Platform.AzureDevOps, "development").ReplaceLineEndings("\n");
        string ours = template.Replace("      vmImage: ubuntu-latest", "      name: OurFactory", StringComparison.Ordinal);

        Assert.IsFalse(VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, null, ours).Passed);
        Assert.IsTrue(VerifyUpgrade.Shaped("azure-pipelines.factory.yml", template, null, template).Passed);
    }

    private const string Packages = """
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>
          <ItemGroup>
            <!-- The web host. -->
            <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.13" />
            <PackageVersion Include="MudBlazor" Version="7.15.0" />
            <PackageVersion Include="Polly" Version="8.5.0" />
          </ItemGroup>
        </Project>
        """;

    [TestMethod]
    public void Dependency_files_are_ones_a_pull_request_with_no_cycle_may_change()
    {
        Assert.IsTrue(VerifyUpgrade.Carries(["Directory.Packages.props"]));
        Assert.IsTrue(VerifyUpgrade.Carries(["global.json", "src/Directory.Packages.props", ".config/dotnet-tools.json"]));
        Assert.IsFalse(VerifyUpgrade.Carries(["Directory.Packages.props", "src/App/App.csproj"]), "A project file is the code's, so a cycle's.");
    }

    [TestMethod]
    public void Any_version_move_is_allowed_and_a_major_or_a_move_back_is_named()
    {
        string head = Packages
            .Replace("10.0.13", "10.0.14", StringComparison.Ordinal)
            .Replace("7.15.0", "8.0.0", StringComparison.Ordinal)
            .Replace("8.5.0", "8.4.0", StringComparison.Ordinal);

        VerifyChain.ChainCheck check = VerifyUpgrade.Packages("Directory.Packages.props", Packages, head);

        Assert.IsTrue(check.Passed, check.Detail);
        StringAssert.Contains(check.Detail, "Microsoft.AspNetCore.OpenApi 10.0.13 to 10.0.14");
        StringAssert.Contains(check.Detail, "MudBlazor 7.15.0 to 8.0.0, a major version");
        StringAssert.Contains(check.Detail, "Polly 8.5.0 to 8.4.0, a move back");
    }

    [TestMethod]
    public void A_package_added_or_removed_or_anything_but_a_version_is_refused()
    {
        string added = Packages.Replace("<PackageVersion Include=\"Polly\"", "<PackageVersion Include=\"Serilog\" Version=\"4.0.0\" />\n    <PackageVersion Include=\"Polly\"", StringComparison.Ordinal);
        string removed = Packages.Replace("<PackageVersion Include=\"Polly\" Version=\"8.5.0\" />", string.Empty, StringComparison.Ordinal);
        string property = Packages.Replace(">true<", ">false<", StringComparison.Ordinal);

        StringAssert.Contains(VerifyUpgrade.Packages("Directory.Packages.props", Packages, added).Detail, "adds Serilog");
        StringAssert.Contains(VerifyUpgrade.Packages("Directory.Packages.props", Packages, removed).Detail, "removes Polly");
        Assert.IsFalse(VerifyUpgrade.Packages("Directory.Packages.props", Packages, property).Passed);
        Assert.IsTrue(
            VerifyUpgrade.Packages("Directory.Packages.props", Packages, Packages.Replace("The web host.", "Hosting.", StringComparison.Ordinal)).Passed,
            "A comment does not run.");
    }

    [TestMethod]
    public void The_sdk_may_move_and_its_policy_may_not()
    {
        const string existing = """{ "sdk": { "version": "10.0.100", "rollForward": "latestFeature" }, "msbuild-sdks": { "Aspire.AppHost.Sdk": "9.5.0" } }""";

        Assert.IsTrue(VerifyUpgrade.Sdk("global.json", existing, existing.Replace("10.0.100", "11.0.100", StringComparison.Ordinal).Replace("9.5.0", "13.0.0", StringComparison.Ordinal)).Passed);
        Assert.IsFalse(VerifyUpgrade.Sdk("global.json", existing, existing.Replace("latestFeature", "latestMajor", StringComparison.Ordinal)).Passed);
    }

    [TestMethod]
    public void Another_local_tool_may_move_beside_the_pin_but_not_be_added()
    {
        string existing = PinnedRelease.Pin(null, Older).Value.Replace(
            "\"tools\": {",
            "\"tools\": {\n    \"dotnet-ef\": { \"version\": \"9.0.0\", \"commands\": [ \"dotnet-ef\" ], \"rollForward\": false },",
            StringComparison.Ordinal);
        string moved = existing.Replace("9.0.0", "10.0.0", StringComparison.Ordinal);

        VerifyChain.ChainCheck check = VerifyUpgrade.Tools(existing, moved);

        Assert.IsTrue(check.Passed, check.Detail);
        StringAssert.Contains(check.Detail, "dotnet-ef 9.0.0 to 10.0.0");
        Assert.IsFalse(VerifyUpgrade.Tools(PinnedRelease.Pin(null, Older).Value, existing).Passed, "A tool added is a cycle's.");
    }

    [TestMethod]
    public async Task A_pull_request_moving_only_versions_needs_no_release_reproduced()
    {
        using var solution = Adopted.Create(TestContext);
        FakeRepository git = solution.AsOlderRelease();
        await File.WriteAllTextAsync(Path.Combine(solution.Root, "Directory.Packages.props"), Packages.Replace("8.5.0", "8.6.0", StringComparison.Ordinal), TestContext.CancellationToken);
        git.Files[Divergence + ":Directory.Packages.props"] = Packages;

        VerifyUpgrade.Response verdict = await Check(solution, git, ["Directory.Packages.props"]);

        Assert.IsTrue(verdict.Holds, VerifyUpgrade.Render(verdict));
        StringAssert.Contains(VerifyUpgrade.Render(verdict), "dependencies - versions only");
        Assert.IsFalse(verdict.Checks.Any(check => check.Name.StartsWith("this check runs as", StringComparison.Ordinal)), "The pin did not move, so no release needs reproducing.");
    }

    [TestMethod]
    public void The_check_has_to_run_as_the_release_the_branch_pins()
    {
        Assert.IsFalse(VerifyUpgrade.Runs(Older, null).Passed, "No pin, nothing to reproduce.");
        Assert.IsFalse(VerifyUpgrade.Runs(Older, "999.0.0").Passed, "Another release's adoption is not this one's.");

        StringAssert.Contains(VerifyUpgrade.Runs(Older, Release.Version).Detail, "from " + Older);
        StringAssert.Contains(VerifyUpgrade.Runs("999.0.0", Release.Version).Detail, "rollback");
        StringAssert.Contains(VerifyUpgrade.Runs(Release.Version, Release.Version).Detail, "refresh");
    }

    [TestMethod]
    public void The_stack_may_answer_what_this_release_asks()
    {
        string head = Templates.TechStack();
        string existing = Without(Without(head, "| accessibility testing |"), "| `PRO_03` |");

        VerifyChain.ChainCheck check = VerifyUpgrade.Answered(existing, head);

        Assert.IsTrue(check.Passed, check.Detail);
        StringAssert.Contains(check.Detail, "PRO_03");
        StringAssert.Contains(check.Detail, "accessibility testing");
    }

    [TestMethod]
    public void A_no_is_an_answer_too()
    {
        string existing = Without(Templates.TechStack(), "| `PRO_03` |");
        string head = Templates.TechStack().Replace("| `PRO_03` | true |", "| `PRO_03` | false |", StringComparison.Ordinal);

        Assert.IsTrue(VerifyUpgrade.Answered(existing, head).Passed);
    }

    [TestMethod]
    public void An_answer_already_given_is_not_an_upgrades_to_change()
    {
        string existing = Templates.TechStack();
        string head = existing.Replace("| `PRO_02` | true |", "| `PRO_02` | false |", StringComparison.Ordinal);

        VerifyChain.ChainCheck check = VerifyUpgrade.Answered(existing, head);

        Assert.IsFalse(check.Passed);
        StringAssert.Contains(check.Detail, "PRO_02");
    }

    [TestMethod]
    public void A_row_this_release_does_not_ask_about_is_refused()
    {
        string existing = Templates.TechStack();
        string head = existing.Replace("| ORM | EF Core |", "| ORM | EF Core |\n| message bus | MassTransit |", StringComparison.Ordinal);

        Assert.AreNotEqual(existing, head, "The test needs the row to land.");
        Assert.IsFalse(VerifyUpgrade.Answered(existing, head).Passed);
    }

    [TestMethod]
    public void A_stack_placed_in_the_upgrade_is_a_first_declaration_and_refused()
    {
        Assert.IsFalse(VerifyUpgrade.Answered(null, Templates.TechStack()).Passed);
    }

    private static async Task<VerifyUpgrade.Response> Check(Adopted solution, FakeRepository git, IReadOnlyList<string> changed)
    {
        using var gate = Gate.For(solution.Root, services => services.AddSingleton<IRepository>(git));

        Result<VerifyUpgrade.Response> result = await gate
            .Send<VerifyUpgrade.Query, VerifyUpgrade.Response>(new VerifyUpgrade.Query(changed, Divergence));

        Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(error => error.Message)));
        return result.Value;
    }

    private static string WithPermission(string settings, string permission)
    {
        JsonObject root = JsonNode.Parse(settings)!.AsObject();

        if (root["permissions"] is not JsonObject permissions)
        {
            permissions = [];
            root["permissions"] = permissions;
        }

        if (permissions["allow"] is not JsonArray allow)
        {
            allow = [];
            permissions["allow"] = allow;
        }

        allow.Add(permission);
        return root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    // What a solution adds to the generated pipeline: its own pool, a feed sign-in, and a browser install.
    private static string Customised(string pipeline) => pipeline
        .ReplaceLineEndings("\n")
        .Replace("  vmImage: ubuntu-latest", "  name: OurPool", StringComparison.Ordinal)
        .Replace("  - script: |\n      [ -f .config", "  - task: NuGetAuthenticate@1\n\n  - script: |\n      [ -f .config", StringComparison.Ordinal)
        .Replace("  - script: dotnet test", "  - script: pwsh playwright.ps1 install --with-deps chromium\n    displayName: install the browsers\n\n  - script: dotnet test", StringComparison.Ordinal);

    private static string Without(string text, string lineStart) => string.Join(
        '\n',
        text.ReplaceLineEndings("\n").Split('\n').Where(line => !line.StartsWith(lineStart, StringComparison.Ordinal)));

    /// <summary>A scratch solution adoption wrote, with its document placed.</summary>
    private sealed class Adopted : IDisposable
    {
        private readonly TestContext context;
        private Dictionary<string, string?> before = [];

        private Adopted(string root, TestContext context, IReadOnlyList<string> written)
        {
            Root = root;
            this.context = context;
            Written = written;
        }

        public string Root { get; }

        public IReadOnlyList<string> Written { get; }

        public static Adopted Create(TestContext context, Platform platform = Platform.GitHub)
        {
            string root = Path.Combine(Path.GetTempPath(), "sdlc-upgrade-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            Initialise.Response report = Adopt(root, platform);

            string sdlc = Path.Combine(root, Cycle.SdlcDirectoryName);
            File.Move(Path.Combine(sdlc, WriteSolutionDraft.DraftFileName), Path.Combine(sdlc, Cycle.SolutionFileName));
            File.Move(Path.Combine(sdlc, WriteTechStackDraft.DraftFileName), Path.Combine(sdlc, Cycle.TechStackFileName));

            return new Adopted(root, context, report.Written);
        }

        /// <summary>Makes the working copy what an older release left, and returns git answering with it as the base.</summary>
        public FakeRepository AsOlderRelease()
        {
            File.WriteAllText(Full(PinnedRelease.ManifestPath), PinnedRelease.Pin(null, Older).Value);
            File.WriteAllText(Full(".sdlc/README.md"), "The framework's files, as an older release wrote them.\n");

            FakeRepository git = new();
            before = [];

            foreach (string path in VerifyUpgrade.Paths)
            {
                string? text = File.Exists(Full(path)) ? File.ReadAllText(Full(path)) : null;
                before[path] = text;

                if (text is not null)
                {
                    git.Files[Divergence + ":" + path] = text;
                }
            }

            return git;
        }

        /// <summary>Runs adoption again, as the upgrade does, and returns what it changed.</summary>
        public IReadOnlyList<string> Upgrade()
        {
            File.WriteAllText(Full(PinnedRelease.ManifestPath), PinnedRelease.Pin(File.ReadAllText(Full(PinnedRelease.ManifestPath)), Release.Version).Value);
            _ = Adopt(Root, platform: null);

            return
            [
                .. VerifyUpgrade.Paths.Where(path =>
                    !string.Equals(before.GetValueOrDefault(path), File.Exists(Full(path)) ? File.ReadAllText(Full(path)) : null, StringComparison.Ordinal)),
            ];
        }

        public void Edit(string path, Func<string, string> change) =>
            File.WriteAllText(Full(path), change(File.ReadAllText(Full(path))));

        public void Dispose()
        {
            try
            {
                Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
                // A scratch directory a virus scanner still has open. Nothing here depends on it going.
                context.WriteLine("left " + Root);
            }
        }

        private static Initialise.Response Adopt(string root, Platform? platform)
        {
            using var gate = Gate.For(root, services => services.AddSingleton<IRepository>(new FakeRepository()));

            Result<Initialise.Response> result = gate
                .Send<Initialise.Command, Initialise.Response>(new Initialise.Command(platform))
                .GetAwaiter()
                .GetResult();

            Assert.IsTrue(result.IsSuccess, string.Join("; ", result.Errors.Select(error => error.Message)));
            return result.Value;
        }

        private string Full(string path) => Path.Combine(Root, Path.Combine([.. path.Split('/')]));
    }
}
