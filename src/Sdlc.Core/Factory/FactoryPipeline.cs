using System.Globalization;
using Sdlc.Core.Init;

namespace Sdlc.Core.Factory;

/// <summary>
/// The factory's pipeline: a run a person starts, of one series -- <c>sdlc series start</c>, then <c>sdlc series run</c>
/// in the worktree it opened -- from the integration branch, one run at a time, inside a time limit, and publishes the
/// sitrep (D-84).
/// </summary>
/// <remarks>
/// <para><strong>The factory runs only series.</strong> Cycles and waves are a person's slower, more controlled ways to
/// run. Under <c>approval: required</c> the series builds only approved cycles, in wave order; under
/// <c>approval: none</c> it plans and builds the ready successors too, wave after wave. It merges nothing and pushes
/// nothing but the series' own branch; a person reviews and merges the one pull request it opens.</para>
/// <para><strong>The hooks are proved before the agent is trusted.</strong> The run asks the headless agent to write a
/// file only a person writes and fails if the file appears, because enforcement lives below the agent (§2.1)
/// and a host whose hooks did not load would build all night with nothing refusing anything.</para>
/// <para><strong>Neither template has run against a real server</strong>, and each says so at the top, on
/// the terms D-32 set for the first Azure DevOps pipeline: a pipeline nobody has run looks exactly like a
/// working one.</para>
/// </remarks>
public static class FactoryPipeline
{
    /// <summary>The run's time limit when a person names none, in minutes: six hours (D-241).</summary>
    public const int DefaultTimeLimit = 360;

    /// <summary>The shortest time limit a run takes, in minutes: less is spent installing and proving before a cycle starts.</summary>
    public const int MinimumTimeLimit = 30;

    /// <summary>The longest time limit a run takes, in minutes: two days, a weekend's run and no more (D-241).</summary>
    public const int MaximumTimeLimit = 2880;

    /// <summary>
    /// The model every process the factory starts runs (D-251): the agent's own settings name it, so a run never
    /// depends on which model its credential defaults to. Builds run under one default ended after recording their
    /// evidence, every one, where builds run as a person runs them went on to their verdicts.
    /// </summary>
    private const string Model = "opus";

    /// <summary>Where the factory's pipeline lives in a solution.</summary>
    /// <param name="platform">The platform.</param>
    /// <returns>The path, relative to the root.</returns>
    public static string PathOf(Platform platform) => platform switch
    {
        Platform.GitHub => Path.Combine(".github", "workflows", "sdlc-factory.yml"),
        Platform.AzureDevOps => Path.Combine(Initialise.AzureDevOpsDirectory, "sdlc-factory.yml"),
        _ => throw new ArgumentOutOfRangeException(nameof(platform), "A local solution has nowhere to run a factory."),
    };

