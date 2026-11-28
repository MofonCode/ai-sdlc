using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Sdlc.Core;
using Sdlc.Core.Constraints;
using Sdlc.Core.Cycles;
using Sdlc.Core.Findings;
using Sdlc.Core.Git;
using Sdlc.Core.Harvest;
using Sdlc.Core.Series;
using Sdlc.Core.Solutions;

namespace Sdlc.Tests;

/// <summary>
/// The processes the binary starts on a skill's behalf: a round's readers, a harvest's readers, and the build's own
/// process (D-183, D-184, D-185).
/// </summary>
[TestClass]
public sealed class AgentProcessTests
{
    [TestMethod]
    public async Task The_rules_reader_starts_first_and_every_reader_is_marked_with_no_tools()
    {
        // D-163, D-118: the rules reader warms the cache alone; every reader has no tools, no MCP servers, no session.
        using TempDirectory round = new();
        round.Write("shared.md", "shared");
        round.Write("rules.prompt.md", "rules");
        round.Write("security.prompt.md", "security");
        round.Write("diff.prompt.md", "diff");
        FakeAgentProcess agents = new();

        RunRound.Response ran = await Run(round.Root, agents);

        Assert.IsTrue(ran.AllAnswered);
        Assert.AreEqual("rules", Name(agents.Launches[0]), "The rules reader starts first, alone.");
        Assert.IsTrue(agents.Launches.All(launch => launch.Reader), "Every reader is marked, so a red build lets its turn end.");
        Assert.IsTrue(agents.Launches.All(launch => launch.Arguments.Contains("--tools=") && launch.Arguments.Contains("--strict-mcp-config")));
        Assert.IsTrue(agents.Launches.All(launch => launch.WorkingDirectory == round.Root), "Started from the round's directory, outside the checkout.");
        CollectionAssert.Contains(agents.Launches.Single(launch => Name(launch) == "security").Arguments.ToList(), RunRound.SharedFileName);
        CollectionAssert.DoesNotContain(agents.Launches.Single(launch => Name(launch) == "diff").Arguments.ToList(), RunRound.SharedFileName, "The change's reader is handed no shared block.");
    }

    [TestMethod]
    public async Task A_reader_with_an_answer_is_not_started_again()
    {
        // Running again starts the reconciler once its prompt is written, and a reader that returned nothing.
        using TempDirectory round = new();
        round.Write("rules.prompt.md", "rules");
        round.Write("rules.json", "{}");
        round.Write("reconcile.prompt.md", "reconcile");
        FakeAgentProcess agents = new();

        RunRound.Response ran = await Run(round.Root, agents);

        Assert.AreEqual(1, agents.Launches.Count);
        Assert.AreEqual("reconcile", Name(agents.Launches[0]));
        Assert.IsTrue(ran.Readers.Single(reader => reader.Name == "rules").Kept);
    }

    [TestMethod]
    public async Task A_reader_that_returned_nothing_fails_the_run_and_says_so()
    {
        using TempDirectory round = new();
        round.Write("rules.prompt.md", "rules");
        FakeAgentProcess agents = new() { Silent = ["rules"] };

        RunRound.Response ran = await Run(round.Root, agents);

        Assert.IsFalse(ran.AllAnswered);
        StringAssert.Contains(RunRound.Render(ran), "A reader returned nothing");
    }

