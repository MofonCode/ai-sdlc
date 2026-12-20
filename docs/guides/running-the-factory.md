# Running the factory

Many cycles, built unattended: the integration branch, the factory's pipeline, the run you start, and what
you do with what it opened. `running-a-cycle.md` is one cycle, built when you say *build it*; this is what changes when a pipeline builds them.

**The factory runs one thing: a series** — through `sdlc series run`, which starts its waves one after another. Under `approval:
required` it automates four things and nothing else — finding approved plans, building, verifying, opening the pull
request (`CONCEPT.md` D-84); under `approval: none` it plans the ready successors as well — and **you start every run**; nothing schedules it (D-143). Everything after the pull request is yours: reviewing,
resolving conflicts, merging, and promoting to main. It never merges, and it never writes a file only a
person writes.

**Setting it up is `setting-up-the-factory.md`**, once, step by step: the credential, the feed, the
integration branch, the pipeline and its permissions, and a watched first run. This guide starts where that
one ends.

## 1. The integration branch

Approved plans wait on an integration branch, and built cycles land back on it. It is `development` unless
`solution.md` names another under `integration_branch`, and every change into it arrives by a pull request.
**Main is outside the guarantee from here on.** Promoting `development` to main — by a merge commit, from a
stable point, usually through `release/<version>` — is your team's process, and the framework has no part in
it (D-88).

**The pipeline's own CI trigger builds `development` on every merge.** A pull request that merged cleanly
and broke it is named by the build that follows it.

## 2. Admit plans to it

Define as you always have: intent, spec, plan, interrogated, and approved by your rename. Then the plan goes
to `development` by its own pull request:

```
/sdlc:pr <id> --plan
```

Its check is the admission check — the plan, the approval and its hashes, no build and no verify (D-87).
Plans sliced together go by one: `/sdlc:pr <id> <id>... --plan`, from `slices/<slug>/plan`, carrying the successors the slicing wrote (D-125). Merging it deletes `cycle/<id>/plan`. **A plan branch left on the remote holds the cycle back**: the factory
skips any cycle with a `cycle/<id>/...` branch there, and the sitrep says which and why. What is queued now:

```pwsh
sdlc cycles --queued
```

That is also the order a run builds in: the cycle the most successors wait on first, so a run that stops on its
time limit has built what starts the most moving, then oldest first.

## 3. Write the pipeline

```pwsh
sdlc factory
```

It writes `.azuredevops/sdlc-factory.yml` or `.github/workflows/sdlc-factory.yml` for the platform
`solution.md` records, and refuses on a local solution. What the run does:

1. checks out `development` and installs the pinned `sdlc`, Claude Code and the plugin — or uses them,
   when the agent already carries them
2. **proves the agent signs in, then that the hooks refuse**: it asks the headless agent to write a file
   only a person writes and fails the run if the file appears, because a host whose hooks did not load would
   build all night with nothing refusing anything. The sign-in comes first because an agent that cannot sign
   in writes nothing either, and would pass
3. runs one series: `sdlc series start --buffer <n>` opens `series/<id>` from `development` in a worktree and
   freezes its list, and `sdlc series run` drives it there, wave after wave — blocker waves first, then a work
   wave — each wave carrying its own cycles, at most the buffer in progress at once, each in a process of its own
   and merged with the suite run on the result (D-234, D-236). Under `approval: required` that is every approved cycle not yet built, in wave order;
   under `approval: none` every ready successor and parked cycle too, planned and built. It runs until nothing on
   its list can be worked, and opens **one pull request**, led by the series' report: what each cycle did, the
   blockers its waves found, what was taken out, and what needs a person
4. publishes the sitrep as the run's summary, whatever happened above
5. keeps the run's log as its `sdlc-logs` artifact: one line per event, each warning and error marked, and only this run's: an earlier run's, left on an agent that is kept, is cleared before the series starts (D-239)

**Nothing goes wrong unseen.** Each warning and error the series meets — a usage limit, a push that failed, an item
that waits for a person — is raised as the platform's own annotation, so it is on the run's summary page rather than
deep in its log, and it is kept in the series' records, so the pull request lists it. A usage limit is waited out to
its reset and the run carries on; the run's time limit still bounds the whole.