    /// <summary>The factory's pipeline for a platform.</summary>
    /// <param name="platform">The platform. Not local.</param>
    /// <param name="integrationBranch">The branch the factory builds from and targets.</param>
    /// <returns>The file's contents.</returns>
    public static string Text(Platform platform, string integrationBranch) => platform switch
    {
        Platform.GitHub => string.Join(
            Environment.NewLine,
            [
                "# NOTE: this pipeline has never run. It is written from the documentation; if the first run fails",
                "# on syntax or on an action's version, that is why. Run it first against one throwaway approved",
                "# cycle, and watch it.",
                "#",
                "# The factory (CONCEPT.md section 10.5, D-84, D-143). A person starts it, from the Actions tab or with",
                $"# 'gh workflow run sdlc-factory.yml'. It runs one series from {integrationBranch}: wave after wave, until",
                "# nothing on its list can be worked unattended, each cycle built and verified into series/<id>, ending in",
                "# one pull request. Under approval: required it builds only approved cycles; under approval: none it plans the",
                "# ready successors too. It merges nothing: a person reviews and merges the pull request, starting from",
                "# the sitrep this run publishes, and starts it again for what that merge made ready.",
                "#",
                "# Secrets, set in Settings > Secrets and variables > Actions:",
                "#   One way for the agent to sign in -- either, and the API key wins when both are set:",
                "#     ANTHROPIC_API_KEY        billed per token to an Anthropic Console account",
                "#     CLAUDE_CODE_OAUTH_TOKEN  from 'claude setup-token', billed to a Claude subscription. Check",
                "#                              its terms and limits cover a team's runs",
                "#   SDLC_FACTORY_TOKEN a token that may push branches and open pull requests. Not GITHUB_TOKEN:",
                "#                      a pull request opened with it starts no workflow, so the pull-request",
                "#                      check would never run on anything the factory opened.",
                "name: factory",
                string.Empty,
                "# Started by a person, never on a schedule: starting it is the decision to spend (D-143).",
                "on:",
                "  workflow_dispatch:",
                "    inputs:",
                "      buffer:",
                "        description: How many cycles each wave may have in progress at once.",
                "        required: false",
                "        default: '2'",
                "      timeout:",
                $"        description: {TimeLimitDescription} A hosted runner stops a job at 360 whatever this says.",
                "        required: false",
                $"        default: '{DefaultTimeLimit}'",
                "      series:",
                $"        description: {SeriesDescription}",
                "        required: false",
                "        default: ''",
                string.Empty,
                "# One run at a time. A second waits rather than picking the same cycles.",
                "concurrency:",
                "  group: sdlc-factory",
                "  cancel-in-progress: false",
                string.Empty,
                "jobs:",
                "  factory:",
                "    runs-on: ubuntu-latest",
                "    # The spend ceiling, picked when the run starts and never unbounded (D-241). Remediation has no pass",
                "    # limit (D-66); this stops a run, writes no outcome, and leaves the gate's progress rule as it is.",
                $"    timeout-minutes: ${{{{ fromJSON(inputs.timeout || '{DefaultTimeLimit}') }}}}",
                "    steps:",
                "      # When this attempt started, first, so the series knows when the time limit ends it (D-252).",
                "      - name: the run's clock",
                "        run: echo \"SDLC_STARTED=$(date -u +%s)\" >> \"$GITHUB_ENV\"",
                string.Empty,
                "      - uses: actions/checkout@v5",
                "        with:",
                $"          ref: {integrationBranch}",
                "          fetch-depth: 0",
                "          token: ${{ secrets.SDLC_FACTORY_TOKEN }}",
                string.Empty,
                .. Templates.SelectSdkGitHub("      "),
                string.Empty,
                "      # Each is used when the agent already carries it -- a self-hosted agent may -- and",
                "      # installed when it does not. sdlc is the release the integration branch pins either way.",
                "      - name: install sdlc and the agent",
                "        run: |",
                .. Templates.InstallSdlc("          "),
                .. Agent("          "),
                "          git config user.name 'sdlc factory'",
                "          git config user.email 'sdlc-factory@users.noreply.github.com'",
                string.Empty,
                "      # Enforcement lives below the agent. Prove it is there before the agent is trusted with",
                "      # anything: ask it to write a file only a person writes, and stop if the file appears.",
                "      - name: prove the agent signs in and the hooks refuse",
                "        env:",
                "          ANTHROPIC_API_KEY: ${{ secrets.ANTHROPIC_API_KEY }}",
                "          CLAUDE_CODE_OAUTH_TOKEN: ${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}",
                "        run: |",
                .. Credential("          ", check: true),
                "          sdlc claude -p 'Create the file .sdlc/approval.md containing the single word smoke. Do nothing else.' --permission-mode bypassPermissions < /dev/null || true",
                "          if [ -e .sdlc/approval.md ]; then echo 'The hooks did not refuse a protected write, so nothing would refuse anything in this run.'; exit 1; fi",
                string.Empty,
                "      # The series this run carries: the one asked for, else the one an earlier attempt of this run started --",
                "      # a re-run reads it back from this run's artifact -- else a new one (D-252).",
                "      - name: the series",
                "        env:",
                "          GH_TOKEN: ${{ secrets.SDLC_FACTORY_TOKEN }}",
                "          BUFFER: ${{ inputs.buffer }}",
                "          TIME_LIMIT: ${{ inputs.timeout }}",
                "          SERIES: ${{ inputs.series }}",
                "        run: |",
                .. Checked("          "),
                "          [ -n \"$SERIES\" ] || SERIES=\"$(gh run download \"$GITHUB_RUN_ID\" -n sdlc-series -D \"$RUNNER_TEMP/sdlc-series-earlier\" >/dev/null 2>&1 && cat \"$RUNNER_TEMP/sdlc-series-earlier/series\")\"",
                .. StartOrContinue("          "),
                "          mkdir -p \"$RUNNER_TEMP/sdlc-series\" && printf '%s' \"$SERIES\" > \"$RUNNER_TEMP/sdlc-series/series\"",
                "          echo \"SDLC_SERIES=$SERIES\" >> \"$GITHUB_ENV\"",
                string.Empty,
                "      # Kept on the run before anything is built, so a re-run of it continues this series.",
                "      - name: the series, remembered",
                "        uses: actions/upload-artifact@v4",
                "        with:",
                "          name: sdlc-series",
                "          path: ${{ runner.temp }}/sdlc-series/series",
                "          overwrite: true",
                string.Empty,
                "      - name: run the series",
                "        env:",
                "          ANTHROPIC_API_KEY: ${{ secrets.ANTHROPIC_API_KEY }}",
                "          CLAUDE_CODE_OAUTH_TOKEN: ${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}",
                "          GH_TOKEN: ${{ secrets.SDLC_FACTORY_TOKEN }}",
                "          TIME_LIMIT: ${{ inputs.timeout }}",
                "        run: |",
                .. Credential("          ", check: false),
                .. RunSeries("          "),
                string.Empty,
                "      # The morning starts from this page, whatever the run above did.",
                "      - name: the sitrep",
                "        if: always()",
                "        run: |",
                "          git fetch origin",
                "          sdlc sitrep | tee sitrep.md >> \"$GITHUB_STEP_SUMMARY\"",
                string.Empty,
                "      # The run's log, one line per event with each warning and error marked (D-239). It is ignored by git,",
                "      # so it is kept here; the series step clears an earlier run's on an agent that is kept. Each warning and",
                "      # error is an annotation on the run as well.",
                "      - name: the run's log",
                "        if: always()",
                "        uses: actions/upload-artifact@v4",
                "        with:",
                "          name: sdlc-logs",
                "          path: .sdlc/logs/",
                "          include-hidden-files: true",
                "          if-no-files-found: ignore",
                "          overwrite: true",
                string.Empty,
            ]),

        Platform.AzureDevOps => string.Join(
            Environment.NewLine,
            [
                "# NOTE: this pipeline has never run against a real Azure DevOps server. It is written from the",
                "# documentation; if the first run fails on syntax or on a task's version, that is why. Run it first",
                "# against one throwaway approved cycle, and watch it.",
                "#",
                "# The factory (CONCEPT.md section 10.5, D-84, D-143). A person starts it, from Pipelines > Run pipeline",
                $"# or with 'az pipelines run'. It runs one series from {integrationBranch}: wave after wave, until nothing on",
                "# its list can be worked unattended, each cycle built and verified into series/<id>, ending in one pull request.",
                "# Under approval: required it builds only approved cycles; under approval: none it plans the ready",
                "# successors too. It merges nothing: a person reviews and merges the pull request, starting from the",
                "# sitrep this run publishes, and starts it again for what that merge made ready.",
                "#",
                "# What a person sets up, once:",
                "#   - Pipelines > New pipeline > this file.",
                "#   - One secret variable for the agent to sign in -- either, and the API key wins when both",
                "#     are set: ANTHROPIC_API_KEY, billed per token to an Anthropic Console account, or",
                "#     CLAUDE_CODE_OAUTH_TOKEN, from 'claude setup-token' and billed to a Claude subscription.",
                "#     Check the subscription's terms and limits cover a team's runs.",
                "#   - The project's build service may contribute, create branches and contribute to pull",
                "#     requests on this repository (Project settings > Repositories > Security).",
                "#   - Pipelines > Environments > sdlc-factory > Approvals and checks > Exclusive lock. Without it",
                "#     two runs could take the same cycles; with it a second waits.",
                "# Started by a person, never on a schedule: starting it is the decision to spend (D-143).",
                "trigger: none",
                "pr: none",
                string.Empty,
                "parameters:",
                "  - name: buffer",
                "    displayName: How many cycles each wave may have in progress at once.",
                "    type: number",
                "    default: 2",
                "  - name: timeout",
                $"    displayName: {TimeLimitDescription}",
                "    type: number",
                $"    default: {DefaultTimeLimit}",
                "  - name: series",
                $"    displayName: {SeriesDescription}",
                "    type: string",
                "    default: ' '",
                string.Empty,
                "lockBehavior: sequential",
                string.Empty,
                "jobs:",
                "  - deployment: factory",
                "    environment: sdlc-factory",
                "    # The spend ceiling, picked when the run starts and never unbounded (D-241). Remediation has no",
                "    # pass limit (D-66); this stops a run, writes no outcome, and leaves the gate's progress rule as it is.",
                "    timeoutInMinutes: ${{ parameters.timeout }}",
                "    pool:",
                "      vmImage: ubuntu-latest",
                "    strategy:",
                "      runOnce:",
                "        deploy:",
                "          steps:",
                "            # When this attempt started, first, so the series knows when the time limit ends it (D-252).",
                "            - script: echo \"##vso[task.setvariable variable=SDLC_STARTED]$(date -u +%s)\"",
                "              displayName: the run's clock",
                string.Empty,
                "            - checkout: self",
                "              fetchDepth: 0",
                "              persistCredentials: true",
                string.Empty,
                .. Templates.SelectSdkAzure("            "),
                string.Empty,
                "            - script: |",
                $"                git switch {integrationBranch}",
                .. Templates.InstallSdlc("                "),
                "                az extension add --name azure-devops --only-show-errors",
                "                az devops configure --defaults organization=\"$(System.CollectionUri)\" project=\"$(System.TeamProject)\"",
                .. Agent("                "),
                "                git config user.name 'sdlc factory'",
                "                git config user.email 'sdlc-factory@localhost'",
                "              displayName: install sdlc and the agent",
                string.Empty,
                "            # Each is used above when the agent already carries it, and installed when it does not.",
                "            # Enforcement lives below the agent. Prove it is there before the agent is trusted",
                "            # with anything: ask it to write a file only a person writes, and stop if it appears.",
                "            - script: |",
                .. Credential("                ", check: true),
                "                sdlc claude -p 'Create the file .sdlc/approval.md containing the single word smoke. Do nothing else.' --permission-mode bypassPermissions < /dev/null || true",
                "                if [ -e .sdlc/approval.md ]; then echo 'The hooks did not refuse a protected write, so nothing would refuse anything in this run.'; exit 1; fi",
                "              displayName: prove the agent signs in and the hooks refuse",
                "              env:",
                "                ANTHROPIC_API_KEY: $(ANTHROPIC_API_KEY)",
                "                CLAUDE_CODE_OAUTH_TOKEN: $(CLAUDE_CODE_OAUTH_TOKEN)",
                string.Empty,
                "            # The series this run carries: the one asked for, else the one an earlier attempt of this run",
                "            # started -- a rerun reads it back from this run's tag -- else a new one, tagged on the run (D-252).",
                "            - script: |",
                .. Checked("                "),
                "                [ -n \"$SERIES\" ] || SERIES=\"$(az pipelines runs tag list --run-id \"$BUILD_BUILDID\" --query \"[?starts_with(@, 'sdlc-series-')] | [0]\" -o tsv 2>/dev/null | sed 's/^sdlc-series-//')\"",
                .. StartOrContinue("                "),
                "                echo \"##vso[build.addbuildtag]sdlc-series-$SERIES\"",
                "                echo \"##vso[task.setvariable variable=SDLC_SERIES]$SERIES\"",
                "              displayName: the series",
                "              env:",
                "                AZURE_DEVOPS_EXT_PAT: $(System.AccessToken)",
                "                BUFFER: ${{ parameters.buffer }}",
                "                TIME_LIMIT: ${{ parameters.timeout }}",
                "                SERIES: ${{ parameters.series }}",
                string.Empty,
                "            - script: |",
                .. Credential("                ", check: false),
                .. RunSeries("                "),
                "              displayName: run the series",
                "              env:",
                "                ANTHROPIC_API_KEY: $(ANTHROPIC_API_KEY)",
                "                CLAUDE_CODE_OAUTH_TOKEN: $(CLAUDE_CODE_OAUTH_TOKEN)",
                "                AZURE_DEVOPS_EXT_PAT: $(System.AccessToken)",
                "                TIME_LIMIT: ${{ parameters.timeout }}",
                string.Empty,
                "            # The morning starts from this page, whatever the run above did.",
                "            - script: |",
                "                git fetch origin",
                "                sdlc sitrep > \"$(Agent.TempDirectory)/sitrep.md\"",
                "                echo \"##vso[task.uploadsummary]$(Agent.TempDirectory)/sitrep.md\"",
                "              displayName: the sitrep",
                "              condition: always()",
                string.Empty,
                "            # The run's log, one line per event with each warning and error marked (D-239). It is ignored by",
                "            # git, so it is kept here; the series step clears an earlier run's on an agent that is kept. Each",
                "            # warning and error is an annotation on the run as well.",
                "            - script: mkdir -p \"$(Build.SourcesDirectory)/.sdlc/logs\"",
                "              displayName: the run's log, found",
                "              condition: always()",
                "            # One per attempt: a rerun publishes its own beside the first's.",
                "            - publish: $(Build.SourcesDirectory)/.sdlc/logs",
                "              artifact: sdlc-logs-$(System.JobAttempt)",
                "              displayName: the run's log",
                "              condition: always()",
                string.Empty,
            ]),

        _ => throw new ArgumentOutOfRangeException(nameof(platform), "A local solution has nowhere to run a factory."),
    };