    [TestMethod]
    public async Task With_no_host_to_start_a_reader_the_run_is_refused()
    {
        using TempDirectory round = new();
        round.Write("rules.prompt.md", "rules");
        FakeAgentProcess agents = new() { NoHost = true };

        using var gate = Gate.For(round.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<RunRound.Response> ran = await gate.Send<RunRound.Command, RunRound.Response>(
            new RunRound.Command(round.Root, TimeSpan.Zero, TimeSpan.FromMinutes(1)));

        Assert.IsTrue(ran.IsFailed);
        StringAssert.Contains(ran.Errors[0].Message, "No host to start a reader with");
    }

    [TestMethod]
    public async Task A_harvest_review_hands_each_reader_only_its_own_aspects_files_and_answers_in_prose()
    {
        using var workspace = CycleWorkspace.Create();
        string reports = Path.Combine(workspace.Root, ".sdlc", "reports");
        Directory.CreateDirectory(reports);
        await File.WriteAllTextAsync(Path.Combine(reports, "20261114_0900_00-harvest-decisions.md"), "the report");
        await File.WriteAllTextAsync(Path.Combine(reports, "20261114_0900_00-harvest-decisions.proposed.md"), "the proposals");
        await File.WriteAllTextAsync(Path.Combine(workspace.Root, ".sdlc", "decisions.draft.md"), "a draft");
        await File.WriteAllTextAsync(Path.Combine(workspace.Root, ".sdlc", "areas.draft.md"), "another aspect's draft");
        using TempDirectory review = new();
        FakeAgentProcess agents = new();

        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<RunRound.Response> ran = await gate.Send<HarvestReaders.Review, RunRound.Response>(
            new HarvestReaders.Review(review.Root, HarvestAspect.Decisions, null, TimeSpan.FromMinutes(1)));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(error => error.Message)));
        string alignment = await File.ReadAllTextAsync(Path.Combine(review.Root, "alignment.prompt.md"));
        string completeness = await File.ReadAllTextAsync(Path.Combine(review.Root, "completeness.prompt.md"));
        StringAssert.Contains(alignment, "the proposals");
        StringAssert.Contains(alignment, "a draft");
        Assert.IsFalse(alignment.Contains("another aspect", StringComparison.Ordinal), "Only the aspect's own draft is reviewed.");
        Assert.IsFalse(alignment.Contains("the report", StringComparison.Ordinal), "The first reviewer sees only what was proposed and approved.");
        StringAssert.Contains(completeness, "the report");
        Assert.IsTrue(agents.Launches.All(launch => launch.Arguments.Contains("text") && launch.Output!.EndsWith(".md", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void The_builds_process_names_its_tools_never_bypasses_and_is_not_a_reader()
    {
        // D-183: never with permission checks off; the tools named last, because the option takes every word after it.
        IReadOnlyList<string> arguments = BuildRun.ArgumentsFor(Cycle(), "/plugin");

        Assert.IsFalse(arguments.Any(argument => argument.Contains("bypass", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(arguments.Contains("--permission-mode"));
        CollectionAssert.Contains(arguments.ToList(), "/sdlc:build 20260929_1456_32 --unattended");
        CollectionAssert.AreEqual(BuildRun.AllowedTools.ToList(), arguments.Skip(arguments.ToList().IndexOf("--allowedTools") + 1).ToList());
    }

    [TestMethod]
    public void The_builds_process_may_run_every_skill_its_playbooks_run()
    {
        // D-202: a headless process refused a skill ends at its first step with nobody to ask.
        foreach (string skill in BuildRun.Skills)
        {
            CollectionAssert.Contains(BuildRun.AllowedTools.ToList(), "Skill(sdlc:" + skill + ")");
        }
    }

    [TestMethod]
    public void The_solutions_build_tools_are_allowed_after_every_builds_own_and_none_twice()
    {
        IReadOnlyList<string> arguments = BuildRun.ArgumentsFor(Cycle(), "/plugin", ["pwsh", "docker", "git"]);
        List<string> tools = [.. arguments.Skip(arguments.ToList().IndexOf("--allowedTools") + 1)];

        CollectionAssert.AreEqual(BuildRun.AllowedTools.ToList(), tools.Take(BuildRun.AllowedTools.Count).ToList());
        CollectionAssert.AreEqual(new[] { "Bash(pwsh *)", "Bash(docker *)" }, tools.Skip(BuildRun.AllowedTools.Count).ToList());
    }

    [TestMethod]
    public async Task The_build_is_launched_with_the_build_tools_its_worktree_declares()
    {
        using TempDirectory worktree = new();
        CycleWorkspace.WriteRaw(SolutionDocument.PathIn(worktree.Root), "---\norigin: adopted\nbuild_tools: pwsh, docker\n---\n\n# a solution\n");
        FakeAgentProcess agents = new();

        using var gate = Gate.For(worktree.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<AgentExit> exit = await gate.Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(Cycle(), worktree.Root, "/plugin"));

        Assert.IsTrue(exit.IsSuccess, string.Join("; ", exit.Errors.Select(error => error.Message)));
        CollectionAssert.Contains(agents.Launches.Single().Arguments.ToList(), "Bash(docker *)");
    }

    [TestMethod]
    public void A_command_line_in_build_tools_allows_that_line_and_no_other()
    {
        // D-224: 'docker build' is that command line, with or without more words, and never the runtime whole.
        CollectionAssert.AreEqual(new[] { "Bash(docker build)", "Bash(docker build *)" }, BuildRun.RulesFor("docker build").ToList());
        CollectionAssert.AreEqual(new[] { "Bash(pwsh *)" }, BuildRun.RulesFor("pwsh").ToList());

        IReadOnlyList<string> series = Sdlc.Core.Runs.WaveSteps.ArgumentsFor("/sdlc:wave w1 --unattended --step plan --item successor:totals", "/plugin", ["docker build"]);
        CollectionAssert.Contains(series.ToList(), "Bash(docker build *)");
        Assert.IsFalse(series.Contains("Bash(docker *)"));
    }

    [TestMethod]
    public void A_build_and_a_series_answer_in_json_named_before_their_tools()
    {
        // D-224: the answer carries what the host refused; the tools stay last, because the option takes every word after it.
        foreach (IReadOnlyList<string> arguments in new[] { BuildRun.ArgumentsFor(Cycle(), "/plugin"), Sdlc.Core.Runs.WaveSteps.ArgumentsFor("/sdlc:wave w1 --unattended --step plan --item successor:totals", "/plugin") })
        {
            int format = arguments.ToList().IndexOf("--output-format");
            Assert.IsTrue(format > 0);
            Assert.AreEqual("json", arguments[format + 1]);
            Assert.IsTrue(format < arguments.ToList().IndexOf("--allowedTools"));
        }
    }

    [TestMethod]
    public async Task A_build_refused_a_command_hands_back_what_it_said_and_names_the_command()
    {
        // D-224: a refusal read from the host's own record, so the build's end never reads like a failing test.
        using TempDirectory worktree = new();
        CycleWorkspace.WriteRaw(SolutionDocument.PathIn(worktree.Root), "---\norigin: adopted\n---\n\n# a solution\n");
        FakeAgentProcess agents = new()
        {
            Answers = """
                {"type":"result","result":"Not finished: the evidence script could not run.","permission_denials":[
                  {"tool_name":"Bash","tool_use_id":"t1","tool_input":{"command":"pwsh -File scripts/evidence.ps1"}},
                  {"tool_name":"Bash","tool_use_id":"t2","tool_input":{"command":"pwsh -File scripts/evidence.ps1"}}]}
                """,
        };

        using var gate = Gate.For(worktree.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<AgentExit> exit = await gate.Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(Cycle(), worktree.Root, "/plugin"));

        Assert.IsTrue(exit.IsSuccess, string.Join("; ", exit.Errors.Select(error => error.Message)));
        Assert.AreEqual("Not finished: the evidence script could not run.", exit.Value.Said);
        CollectionAssert.AreEqual(new[] { "Bash: pwsh -File scripts/evidence.ps1" }, exit.Value.Refused.ToList(), "Each refusal once.");
        Assert.IsFalse(File.Exists(agents.Launches.Single().Output!), "The answer is read and removed.");

        string rendered = BuildRun.RenderRefused(exit.Value.Refused);
        StringAssert.Contains(rendered, "no test failed");
        StringAssert.Contains(rendered, "pwsh -File scripts/evidence.ps1");
        StringAssert.Contains(rendered, "build_tools");
        StringAssert.Contains(rendered, "'pwsh'");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("claude crashed")]
    [DataRow("[1,2]")]
    [DataRow("{\"result\":\"done\"}")]
    public void An_answer_that_is_not_the_hosts_object_refuses_nothing_and_is_handed_back_as_written(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        (string? said, IReadOnlyList<string> refused) = BuildRun.ReadAnswer(text);

        Assert.AreEqual(0, refused.Count);
        Assert.AreEqual(text.Length == 0 ? null : text.StartsWith('{') ? "done" : text, said);
        Assert.AreEqual(string.Empty, BuildRun.RenderRefused(refused));
    }

    [TestMethod]
    public void The_tools_in_effect_name_the_grant_and_every_shell_rule_this_machine_adds_beyond_it()
    {
        // D-224: a user-level allowance lets a build pass here that the factory refuses, so it is named.
        using TempDirectory home = new();
        using TempDirectory worktree = new();
        home.Write(".claude/settings.json", """{"permissions":{"allow":["Bash(pwsh *)","Bash(git *)","Read","Bash(docker build *)"]}}""");
        worktree.Write(".claude/settings.local.json", """{"permissions":{"allow":["Bash(make *)"]}}""");

        BuildRun.Tools tools = BuildRun.ToolsIn(worktree.Root, ["docker build"], home.Root);

        CollectionAssert.AreEqual(new[] { "Bash(pwsh *)", "Bash(make *)" }, tools.MachineOnly.ToList(), "Every build's own and the grant are not counted, nor a tool that is not a shell command.");
        StringAssert.Contains(tools.Render(), "build_tools: docker build");
        StringAssert.Contains(tools.Render(), "the factory");
    }

    [TestMethod]
    public void A_machine_with_no_settings_or_unreadable_ones_adds_nothing()
    {
        using TempDirectory home = new();
        using TempDirectory worktree = new();
        worktree.Write(".claude/settings.local.json", "{ not json");

        BuildRun.Tools tools = BuildRun.ToolsIn(worktree.Root, [], home.Root);

        Assert.AreEqual(0, tools.MachineOnly.Count);
        StringAssert.Contains(tools.Render(), "nothing from solution.md's build_tools");
    }

    [TestMethod]
    public async Task A_build_whose_solution_cannot_be_read_is_never_started()
    {
        using TempDirectory worktree = new();
        CycleWorkspace.WriteRaw(SolutionDocument.PathIn(worktree.Root), "---\norigin: adopted\nbuild_tools: docker *\n---\n");
        FakeAgentProcess agents = new();

        using var gate = Gate.For(worktree.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<AgentExit> exit = await gate.Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(Cycle(), worktree.Root, "/plugin"));

        Assert.IsTrue(exit.IsFailed);
        StringAssert.Contains(exit.Errors.Single().Message, "build_tools names 'docker *'");
        Assert.AreEqual(0, agents.Launches.Count);
    }

    [TestMethod]
    public async Task The_build_is_launched_in_its_worktree_unmarked_with_nothing_to_read()
    {
        using TempDirectory worktree = new();
        CycleWorkspace.WriteRaw(SolutionDocument.PathIn(worktree.Root), "---\norigin: adopted\n---\n\n# a solution\n");
        FakeAgentProcess agents = new();

        using var gate = Gate.For(worktree.Root, services => services.AddSingleton<IAgentProcess>(agents));
        Result<AgentExit> exit = await gate.Send<BuildRun.Launch, AgentExit>(new BuildRun.Launch(Cycle(), worktree.Root, "/plugin"));

        Assert.IsTrue(exit.IsSuccess);
        AgentLaunch launch = agents.Launches.Single();
        Assert.IsFalse(launch.Reader, "The mark would let a red build end its turn.");
        Assert.AreEqual(worktree.Root, launch.WorkingDirectory);
        Assert.IsNull(launch.Input);
    }

    [TestMethod]
    [DataRow("git switch --no-track -c cycle/x/build-unattended slices/sandbox-x/plan", "worktree add --no-track -b cycle/x/build-unattended \"/w\" slices/sandbox-x/plan")]
    [DataRow("git switch cycle/x/build-unattended", "worktree add \"/w\" cycle/x/build-unattended")]
    public void A_branch_start_becomes_a_worktree(string command, string expected)
    {
        Result<IReadOnlyList<string>> commands = BuildRun.WorktreeCommands(new StartBranch.Response("b", command, "why"), "/w");

        Assert.IsTrue(commands.IsSuccess);
        Assert.AreEqual(expected, commands.Value[0]);
    }

    [TestMethod]
    public void A_release_start_takes_its_documents_into_the_worktree()
    {
        Result<IReadOnlyList<string>> commands = BuildRun.WorktreeCommands(
            new StartBranch.Response("b", "git switch --no-track -c cycle/x/build release/1 && git checkout cycle/x/plan -- .sdlc/cycles/x", "why"),
            "/w");

        CollectionAssert.AreEqual(
            new[] { "worktree add --no-track -b cycle/x/build \"/w\" release/1", "-C \"/w\" checkout cycle/x/plan -- .sdlc/cycles/x" },
            commands.Value.ToArray());
    }

    [TestMethod]
    public async Task Remediation_reuses_the_builds_worktree()
    {
        using var workspace = CycleWorkspace.Create();
        FakeRepository git = new();
        git.WorktreeList.Add(("/elsewhere/builds/x", Cycle().BranchName(CycleBranchKind.BuildUnattended)));

        BuildRun.Place place = await Prepare(workspace, git, remediate: true);

        Assert.AreEqual("/elsewhere/builds/x", place.Path);
        Assert.IsFalse(place.Opened);
        Assert.AreEqual(0, git.Ran.Count);
    }

    [TestMethod]
    public async Task Remediation_opens_a_worktree_from_the_remotes_build_branch_when_there_is_no_local_one()
    {
        // D-185: a build on another machine pushed it; the person changes it here.
        using var workspace = CycleWorkspace.Create();
        FakeRepository git = new();
        string branch = Cycle().BranchName(CycleBranchKind.BuildUnattended);
        git.Refs.Add("origin/" + branch);

        BuildRun.Place place = await Prepare(workspace, git, remediate: true);

        Assert.IsTrue(place.Opened);
        StringAssert.StartsWith(git.Ran.Single().Arguments, "worktree add -b " + branch + " ");
        StringAssert.EndsWith(git.Ran.Single().Arguments, " origin/" + branch);
    }

    [TestMethod]
    public void A_superseded_rule_points_through_its_replacement_to_the_rule_in_force()
    {
        // CON_19 was replaced by CON_24, which CON_27 replaced: nobody is sent to a rule kept only for the record.
        string rendered = ConstraintRenderer.Render(Library(), ConstraintDetail.Full);

        StringAssert.Contains(rendered, "CON_19     replaced by CON_24 -> CON_27");
    }

    private static EffectiveConstraints.Response Library()
    {
        Result<IReadOnlyList<Constraint>> parsed = ConstraintParser.Parse(File.ReadAllText(RepoPaths.Library), RepoPaths.Library);
        Assert.IsTrue(parsed.IsSuccess);

        return new EffectiveConstraints.Response(
            [.. parsed.Value.Where(rule => rule.IsInForce)],
            [new ConstraintDocument(ConstraintTier.Global, "CONSTRAINTS.md", string.Empty)],
            [.. parsed.Value.Where(rule => !rule.IsInForce)]);
    }

    private static CycleId Cycle()
    {
        Assert.IsTrue(CycleId.TryParse("20260929_1456_32", out CycleId? id));
        return id.Value;
    }

    [TestMethod]
    public async Task No_more_readers_run_at_once_than_the_machine_allows()
    {
        // D-214: a harvest's readers all started together is dozens of large prompts against one account.
        using TempDirectory round = new();

        foreach (int reader in Enumerable.Range(1, 6))
        {
            round.Write($"r{reader}.prompt.md", "prompt");
        }

        FakeAgentProcess agents = new() { Hold = TimeSpan.FromMilliseconds(50) };

        RunRound.Response ran = await Run(round.Root, agents, new ReaderLimits(2, Trace: false));

        Assert.IsTrue(ran.AllAnswered);
        Assert.AreEqual(6, agents.Launches.Count);
        Assert.AreEqual(2, agents.MostAtOnce);
    }

    [TestMethod]
    public async Task A_run_logs_each_reader_and_keeps_a_failed_readers_own_words()
    {
        // D-214: a run that stops partway says how far it got, and why the reader that stopped did.
        using TempDirectory round = new();
        round.Write("rules.prompt.md", "rules");
        round.Write("security.prompt.md", "security");
        FakeAgentProcess agents = new() { Failing = ["security"] };

        RunRound.Response ran = await Run(round.Root, agents);

        Assert.IsFalse(ran.AllAnswered);
        string log = await File.ReadAllTextAsync(Path.Combine(round.Root, RunRound.LogFileName));
        StringAssert.Contains(log, "2 to start, 0 answered already, at most 8 at once, trace off");
        StringAssert.Matches(log, new System.Text.RegularExpressions.Regex(@"started   rules\s+prompt 1 KB"));
        StringAssert.Matches(log, new System.Text.RegularExpressions.Regex(@"answered  rules\s+after"));
        StringAssert.Matches(log, new System.Text.RegularExpressions.Regex(@"FAILED    security\s+exit 1 after \d+s: API Error: 429 rate_limit_error"));
        StringAssert.Contains(log, "ended     1 answered, 1 failed");
        StringAssert.Contains(await File.ReadAllTextAsync(Path.Combine(round.Root, "security" + RunRound.ErrorSuffix)), "Retry later.");
        Assert.IsFalse(File.Exists(Path.Combine(round.Root, "rules" + RunRound.ErrorSuffix)));
        StringAssert.Contains(RunRound.Render(ran), RunRound.LogFileName);
    }

    [TestMethod]
    public async Task A_traced_reader_writes_its_hosts_debug_log_beside_its_prompt()
    {
        using TempDirectory round = new();
        round.Write("rules.prompt.md", "rules");
        FakeAgentProcess agents = new();

        await Run(round.Root, agents, new ReaderLimits(8, Trace: true));

        List<string> arguments = [.. agents.Launches.Single().Arguments];
        int at = arguments.IndexOf("--debug-file");
        Assert.IsGreaterThanOrEqualTo(0, at, "A traced reader is handed a debug file.");
        Assert.AreEqual(Path.Combine(round.Root, "rules" + RunRound.TraceSuffix), arguments[at + 1]);
        CollectionAssert.Contains(arguments, "--no-session-persistence", "A trace keeps no session: the debug log is the trace.");
    }

    [TestMethod]
    public void The_reader_limits_come_from_the_environment_and_fall_back_to_the_default()
    {
        Dictionary<string, string> set = new() { [ReaderLimits.ParallelVariable] = "3", [ReaderLimits.TraceVariable] = "1" };

        Assert.AreEqual(new ReaderLimits(3, Trace: true), ReaderLimits.From(name => set.GetValueOrDefault(name)));
        Assert.AreEqual(ReaderLimits.Default, ReaderLimits.From(_ => null));
        Assert.AreEqual(ReaderLimits.Default, ReaderLimits.From(name => name == ReaderLimits.ParallelVariable ? "0" : "0"));
        Assert.AreEqual(ReaderLimits.DefaultParallel, ReaderLimits.From(_ => "many").Parallel);
    }

    [TestMethod]
    public async Task A_process_that_exits_before_reading_its_prompt_is_a_failure_and_not_a_crash()
    {
        // D-214: the pipe closing under the copy threw out of the run, took every other reader with it, and printed
        // only "The pipe is being closed."
        using TempDirectory round = new();
        round.Write("big.prompt.md", new string('x', 4 * 1024 * 1024));
        bool windows = OperatingSystem.IsWindows();
        CliAgentProcess shell = new(windows ? "cmd.exe" : "/bin/sh");

        AgentExit exit = await shell.Run(
            new AgentLaunch(
                round.Root,
                windows ? ["/c", "exit 3"] : ["-c", "exit 3"],
                Path.Combine(round.Root, "big.prompt.md"),
                Path.Combine(round.Root, "big.md"),
                Reader: true,
                TimeSpan.FromMinutes(1)),
            CancellationToken.None);

        Assert.IsFalse(exit.Succeeded);
        Assert.AreEqual(3, exit.ExitCode);
        StringAssert.Contains(exit.Problem, "ended before reading all of its prompt");
    }

    private static string Name(AgentLaunch launch) =>
        Path.GetFileName(launch.Input!)[..^RunRound.PromptSuffix.Length];

    private static async Task<RunRound.Response> Run(string directory, FakeAgentProcess agents, ReaderLimits? readers = null)
    {
        using var gate = Gate.For(directory, services => services.AddSingleton<IAgentProcess>(agents));
        Result<RunRound.Response> ran = await gate.Send<RunRound.Command, RunRound.Response>(
            new RunRound.Command(directory, TimeSpan.Zero, TimeSpan.FromMinutes(1), Readers: readers));

        Assert.IsTrue(ran.IsSuccess, string.Join("; ", ran.Errors.Select(error => error.Message)));
        return ran.Value;
    }

    private static async Task<BuildRun.Place> Prepare(CycleWorkspace workspace, FakeRepository git, bool remediate)
    {
        using var gate = Gate.For(workspace.Root, services => services.AddSingleton<IRepository>(git));
        Result<BuildRun.Place> place = await gate.Send<BuildRun.Prepare, BuildRun.Place>(new BuildRun.Prepare(Cycle(), remediate));

        Assert.IsTrue(place.IsSuccess, string.Join("; ", place.Errors.Select(error => error.Message)));
        return place.Value;
    }

    /// <summary>Starts nothing: records each launch and writes an answer where one is expected.</summary>
    private sealed class FakeAgentProcess : IAgentProcess
    {
        private readonly object _gate = new();

        public List<AgentLaunch> Launches { get; } = [];

        /// <summary>Readers that exit cleanly and write nothing.</summary>
        public HashSet<string> Silent { get; init; } = [];

        /// <summary>What every process writes to its output, or null for an empty object.</summary>
        public string? Answers { get; init; }

        /// <summary>Whether there is no host to start.</summary>
        public bool NoHost { get; init; }

        /// <summary>Readers that exit 1, saying why.</summary>
        public HashSet<string> Failing { get; init; } = [];

        /// <summary>How long each reader runs, so readers overlap.</summary>
        public TimeSpan Hold { get; init; }

        /// <summary>The most readers that were running at once.</summary>
        public int MostAtOnce { get; private set; }

        private int _running;

        public async Task<AgentExit> Run(AgentLaunch launch, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                Launches.Add(launch);
                _running++;
                MostAtOnce = Math.Max(MostAtOnce, _running);
            }

            try
            {
                await Task.Delay(Hold, cancellationToken);
                return await Exit(launch, cancellationToken);
            }
            finally
            {
                lock (_gate)
                {
                    _running--;
                }
            }
        }

        private Task<AgentExit> Exit(AgentLaunch launch, CancellationToken cancellationToken)
        {

            if (NoHost)
            {
                return Task.FromResult(new AgentExit(-1, false, "claude is not on the PATH.", NeverStarted: true));
            }

            string? name = launch.Input is null ? null : Name(launch);

            if (name is not null && Failing.Contains(name))
            {
                return Task.FromResult(new AgentExit(1, false, "API Error: 429 rate_limit_error\nRetry later."));
            }

            if (launch.Output is not null && (name is null || !Silent.Contains(name)))
            {
                return Answer(launch.Output, cancellationToken);
            }

            return Task.FromResult(new AgentExit(0, false, null));
        }

        private async Task<AgentExit> Answer(string output, CancellationToken cancellationToken)
        {
            await File.WriteAllTextAsync(output, Answers ?? "{}", cancellationToken);
            return new AgentExit(0, false, null);
        }
    }

    /// <summary>A directory that is gone after the test.</summary>
    private sealed class TempDirectory : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("sdlc-agents-").FullName;

        public void Write(string name, string text)
        {
            string path = Path.Combine(Root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