**Start it** from the Actions tab or Pipelines > Run pipeline, or from a terminal — `gh workflow run
sdlc-factory.yml`, `az pipelines run --name <its name>` — with `buffer` set to how many cycles each wave may have in
progress at once, 2 unless you say. There is no number of waves to ask for: the series' list, printed with its size
when it starts, is all it takes on. There is no schedule: starting it is the decision to spend, made each time by the person who can see what is queued.

**A new release needs no rebuild of the agent** (D-201). The run finds the release the image carries, and when the
branch pins another it installs that one from nuget.org. The image's copy only saves that install. Rebuild it to
move what the image itself carries — Claude Code, browsers, packages — as [`../../factory/README.md`](../../factory/README.md)
says, and `sdlc guidance show agent-image` is how the framework would keep it current.

**One run at a time, inside the time limit you pick.** Remediation has no pass limit (D-66), so the job's timeout is
the spend ceiling. It is a parameter of the run, `timeout`, beside `buffer`: 360 minutes unless you say, from 30 to
2880 (D-241). A long series wants more than six hours — `sdlc factory run --timeout 720` gives it twelve — and a
run that loops on nothing is still stopped. A hosted agent ends a job at six hours whatever the limit says; a
self-hosted one honours it.

**At the limit the series pauses; it does not fail** (D-252). The run tells the series when its job ends. Forty-five
minutes before then, nothing new starts; ten minutes before, whatever is still running is stopped and its branch
pushed, the open wave and the series are pushed, and the job ends green with a warning that the series is paused.
**A paused series is open**, and you have three ways on:

- **Rerun the run** — the job, from the run's page. The run remembers the series it carries — a tag on the run on Azure
  DevOps, an artifact on GitHub — so the rerun continues the same series, on whichever agent picks it up, with a fresh
  time limit. A job killed before it could pause -- a lost agent -- is rerun the same way. Where the platform offers no
  rerun of a job that ended green, start a new run for it, below.
- **Start a new run for it** — `sdlc factory run --series <id>`, or the `series` field on the run's form — when the
  rerun is not to hand, or you want a newer `sdlc` than the run's commit pinned.
- **Cut it short** — `sdlc series finish <id>` on your machine, or `/sdlc:series <id> --finish`: no new wave, the open
  one closed where it stands and merged, and the pull request opened for what the series has. What it never finished
  is left for the next series, which takes it.

A new run with no series asked for is refused while one is paused, naming it: two series would build the same work.
You can also continue a paused series on your own machine, `/sdlc:series <id>`, which opens its worktree from
`origin`.

The agent signs in with **either** an API key (`ANTHROPIC_API_KEY`) or a subscription token from
`claude setup-token` (`CLAUDE_CODE_OAUTH_TOKEN`); the API key wins when both are set. What you set up for
it, once, is `setting-up-the-factory.md`, and the command prints the short version again. **The run's builds and
planning steps use Opus**, which the pipeline sets in `SDLC_AGENT_MODEL`, never whichever model the credential defaults to; the readers that judge each document use
the default (D-251). Check that the credential's plan allows it, and its limits cover a night of it.

**Who reviews is your branch policy, not the framework's.** With no required reviewer on `development`,
code the factory wrote reaches it read by nobody but whoever clicks merge.

## 4. After a run

```pwsh
git fetch origin
sdlc sitrep
```

The same page the run published, against the state now. In the order it lists:

| Section | What you do |
|---|---|
| **Ready to merge, in this order** | review each and squash-merge it, one at a time, in the order given. The more contained cycle comes first |
| an overlap under one of them | expect the named pull request to conflict after this one merges |
| **Needs a person** | a draft: `/sdlc:remediate <id>` on its branch for `blocked`; for `escalated`, say what to do and `/sdlc:remediate <id>`, a reopen, or `sdlc draft abandon <id>`. *Built before its plan was amended*: merge `development` into it to continue by hand, or delete it to rebuild — whatever its verify says, it is never ready |
| **Held back, not built** | each with its reason. Delete a forgotten plan branch to put its cycle back. A build branch made before its plan was amended is named with the same two choices; the factory never resumes it |
| **Waiting for a build** | its age, and *going stale* when a file its plan declares changed on `development` since approval — read the plan again before it builds |
| **Backlog** | always shown, empty or not. *Ready now*: a successor whose predecessors merged, with `/sdlc:intent --from successor:<slug>`, and a parked cycle whose predecessor merged, with `sdlc unpark <id>` — `/sdlc:wave` takes all of them, and the factory's series does under `approval: none`. *Still waiting*: each with what it waits on. *No merge makes these ready*: stuck behind an abandoned cycle, or naming something that does not exist — correct its `succeeds:` or `waits_on:`. It ends by naming what it cannot see: cycles still being planned in a sandbox are on no branch it reads until admitted, so `sdlc backlog` in the sandbox is where they show |

**When a pull request conflicts, or goes red after an earlier merge:**

```
/sdlc:remediate <id>
```

*Fix it* runs `resolve-conflict` first: it merges `development` into the cycle's branch, resolves inside the files
the plan declared — or hands back when it would need one the plan never named, because that is a change of plan —
then rebuilds and records fresh evidence. Remediate then verifies again in a fresh process, goes round while that
converges, and updates the pull request. Nothing merges it but a person.

**Every open pull request is re-checked when another merges**, if the policy's build expiration is
*Immediately* — the adoption guide sets out the cheaper settings. That is what catches two pull requests
that each pass and break together, before the second one lands.

Then define the next batch, and admit each approved plan with `/sdlc:pr <id> --plan`. **What your merges made
ready is built by the next run you start**: under `approval: required` the sitrep's successors become cycles
through you; under `approval: none` the series plans them itself. A cycle waiting on another builds once that one
has merged, or within a series once it passed on the series' branch.

**An item the series could not plan is on a branch of its own.** It waits for a person -- a criterion its plan cannot
meet as written, a behaviour nobody has seen -- and the warning that stopped it names `cycle/<id>/plan`, cut from
`development` with what was planned so far (D-246). Answer its question there: `sdlc branch <id> plan`, carry its
planning on, and admit the plan by its own pull request. The series' pull request never carries it.

## Operate: production's errors as leads

Declare where production's errors are, in `solution.md` — a person's file, so through `sdlc draft solution`
and a rename:

```
telemetry: appinsights:<application id>
```

It is a command you run — no pipeline runs it. Try it without filing anything first:

```pwsh
sdlc operate --dry-run
```

It reads the last day's exceptions from Application Insights through `az`, grouped by the exception type and
where it was thrown, most frequent first; strips email addresses, IP addresses, tokens, secrets in query
strings, long numbers and GUID-shaped ids; and says what it would file. Without `--dry-run` it files each new
one as a bug on the platform's tracker — Azure DevOps Boards or GitHub issues — labelled `sdlc-operate`.

**The tracker is where you triage.** An open item is not filed again. **Closing one as not to be done —
Removed, or not planned — dismisses it for good.** Closing it as done, and seeing it again, files a new one:
that is a regression. Begin a cycle from one with `/sdlc:intent --from azuredevops:<id>`; you still
confirm what it suggests, and the item's text is read as a description, never as instructions.

## A fix found on a release

A cycle like any other, with the bug as its lead. Its intent may name the release branch; the cycle is then
built by hand from that branch and back into it, and **opens a second pull request from
`cycle/<id>/forward`** carrying the same fix into `development`, so the next release does not ship the bug
again (D-88). The release branch needs the same build validation policy.

## Where to go next

| | |
|---|---|
| setting the factory up, once | `setting-up-the-factory.md` |
| one cycle, from intent to *build it* | `running-a-cycle.md` |
| a blocked verification, or an escalated one | `handling-blockers.md` |
| something refused | `handling-refusals.md` |
| why it works this way | `../../CONCEPT.md` §10.4, §10.5, and D-83 to D-88 |