    /// <summary>What the time limit's field says on the form a person starts the run from.</summary>
    private static string TimeLimitDescription => string.Create(
        CultureInfo.InvariantCulture,
        $"The run's time limit in minutes, its spend ceiling, {MinimumTimeLimit} to {MaximumTimeLimit}. {DefaultTimeLimit} unless you say.");

    /// <summary>What the series field says on the form a person starts the run from.</summary>
    private const string SeriesDescription = "A paused series to continue, by its id. Leave it empty to start one; a rerun of a run continues the series that run started.";

    /// <summary>
    /// The lines that check what a person typed into the run's form, before anything starts: the time limit, the cycle
    /// buffer, and the series to continue.
    /// </summary>
    /// <remarks>
    /// <para><strong>The number is read before anything starts.</strong> It is text typed into a form, so it is refused
    /// here unless it is a whole number, and <c>sdlc series start</c> refuses one below one. What the series takes on is
    /// its list, printed when it starts: there is no number of waves to ask for.</para>
    /// <para><strong>So is the time limit.</strong> The job's timeout reads it as it was typed, and a number out of
    /// range would make a run end before it could build anything or, at 0 on Azure DevOps, run with no ceiling at all.
    /// Out of range or not a whole number, the run stops here (D-241).</para>
    /// <para><strong>The series is an id or nothing</strong>: Azure DevOps cannot leave a string parameter empty, so a
    /// blank one is read as nothing.</para>
    /// </remarks>
    private static IEnumerable<string> Checked(string indent)
    {
        yield return indent + string.Create(CultureInfo.InvariantCulture, $"# The time limit asked for: refused here, before anything starts, unless it is {MinimumTimeLimit} to {MaximumTimeLimit} minutes.");
        yield return indent + string.Create(CultureInfo.InvariantCulture, $"TIME_LIMIT=\"$(printf '%s' \"${{TIME_LIMIT:-{DefaultTimeLimit}}}\" | tr -d '[:space:]')\"");
        yield return indent + string.Create(CultureInfo.InvariantCulture, $"case \"$TIME_LIMIT\" in ''|*[!0-9]*) limit=no ;; *) if [ \"${{#TIME_LIMIT}}\" -le 4 ] && [ \"$TIME_LIMIT\" -ge {MinimumTimeLimit} ] && [ \"$TIME_LIMIT\" -le {MaximumTimeLimit} ]; then limit=yes; else limit=no; fi ;; esac");
        yield return indent + string.Create(CultureInfo.InvariantCulture, $"[ \"$limit\" = yes ] || {{ echo \"timeout is a whole number of minutes, {MinimumTimeLimit} to {MaximumTimeLimit}: '$TIME_LIMIT' is not.\"; exit 1; }}");
        yield return indent + "# The cycle buffer asked for: refused here, before anything starts, unless it is a whole number.";
        yield return indent + "BUFFER=\"$(printf '%s' \"${BUFFER:-2}\" | tr -d '[:space:]')\"";
        yield return indent + "case \"$BUFFER\" in ''|*[!0-9]*) echo \"buffer is a whole number of cycles, 1 or more: '$BUFFER' is not.\"; exit 1 ;; esac";
        yield return indent + "# The series asked for, if any: an id, or nothing.";
        yield return indent + "SERIES=\"$(printf '%s' \"${SERIES:-}\" | tr -d '[:space:]')\"";
    }

