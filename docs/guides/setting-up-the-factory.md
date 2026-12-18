# Setting up the factory

From an adopted solution to a pipeline that builds your approved plans whenever you start it, step by step. Allow
an hour the first time. `running-the-factory.md` is what you do every day once it is running; this is the
part you do once.

**What you will have at the end:** a pipeline you start, which runs one series: wave after wave, until nothing on
its list can be worked, every plan you approved and admitted is built and verified into one branch,
`series/<id>`, in wave order — and under `approval: none` the ready successors are planned and built too — ending
in one pull request, whose body is the series' report. When it finishes you read that, and the sitrep, and merge. Nothing
schedules it: starting it is the decision to spend (D-143). **It never merges anything itself,
and it never writes a file only a person writes.**

**Step 7 is a watched first run against a cycle you do not care about.** A pipeline that is wrong
somewhere fails on its first run, and that is the run to spend on a throwaway.

The steps are written for **Azure DevOps**. GitHub differs only in step 6, which has a section of its own.

## Before you start

| You need | Check it with |
|---|---|
| an adopted solution with a remote on Azure DevOps or GitHub, and its pull-request check working | `sdlc doctor` — the `the guarantee` line is sound, and `adopting-the-framework.md` step 8 is done |
| permission to create pipelines, variables and environments in the project | the project's **Project Administrators** group has all three |
| permission to change the repository's security settings | the same group |
| the `sdlc` binary on your machine | `sdlc version` |

## 1. Choose how the agent signs in

The factory runs Claude Code headless — the same `claude` command you use, with no person at the keyboard.
It needs one credential, and **either of these works**:

| | API key | Subscription token |
|---|---|---|
| Secret name | `ANTHROPIC_API_KEY` | `CLAUDE_CODE_OAUTH_TOKEN` |
| Where it comes from | the Anthropic Console: **API keys > Create key** | run `claude setup-token` on your machine and sign in with your Claude account |
| Who pays | the Console account, per token | your Claude subscription, inside its usage limits |
| Good for | a team that depends on the factory's runs | trying the factory out, on your own plan |
| Watch out for | the bill: a run is bounded by the time limit you start it with, six hours unless you say, not by a budget | **the plan's usage limits** — a long run can run out partway, and those cycles end *did not finish* — and whether its terms allow a team's shared pipeline |

**Set one.** If both are set, the pipeline uses the API key and ignores the token, so who pays never
depends on anything else.

Keep the value somewhere safe until step 6; you paste it there once and never see it again.

## 2. Get the tools onto the agent

A run needs two things on the machine that runs it: the `sdlc` binary and Claude Code. The skills and hooks
ride inside the binary's package, and the pipeline starts every session with `sdlc claude`, which loads the
ones the pinned release carries (D-131). **The pipeline uses each tool the agent already carries, and
installs whatever is missing**, so there are three ways to do this step:

| | The factory's agent image | Your own agent | Microsoft's hosted agents |
|---|---|---|---|
| What you do | build the image from this repository on a Linux host with Docker, and run it as a service, below | install `sdlc` and Claude Code on it once — `installing-the-plugin.md` — and register it in an agent pool | put the `sdlc` package on a feed the agent can read, below |
| Each run | a fresh container that installs nothing | installs nothing, so it starts faster | installs both |
| When you upgrade | nothing: each run installs the release its branch pins from nuget.org. Rebuild the image to refresh what it carries — [the factory's index, Upgrading](../../factory/README.md#sdlc-factory-agentservice) | nothing: the run installs the release its branch pins | nothing |
| Good for | a self-hosted factory: no feed needed, and the binary and plugin always from one release | an agent you already maintain | no machine of your own, if six hours is long enough: a hosted job ends there whatever time limit you start it with |

### With the factory's agent image

What the image holds, and why, is [`../../factory/README.md`](../../factory/README.md). On a Linux machine that
exists for this, such as a build VM, and **not your own computer** (a job there can use the host's Docker):

1. **Make a pool for it.** **Organization settings > Agent pools > Add pool**, *Self-hosted*, named for
   the factory (for example `<solution>-Factory`), with access granted to your project. Only factory runs
   land on it.
2. **Make its token.** **User settings > Personal access tokens > New token**, scoped to **Agent Pools
   (Read & manage)** and nothing else. It registers the agent, and no job is handed it.
3. **Build and run it**, from a checkout of this repository at your release:

   ```sh
   docker build -f factory/Dockerfile -t ai-sdlc-factory-agent .
   sudo install -m 600 /dev/null /etc/sdlc-factory-agent.env
   sudo cp factory/sdlc-factory-agent.service /etc/systemd/system/
   ```

   Put four lines in `/etc/sdlc-factory-agent.env`: `AZP_URL=https://dev.azure.com/<organization>`,
   `AZP_POOL=<the pool>`, `AZP_TOKEN=<the token>` and `AZP_AGENT_NAME=<a name>`. Then:

   ```sh
   sudo systemctl daemon-reload
   sudo systemctl enable --now sdlc-factory-agent
   ```

   The unit shares two things of the host's with the agent: the job's work folder, `/azp/_work`, at the same path,
   and the host's network. A container a job starts runs on the host's engine, so without them it sees an empty
   folder where the job's files should be, and publishes its ports where the agent cannot reach them. The unit
   empties that folder before each job. **The agent shares every port the host has**, which is one more reason the
   host exists for it alone.

4. **Check it is online**: the pool lists the agent as *Online* within a minute. If not,
   `journalctl -u sdlc-factory-agent` says why.

In step 4, point the pipeline at the pool (`name: <the pool>` under `pool:`), and skip the feed below.

### With your own agent, or Microsoft's

**`sdlc` is pinned either way.** The run restores the release the integration branch pins in
`.config/dotnet-tools.json`, and an agent carrying a different version runs that one instead, because the
version a pull request is judged by is not the agent's to decide (D-131). `sdlc` comes from nuget.org,
with the skills inside it, and Claude Code from npm, so neither needs a feed of your own.

On your own agent, point the pipeline at its pool — replace `vmImage: ubuntu-latest` with
`name: <your pool>` under `pool:` — and skip to step 3.

**A solution needs nothing extra to reach nuget.org**, unless its own `nuget.config` clears the default
sources. If it does, add nuget.org back beside your own feeds, or the restore step stops and says so.

## 3. Push the integration branch

Approved plans wait on an integration branch, and finished cycles land back on it. It is `development`
unless `solution.md` names another under `integration_branch`. **Adoption created it locally** and
switched to it, so the factory's half is putting it on the remote:

```pwsh
git switch development
git push -u origin development
```

A solution adopted before adoption created it has no `development` yet, and `sdlc doctor` says so; there,
`git switch -c development` from your default branch first.

## 4. Write the factory's pipeline, and merge it by pull request

Nothing is pushed straight to `development` — adoption's step 8 made it pull requests only — so the pipeline
arrives on a branch of its own:

```pwsh
git switch -c add-factory-pipeline development
```

```pwsh
sdlc factory
```

It writes `.azuredevops/sdlc-factory.yml` — or `.github/workflows/sdlc-factory.yml` on GitHub — and prints
what step 6 sets up. Commit it, push the branch, and open its pull request into `development`:

```pwsh
git add .azuredevops/sdlc-factory.yml
git commit -m "Add the factory's pipeline"
git push -u origin add-factory-pipeline
```

**It needs no cycle.** The pull-request check passes a change that carries only what `sdlc factory` writes,
by writing the file again and comparing (`CONCEPT.md` D-133), so the file merges like an upgrade rather than as
work somebody has to plan.

## 5. Protect the integration branch

Give `development` the same build validation policy as your default branch — `adopting-the-framework.md`
step 8 walks it. Every change into `development` now arrives by a pull request, and the check runs on each.

**Set the policy's build expiration to *Immediately*.** Then every open pull request is checked again when
another merges, which is what catches two pull requests that each pass alone and break together.

**Add a required reviewer, if you want one.** The framework does not decide who reviews; without one,
code the factory wrote reaches `development` read by nobody but whoever clicks merge.

## 6. Set up the pipeline in Azure DevOps

Four things, once.

**a. Create the pipeline.** **Pipelines > New pipeline > Azure Repos Git >** your repository **> Existing
Azure Pipelines YAML file >** branch `development`, path `/.azuredevops/sdlc-factory.yml` **> Save** (not
Run — it needs its secret first).

**b. Add the credential.** On the new pipeline: **Edit > Variables > New variable.** Name it
`ANTHROPIC_API_KEY` or `CLAUDE_CODE_OAUTH_TOKEN`, from step 1. Paste the value, tick **Keep this value
secret**, and save.

**c. Let the pipeline push branches and open pull requests.** **Project settings > Repositories >** your
repository **> Security.** Find the user named **`<project> Build Service (<organization>)`** and set:

| Permission | Set to |
|---|---|
| Contribute | Allow |
| Create branch | Allow |
| Contribute to pull requests | Allow |

**d. One run at a time.** **Pipelines > Environments > New environment**, name `sdlc-factory`, resource
*None*. Then on it: **⋮ > Approvals and checks > + > Exclusive lock > Create.** Without it, two runs could
pick the same cycles; with it, a second run waits for the first.

## 6, on GitHub instead

**Settings > Secrets and variables > Actions > New repository secret**, twice:

| Secret | What |
|---|---|
| `ANTHROPIC_API_KEY` or `CLAUDE_CODE_OAUTH_TOKEN` | from step 1 |
| `SDLC_FACTORY_TOKEN` | a fine-grained personal access token for this repository with **Contents** and **Pull requests** set to *Read and write* |

**It has to be a token of your own, not `GITHUB_TOKEN`.** A pull request opened with `GITHUB_TOKEN` starts
no workflow, so the pull-request check would never run on anything the factory opened. One run at a time is
already in the file (`concurrency`); there is nothing to set.

## 7. The first run, watched

Use a cycle you do not care about — a one-line change to a README is enough.

1. Define it as usual: `/sdlc:intent`, then spec and plan, interrogated, and approve it by your rename.
2. Admit the plan to `development`: `/sdlc:pr <id> --plan`, and merge that pull request once its check
   passes. Its branch is deleted on merge.
3. Confirm it is waiting:

   ```pwsh
   sdlc cycles --queued
   ```

4. Run the pipeline by hand: **Pipelines >** the factory **> Run pipeline**, branch `development`.

Watch the steps. Each one stops the run with a sentence saying why, so the first failure tells you which
step of this guide to revisit:

| Step | What a pass looks like |
|---|---|
| install sdlc and the agent | each is installed at your version, or reported as already on this agent |
| prove the agent signs in and the hooks refuse | the agent answers, a `claude` the agent starts answers too, then the agent is refused a write to `.sdlc/approval.md`, and the file never appears |
| run the series | `series/<id>` opened from `development`, the cycle built into it, and one pull request opened into `development` |
| the sitrep | the run's summary |

**It worked when** the pull request exists, its check has run on it, and the run's summary shows the
sitrep. Review the pull request as you would a person's, and merge it — or close it; it was a throwaway.

## 8. Start it when there is work

There is no schedule to switch on. When `sdlc cycles --queued` lists what you want built, start the pipeline —
from the Actions tab or Pipelines > Run pipeline, or `gh workflow run sdlc-factory.yml` / `az pipelines run
--name <its name>` — and set `buffer` to how many cycles each wave may have in progress at once, 2 unless you say, and `timeout` to the
run's time limit in minutes, its spend ceiling, 360 unless you say and 30 to 2880 (D-241) — `sdlc factory run --buffer
<n> --timeout <minutes>` passes both; the series takes on its list, printed with its size when it starts. Start it before you leave and it has run by the
morning; start it again once your merges have made the next cycles ready.

From here, `running-the-factory.md` is the routine: admit plans, start a run, read the sitrep, merge.

## When something goes wrong

| What you see | Why | What to do |
|---|---|---|
| *Set ANTHROPIC_API_KEY or CLAUDE_CODE_OAUTH_TOKEN as a secret* | the pipeline has no credential | step 6b — and check the variable is on **this** pipeline, spelled exactly |
| *The agent did not answer, so its credential does not work* | the key was revoked, the token expired, or the subscription is out of usage | make a new one (step 1) and replace the secret |
| *A claude the agent starts could not sign in* | the credential did not reach `~/.claude/settings.json` on the agent, where every `claude` reads it; the agent's own sign-in passed, so the secret is fine. Claude Code hands its commands no credential, so without that file `interrogate`'s fresh reader signs in with nothing | the lines after it name the reader's error. Check `jq` is on the agent and its home is writable; the factory image carries both |
| *The hooks did not refuse a protected write* | the plugin's hooks did not load, so nothing would refuse anything in this run | the agent is started with `sdlc claude`, which loads the plugin packed in the pinned release: check the install step restored that release and `sdlc claude --version` answers on the agent. The run stopped before building, which is the point |
| the `sdlc` install fails: *pins no sdlc release* or *no feed this run can reach* | the integration branch has no `.config/dotnet-tools.json` yet, or the solution's `nuget.config` hides nuget.org | run adoption on the integration branch and commit the manifest; otherwise add nuget.org back to the sources (step 2) |
| the image's agent never shows *Online* | the token is wrong, expired, or not scoped to Agent Pools, or `AZP_POOL` names a pool that does not exist | `journalctl -u sdlc-factory-agent`: *VS30063* is the token; a pool error names the pool |
| a step fails with *permission denied* on `/var/run/docker.sock` | the container is not in the socket's group | run it through the service file, which adds the group, rather than a bare `docker run` |
| a container the job starts sees an empty folder where the job's files should be, and an empty root-owned folder appears on the host under `/azp/_work` | the job's `docker run -v` is resolved on the host, and the agent's work folder is not shared with it | install the unit this release ships, which mounts `/azp/_work` at the same path ([the factory's index](../../factory/README.md#sdlc-factory-agentservice)): copy it, `daemon-reload`, restart |
| a test can't reach a container the job started on `localhost` | the container published its port on the host's `localhost`, which the agent's own does not reach | the same: the unit this release ships runs the agent on the host's network |
| a push or a pull request is refused, *TF401027* | the build service lacks a permission | step 6c |
| the sitrep lists nothing to merge | no approved plan was on `development` without a verify | `sdlc cycles --queued` says what is queued and what is held back, each with its reason — a forgotten `cycle/<id>/plan` branch on the remote holds its cycle back |
| a second run is waiting | the Exclusive lock doing its job | nothing, unless the first is stuck; its time limit ends it |
| the run ends green with *Series ... paused at its run's time limit* | it reached the time limit it was started with, six hours unless somebody said, and paused with everything pushed (D-252) | rerun the run to continue the same series, start a new one with `--series <id>`, or `sdlc series finish <id>` to take what it has. Give a long list more with `timeout`, up to 2880 minutes, on a self-hosted agent |
| the run ends partway with the job timed out | a pipeline written before 0.69 tells the series nothing of its limit, so the job kills it | write the pipeline again with `sdlc factory`, as the upgrade does; until then, continue the series with `/sdlc:series <id>` |
| a new run stops at once: *Series ... paused ... and is still open* | a series paused at an earlier run's limit is still open, and two would build the same work | continue it -- rerun that run, or `--series <id>` -- or `sdlc series finish <id>` |
| the run stops at once: *timeout is a whole number of minutes, 30 to 2880* | the time limit it was started with is out of range | start it again with one inside the range, or leave it empty for 360 |

## Where to go next

| | |
|---|---|
| the daily routine: admitting plans, the morning's sitrep, merges and conflicts | `running-the-factory.md` |
| one cycle, from intent to *build it* | `running-a-cycle.md` |
| the pull-request check and branch policy | `adopting-the-framework.md` |
| something refused | `handling-refusals.md` |
| why it works this way | `../../CONCEPT.md` §10.4, §10.5, and D-84 |