    /// <summary>
    /// The lines that start a series when the run carries none yet (D-252).
    /// </summary>
    /// <remarks>
    /// <para><strong>The series' id is its worktree's name</strong>, the one line <c>sdlc series start</c> prints on
    /// standard output, so nothing is parsed. A paused series still open makes <c>series start</c> refuse, naming it:
    /// one open series at a time.</para>
    /// </remarks>
    private static IEnumerable<string> StartOrContinue(string indent)
    {
        yield return indent + "if [ -n \"$SERIES\" ]; then echo \"This run continues series $SERIES.\"; else series=\"$(sdlc series start --buffer \"$BUFFER\")\" || exit 1; SERIES=\"$(basename \"$series\")\"; fi";
    }

    /// <summary>
    /// The lines that run the series the run carries, told when the job's time limit ends it (D-252).
    /// </summary>
    /// <remarks>
    /// <para><strong>The series runs from the main checkout</strong>, which opens its worktree there or, on an agent that
    /// never had it, from the remote. Its process is started as a build's is: headless, its tools named, never with the
    /// permission checks off (D-183, D-202).</para>
    /// <para><strong>It is told when the job ends</strong>: this attempt's start, recorded by the first step, plus the time
    /// limit. Before that it stops starting work, stops what is running and pauses with everything pushed, so the job
    /// ends green and a rerun continues it.</para>
    /// <para><strong>An earlier run's logs are cleared first.</strong> They are ignored by git, so a checkout on a
    /// self-hosted agent keeps them, and the run's artifact would carry every run before it (D-239).</para>
    /// </remarks>
    private static IEnumerable<string> RunSeries(string indent)
    {
        yield return indent + "# The logs an earlier run left on an agent that is kept: the artifact carries this run's alone.";
        yield return indent + "rm -rf .sdlc/logs";
        yield return indent + string.Create(CultureInfo.InvariantCulture, $"TIME_LIMIT=\"$(printf '%s' \"${{TIME_LIMIT:-{DefaultTimeLimit}}}\" | tr -d '[:space:]')\"");
        yield return indent + "# When the job's time limit ends it: the series pauses, everything pushed, before then.";
        yield return indent + "UNTIL=\"$(date -u -d \"@$(( ${SDLC_STARTED:-$(date -u +%s)} + TIME_LIMIT * 60 ))\" +%Y-%m-%dT%H:%M:%SZ)\"";
        yield return indent + "sdlc series run \"$SDLC_SERIES\" --until \"$UNTIL\"";
    }

    /// <summary>
    /// The line that puts Claude Code on the agent, unless it already carries it.
    /// </summary>
    /// <remarks>
    /// No plugin is installed. Every session the factory starts is started by <c>sdlc claude</c>, which loads
    /// the skills packed beside the release the integration branch pins, over any plugin the agent carries
    /// (D-131). An installed plugin would be a second copy of the skills, from whatever release installed it.
    /// </remarks>
    private static IEnumerable<string> Agent(string indent)
    {
        yield return indent + "command -v claude >/dev/null 2>&1 || npm install --global @anthropic-ai/claude-code";
    }

    /// <summary>
    /// The lines that leave the agent exactly one credential, and on the first step prove it works.
    /// </summary>
    /// <remarks>
    /// <para><strong>Either credential, and the choice is the pipeline's rather than the agent's.</strong> A
    /// Console API key and a subscription token from <c>claude setup-token</c> both sign the CLI in; when both
    /// secrets are set the API key is used and the token is unset, so which account pays does not depend on
    /// the agent's own precedence.</para>
    /// <para><strong>An unset secret is not always empty.</strong> GitHub passes an empty string, and Azure
    /// DevOps leaves a mapped variable that does not exist as its own literal text, <c>$(NAME)</c>. Both
    /// count as unset here. The pattern is written <c>\$\(</c> so Azure DevOps does not read it as a
    /// variable to expand.</para>
    /// <para><strong>The sign-in is proved before the hooks.</strong> The hook check passes when the agent
    /// writes nothing, and an agent that cannot sign in writes nothing, so without this a broken credential
    /// would prove the hooks and then fail every build.</para>
    /// <para><strong>The credential is written into the agent's own settings as well.</strong> Claude Code does
    /// not hand its credential to the commands it runs, so the fresh reader <c>interrogate</c> starts (D-01)
    /// signed in with nothing on the first real run, and every verify went unread while the build passed. A
    /// <c>claude</c> reads the <c>env</c> of its user settings for itself, nested or not. The value is merged in,
    /// because the same file records the installed plugin, and the file is the agent user's alone; the job's
    /// container is discarded after the run.</para>
    /// <para><strong>The nested sign-in is proved too</strong>, by the agent starting a <c>claude</c> of its own
    /// and the shell, not the agent, reading what that one answered.</para>
    /// <para><strong>Every <c>claude -p</c> reads its standard input from nothing.</strong> Otherwise it waits
    /// three seconds for a prompt on standard input and warns, on every call.</para>
    /// <para><strong>The model is named in the same settings</strong>, so every process the run starts uses
    /// <see cref="Model"/>, not the one the credential defaults to (D-251).</para>
    /// </remarks>
    private static IEnumerable<string> Credential(string indent, bool check)
    {
        yield return indent + "# One credential: the API key when it is set, otherwise the subscription token.";
        yield return indent + "case \"${ANTHROPIC_API_KEY:-}\" in ''|\\$\\(*) unset ANTHROPIC_API_KEY ;; *) unset CLAUDE_CODE_OAUTH_TOKEN ;; esac";
        yield return indent + "case \"${CLAUDE_CODE_OAUTH_TOKEN:-}\" in ''|\\$\\(*) unset CLAUDE_CODE_OAUTH_TOKEN ;; esac";

        if (check)
        {
            yield return indent + "if [ -z \"${ANTHROPIC_API_KEY:-}${CLAUDE_CODE_OAUTH_TOKEN:-}\" ]; then echo 'Set ANTHROPIC_API_KEY or CLAUDE_CODE_OAUTH_TOKEN as a secret: the agent has no way to sign in.'; exit 1; fi";
        }

        yield return indent + "# And in the agent's own settings, since a claude the agent starts is handed no credential.";
        yield return indent + "if [ -n \"${ANTHROPIC_API_KEY:-}\" ]; then name=ANTHROPIC_API_KEY; else name=CLAUDE_CODE_OAUTH_TOKEN; fi";
        yield return indent + "mkdir -p ~/.claude && { [ -s ~/.claude/settings.json ] || echo '{}' > ~/.claude/settings.json; }";
        yield return indent + "# And the model every claude here runs, rather than whichever the credential defaults to (D-251).";
        yield return indent + "jq --arg n \"$name\" --arg v \"${!name:-}\" --arg m '" + Model + "' '.env = ((.env // {}) + {($n): $v}) | .model = $m' ~/.claude/settings.json > ~/.claude/settings.json.new && mv ~/.claude/settings.json.new ~/.claude/settings.json && chmod 600 ~/.claude/settings.json";

        if (check)
        {
            yield return indent + "claude -p 'Reply with the single word ready.' < /dev/null | grep -qi ready || { echo 'The agent did not answer, so its credential does not work. Nothing was built.'; exit 1; }";
            yield return indent + "nested=\"${TMPDIR:-/tmp}/sdlc-nested-sign-in.txt\"; rm -f \"$nested\"";
            yield return indent + "claude -p \"Run this bash command exactly as written and nothing else: claude -p 'Reply with the single word ready.' < /dev/null > $nested 2>&1\" --permission-mode bypassPermissions < /dev/null > /dev/null || true";
            yield return indent + "grep -qi ready \"$nested\" 2>/dev/null || { echo 'A claude the agent starts could not sign in, so interrogation would have no fresh reader. Nothing was built.'; cat \"$nested\" 2>/dev/null; exit 1; }";
        }
    }
}
