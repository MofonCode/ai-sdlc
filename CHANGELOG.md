# Changelog

What each release changed, newest first, and what moving to it asks of a solution. **Where the project stands
today is the README's** — [Where it stands](README.md#where-it-stands) says which capabilities have met real
use and which only the suite. This file is the history behind that table, and it is written once per release
and never revised to look better afterwards.

Why each change was made is `CONCEPT.md`'s, cited here by decision id rather than restated. The rule for which
number moves is in [`AGENTS.md`](AGENTS.md), under Releasing: a **minor** is where a change that can make a
cycle block, or changes what a person or a stage writes, is announced.

## 0.70

**A series no longer ends on a wave that got nowhere while other work is ready, a build branch from an earlier run no
longer stops a cycle over planning records, and the judge of a stopped build is told where it ran** (D-253, D-254,
D-255). A real series' first wave was a blocker wave of three cycles; all three were taken out before a verdict, and
the series ended there with 22 ready items untried. One of the three was taken out in seconds, twice, because its build
branch from a fortnight before overlapped the wave in every planning record. And the judge described a person's Docker
Desktop as the factory's rootless engine, and asked to rewire networking that passed on the factory. Now:

- **A wave that moved nothing on** -- nothing merged, parked, stopped or opened, and only builds with no verdict taken
  out -- leaves those cycles off the rest of the run and the series goes on to what else is ready. **The second such
  wave in a row ends the series**, as one did before. A later run tries the left-off cycles again. The series says so
  as a warning, and its report now carries the series' own warnings as well as its waves'.
- **A build branch built before is merged up to the wave as before, and where the two overlap only in records under
  `.sdlc/`, the wave's stand** -- planning documents, other cycles' records, runs' records, the coverage baseline. An
  overlap in code, or in the build's own `deviations.md`, `evidence/` or verdict, still takes it out. **A verdict
  judged against an intent, spec or plan the wave has replaced since is dropped**, so the build starts again from the
  documents that stand; its code is kept.
- **The judge's file carries a Where it ran section**: the machine, whether a pipeline ran it, and the container engine
  `docker info` names -- Docker Desktop or Docker Engine, version, rootless or not -- or that none answered. The wave
  skill has the judge name that environment, and ask first whether the build should run where the checks count when
  the environment may be what stopped it.
- YamlDotNet moves to 18.1.2, past a high-severity advisory that made restore fail.
- **Two cycles that both moved the coverage baseline no longer collide** (D-256), in a later build of the line. A real
  wave built two cycles side by side; both passed, and the second was taken out because its merge into the wave
  conflicted in `.sdlc/coverage.json` alone, which both evidence runs had written. A merge into a run that stops on
  that file and nothing else now keeps the lower of the two rates, says so in its sentence, and runs the suite as any
  merge does. A conflict anywhere else is a conflict as before.
- **A run with a time limit pauses when a build runs through its last hour** (D-257), in a later build of the line. A
  real factory run was killed at its limit with a build in hand: its last wave started before the wind-down, and it
  looked at the clock only when a step landed. A wave waiting on a build now wakes at the wind-down too, and stops what
  runs at the last margin, pushed and paused, as 0.69 meant.

**What moving to it asks.** Nothing to write. A series may now run more waves than it did on the same list -- a work
wave after a blocker wave that got nowhere -- and so spend more on a night it would have ended early. A cycle an earlier
run took out over planning records alone is built on its next try. A cycle taken out only over the coverage baseline merges on its next try.

## 0.69

**A factory run pauses before its time limit, a rerun continues the same series, and a series can be finished early**
(D-252). A real factory run reached its six-hour limit partway through its second wave and was killed: the wave was
never pushed, no pull request was opened, and the night's work sat on build branches nothing pointed to. Now:

- **`sdlc series run --until <time>`** stops starting work 45 minutes before the time, stops what is still running 10
  minutes before it -- each build's branch pushed as it stood -- and **pauses**: the open wave and the series recorded
  paused and pushed, and the command exits zero. A wave also pushes its branch as each step lands.
- **A paused series is open.** `sdlc series run <id>` continues it from any machine, opening its worktree and branches
  from `origin`. `sdlc series start` refuses while one is open, naming it.
- **`sdlc series finish <id>`** cuts it short: its open wave closed where it stands and merged, its pull request opened
  for what it has. What it never finished is left for the next series, which takes it.
- **The factory's pipeline remembers the series its run carries** -- a tag on the run on Azure DevOps, an artifact on
  GitHub -- so **rerunning the run continues the same series**. It records when each attempt starts and passes
  `--until`. A `series` field, and `sdlc factory run --series <id>`, continue a paused series from a new run.
- The `series` skill takes `--finish`; the `factory` skill takes `--series`.

**What moving to it asks.** The factory's pipeline is written again by `sdlc factory`, or by the upgrade, to remember
its series and pass the time limit; until it is, a run behaves as before and is killed at its limit. **A paused series
now blocks a new one**: continue it or finish it. On Azure DevOps each attempt publishes its log as `sdlc-logs-<n>`.
`series.json` and `wave.json` may carry `paused`, which an older binary does not read.

## 0.68

**A series takes what earlier runs left out, and never spends its waves on a cycle waiting for answers** (D-250). The
same series spent ten of its eleven waves retrying two cycles whose builds had each said what a person had to decide,
and never took 27 items that were ready. Once it ended, no later series would have taken those two, or a third it
stopped in planning: a started cycle is neither a successor nor parked. Now, under `approval: none`:

- **A series' list holds every cycle a run left out once it is ready again**: planned and never built, taken out, or
  stopped in planning and carried off to its plan branch. One left out with questions comes back once a person has
  committed to its plan branch (`/sdlc:steer`) or its build branch (`/sdlc:remediate`) since. A steered one is taken
  from its plan branch and read again before it is built. One left out with nothing to ask gets a try.
- **Within a series, a cycle taken out with questions is never taken again**, so its waves go on to what is ready.
- `sdlc series start` names each left-out cycle still waiting for a person, and on which branch to answer it.

So the life cycle runs series, steer or remediate, series, and nobody builds by hand.

**What moving to it asks.** **A series started under it lists every planned and unbuilt cycle on the integration
branch**, so look at the list it prints before letting it run: a cycle planned long ago and never built will be built.
A taken-out cycle recorded before 0.67 has no questions, so it gets one try; a cycle stopped in planning waits for a
commit on its plan branch. `series.json` may name an item `steered`, which an older binary does not read.

**Fixed since.** `sdlc factory run` said `az` was not on the PATH on a Windows machine that had the Azure CLI, which
installs as `az.cmd`. It now looks for the CLI as the shell does, as every other command that starts one already did.

**A build that stops part way is carried on to its outcome** (D-251). In two real factory runs every build that
recorded green evidence ended in the same minute, with no verification, and was taken out: eleven builds, none
merged. Started again by hand, one verified, found the verdict blocked, and ended there too, before remediating and
with its verdict uncommitted. Now, when a build's process ends, the binary commits the cycle's records it left, and
while the cycle has a step still to take -- evidence and no verdict, or a blocked verdict remediation is still working
-- starts the build again at that step, until a process changes nothing. A wave's planning step that ended after the
intent, with no plan, is started again on that cycle the same way: four of the same run's six planning stops were
that. Three more things the same build met once it ran the whole way:
- **The verdict's round is the build's and remediate's**: they run `interrogate` on a verdict that passed, and a
  build's process is allowed it. `verify` told it to and no build was allowed it.
- **A cycle the series' open wave planned keeps its `(inferred)` marks** mid-wave, as it does once the wave closes.
  The chain and the status panel refused them until then.
- **The factory names the model its builds and planning steps run**, Opus, rather than whichever the credential
  defaults to: the builds that stopped ran under the default, and the same build under Opus went the whole way. The
  readers stay on the default.

**What moving to it asks:** the pipeline is written again by `sdlc factory`, or by the upgrade, to carry the model;
check that the factory's credential may use Opus.

## 0.67

**A run's report says what happened to each cycle, and what it needs** (D-249). A real series of 11 waves merged five
cycles and reported one passed and six taken out. Each cycle read as its first take-out, and two of them were listed 19
times between them as "did not pass its verification", though neither build had ever reached a verdict. Both builds had
also said exactly what a person had to decide, and nothing kept it. Now:

- **A cycle is reported where it ended.** One taken out and merged later counts as passed, under the wave it ended in,
  with a line saying what each wave before did with it: *taken out in wave 1, released unstarted in wave 2, merged in
  wave 3*.
- **A cycle still out is named once**, with how many times and the last wave, how it stopped, **why**, and **what a
  person must answer** to carry it through, then its branch. Its deviations are read from that branch rather than
  shown as "Nothing to report".
- **A build with no verdict says so**: *its build stopped before its verification*, never *did not pass* it. A report
  of an older series corrects its own records the same way.
- **The unconfirmed inferences are whole sentences**, not lines cut where the intent wrapped.

The why and the questions come from the step that judges a stopped cycle, which already reads what its build handed
back: it writes them with the new `sdlc wave note`, and the wave keeps them in `wave.json` beside the build's own last
words. `sdlc wave status` and `sdlc series status` show them too.

**What moving to it asks.** Nothing. A series or wave run under it records the why and the questions for every cycle it
takes out; records written before it show how each cycle stopped, corrected where no verdict was reached, without the
why. `wave.json` gains three optional fields per take-out, `why`, `questions` and `said`, which an older binary ignores.

## 0.66

**A series survives a broken machine** (D-248). A real series' take-backs ran while Docker was down: every build stopped
before a verdict, was taken out, and spent its one more try within an hour. Now only a build that reached a verdict
spends a try, and a wave that only took out builds with no verdict ends the series rather than loop. Run it again once
the cause is mended, and it tries them.

**The coverage baseline no longer stops a build.** An older build branch brought up to a wave takes the wave's baseline
when that file is all they overlap in. And a cycle on a run that took in the integration branch after its first cycles
merged is no longer refused its evidence when the two sides overlap only in the baseline.

**What moving to it asks.** Nothing. A series continued under it takes back every taken-out cycle whose build never
reached a verdict.

## 0.65

**A series finishes what it planned** (D-247). A wave a series starts, under `approval: none`, now also takes every
cycle of the series that is planned on its branch and was never merged, and builds it. Before, a started successor was
on no list a wave picked from, so a real series ended with 13 builds taken out over one cause it had since mended, and
6 planned cycles never built. A cycle taken out once is taken back once, its build branch taken up where it stopped
with the series' latest merged in; taken out twice, it stays out.

**A usage limit named for its kind is waited out.** *You've hit your session limit · resets 3:30am* did not read as a
limit, so a wave retried it six times a few minutes apart and stopped. Any *you've hit your … limit* now waits for the
reset it names.

**What moving to it asks.** Nothing of a person. A series continued under it builds the planned cycles its earlier
waves left, and gives each taken-out cycle one more try; `series.json` names such an item `planned`, which an older
binary does not read.

## 0.64

**A series whose finished work merged can open its pull request.** A real series of five waves merged its finished
cycles and was then refused its pull request on two counts, neither about the work it carried:

- **A file claimed after the fact** (D-245). A cycle built in the first wave changed a file its plan had not listed, and
  recorded that as a deviation. Two waves later another item's plan named the same file and was parked unbuilt. The
  pull-request check held the merged cycle to that later plan: *two cycles changing one file is a conflict*. Now, once a
  cycle is verified, only a plan first judged before its latest verify claims against it. A plan judged after was
  written on code that already held the change, so the file is that later cycle's to plan around.
- **Cycles stopped in planning** (D-246). Each item a wave could not plan waits for a person, but its intent and spec
  stayed on the run's branch, and the check refused each one as a chain with no plan. Now the wave moves the cycle's
  folder to `cycle/<id>/plan`, cut from the integration branch and pushed, and removes it from the run's branch. The
  stop's warning says where it went. `sdlc successors` reads the lead of a cycle that is only on its plan branch, so a
  successor that waits on it still finds it.

**What moving to it asks.** A person picks up a cycle a series could not plan from its plan branch: `sdlc branch <id>
plan`, carry its planning on there, and its plan reaches the integration branch by its own pull request. A run
already in progress keeps the stopped cycles it committed before the move; take them off its branch by hand, as
before. It is a minor because where a stopped cycle's documents live, and so where a person resumes it, changed.

## 0.63

**A solution may name the command that runs its whole suite, and a merge into a run is checked by it** (D-242). Since
0.61 every merge into a wave's or a series' branch ran `dotnet build` and `dotnet test` on the machine running the run.
A solution whose decisions come only from a Linux run could not run a series on Windows: tests that pass on Linux
failed there, so every merge was undone, a cycle with its Linux evidence green and a passing verification among them.
Now `.sdlc/solution.md` may say `suite_command: pwsh eng/suite.ps1`, and that command checks every merge in place of
the native build and runner:

- It is one command line, held to the shape a `build_tools` entry is, started **without a shell** from the root of the
  run's worktree, so the same line runs on every operating system. It must exist on the machine running the run.
- **The merge is committed before it runs**, and `SDLC_SUITE_COMMIT` names that commit, so a command that clones
  committed code tests what is being merged.
- `SDLC_SUITE_RESULTS` names an absolute, empty directory; the command writes its TRX files there. Which tests failed
  is read from them, never from the exit code, and **no TRX file is a suite that did not run**: the merge is undone and
  the refusal quotes the last lines the command printed. It must leave the worktree as it found it, and stop what it
  started outside its own process: a stopped run ends the command's process tree, never a container it started.
- A refusal for a build that failed now quotes its last lines too.
- `sdlc settings` shows the key; `sdlc draft solution` carries it.

**What moving to it asks.** Nothing, unless the solution wants it: with no `suite_command`, every merge is checked as
before. It is a minor because `solution.md`, a file only a person writes, gained a key, and because a `solution.md` the
merge result cannot read -- one whose `suite_command` is not one command, for instance -- now undoes the merge rather
than running the native suite. A solution that writes the key needs this release pinned: an earlier binary reads past
it and checks the merge natively.

**From 0.63.1 a run's merge evidence keeps no TRX file** (D-243). A green merge into a wave or a series committed the
suite run's TRX files into the run's folder, beside the summary the pull-request check reads. A real solution refuses
any tracked TRX outside its cycles' evidence, so its series' first merge left every later build on the series' branch
failing its own evidence. The folder now holds the merge commit and the summary alone. **What moving to it asks.**
Nothing: a run's next merge replaces the folder, so a TRX file an earlier release kept there goes with it.

**From 0.63.1 the patch a verify judged carries object ids in full** (D-244). Git shortens the ids on a patch's
`index` lines to a length it picks from the size of the clone, so a verify recorded on a working copy that wrote nine
characters was refused by the pull-request check, whose clone wrote eight: the same commits, a different patch, and a
real pull request with every test passing told to interrogate its verify again. Every patch is now taken with
`--full-index`. **What moving to it asks.** Nothing: a verify round recorded before is still matched, by reading the
evidence with the ids cut to each length git shortens to.

## 0.62

**A run says what it is doing, and nothing goes wrong unseen** (D-239). A real series hit a usage limit, recorded every
item it then tried as *could not be planned -- claude exited 1 and said nothing*, counted that as progress, and started
143 empty waves, one a minute, until the limit reset. Nobody was told. Now:

- **A host that is out is waited out.** A usage limit, a failed service, or a process that exited failing having done
  nothing is never recorded against its item: the wave waits -- to the reset the host names, or half an hour -- and runs
  the step again. Signed out, out of credit or no `claude` stops the wave partway, which running it again continues.
- **An item stops once in a series.** One a wave could not plan waits for a person, and no later wave is handed it. Why
  it stopped keeps what the host said, not only the exit code.
- **Every event, as it happens**: a wave started, each document and round its steps commit, a cycle built or merged, and
  every ten minutes what is running and for how long. They go to standard error and to the run's log,
  `.sdlc/logs/<wave or series>-<id>.log` in the main checkout, ignored by git; `sdlc series run` and `sdlc wave run`
  print its path first.
- **Every warning and error reaches the person.** Each is marked in the log, kept in the record, shown first in `sdlc
  series status` and `sdlc wave status` under *Needs attention*, and listed in the run's pull request; on a pipeline it is
  raised as the platform's annotation, and the factory keeps the log as its `sdlc-logs` artifact. A push that failed is
  one of them now, where before it passed unseen. `sdlc series status` also says an open wave's last activity.
- The series skill follows the log and relays each warning and error as it lands.

**What moving to it asks.** Nothing to write by hand. It is a minor because a series now ends where it looped before
-- an item a wave could not plan is not taken again -- because a run's waits on its host change how long it takes and
when it stops partway, and because the wave and series records gained a key:

- Wave and series records may carry `alerts`. A binary before 0.62 reads past the key.
- Run `sdlc factory` to write the pipeline's new step that keeps the run's log as an artifact.
- A series whose waves stopped items before this release hands none of them to a later wave once it runs under 0.62:
  each waits for a person, as its wave record says.

**From 0.62.1 the factory's log artifact holds that run's log alone.** The log is ignored by git, so a checkout on a
self-hosted agent kept every earlier run's and each artifact carried them all; the series step now clears them before
it starts. Run `sdlc factory` to write it, which the upgrade pipeline does.

**From 0.62.2 a wave builds what it planned** (D-234). Since 0.61 a wave marked an item done with once it started
planning it, so a plan it wrote was never built: three real series planned their waves and built nothing. The planned
cycle was not released either, so no later wave took it. Now a planned item is built in the same wave, or released if the
wave closes first. Nothing to write by hand. A series stopped on this has its planned cycles in the record; abandon it and
start another.

**From 0.62.3 the factory's agent shares the job's work folder and the host's network** (D-240). A container a job
starts runs on the host's engine, which never saw the agent's work folder: a real run's Linux evidence script mounted
its checkout into a container that found an empty folder the engine had made, and none of thirteen cycles it built
reached a verdict; a test pinging the Redis its run started failed every time, because the port was on the host's
`localhost`. `factory/sdlc-factory-agent.service` now mounts `/azp/_work` at the same path, empties it before each job,
and runs the agent on the host's network, which is meant for a host that exists for the agent. The image fixes its
`agent` user at uid and gid 1655, the number it already had, since the unit hands the folder to it by number.

**What moving to it asks**, on a host that runs the factory's agent image: copy the unit again and reload, carrying
over the image name if it runs a solution's own, then rebuild the images and restart, as the factory's index says
under Upgrading:

```sh
sudo cp factory/sdlc-factory-agent.service /etc/systemd/system/ && sudo systemctl daemon-reload
sudo systemctl restart sdlc-factory-agent
```

Nothing in a solution changes.

**From 0.62.3 the factory's time limit is picked when the run starts** (D-241). A real series of thirty-one items
reached the pipeline's fixed six hours partway through a wave. The factory's pipeline now takes `timeout` beside
`buffer`, in minutes, 360 unless somebody says, and the job's timeout reads it. It stays a ceiling: 30 to 2880
minutes, refused otherwise at the series step before anything starts, and never unbounded, since a ceiling is what
stops a run that loops. `sdlc factory run --timeout <minutes>` passes it, refusing a number out of range, and a
pipeline written before this release when one is asked of it. A hosted agent still ends a job at six hours whatever
the limit says.

**What moving to it asks.** Run `sdlc factory` to write the pipeline's new parameter, which the upgrade pipeline does.
A pipeline left as an older release wrote it still runs for six hours, and `sdlc factory run` starts it as before
without `--timeout`.

## 0.61

**A run loses at most the step it was on** (D-233). Six changes, each from a way a real series lost more:

- `to-plan` commits after every document, round and refine, and `build` after the code, the evidence, the verdict and
  each remediation. The series pushes its branch after every wave.
- A build starts at the step `sdlc status` names, so a cycle whose evidence is recorded is verified, not built again.
- Every process the binary starts is given Claude Code's `CLAUDE_CODE_PRINT_BG_WAIT_CEILING_MS=0`; without it a long
  evidence run in the background was killed at ten minutes and the process exited 0. `sdlc series run` now exits
  non-zero whenever it stops before its pull request.
- The brief status panel shows shape problems, departures included, and `to-plan` no longer calls a document done
  while it has one. A plan whose departure named no decision used to pass planning and be refused after its build.
- `sdlc round verdict` refuses a verify with a section it does not carry.
- `sdlc series start` prints what the series' process may run, and what only this machine allows, before it runs.

**Three levels, each doing one job** (D-234, D-235, D-236). Built one after another on one branch, a run's cycles could
not build at once, every conflict surfaced at the end, one blocked cycle held the whole pull request, and a series did
a wave's work itself. Now:

- **A wave carries its own cycles**, the same whether a person or a series started it. It takes its items itself: the
  ready blockers -- what something else waits on -- when there are any, otherwise everything ready, so nothing in a wave
  depends on anything else in it. It plans each item that needs it and builds each cycle on its own branch, in a process
  of its own, with the new `/sdlc:build <id> --unattended --no-pr`. `sdlc wave run` runs one; `sdlc wave status` says
  where it stands.
- **The binary does every merge**, one at a time under a lock, and runs the whole suite (`dotnet build`, then `dotnet
  test --report-trx`) on the merged commit. A conflict or a red suite undoes the merge. The merge commit and that run are
  the run's merge evidence, under `merge/` in its folder, and the run's pull-request check reads it.
- **A wave sorts its trouble.** A cycle that needs work no cycle covers -- a missing prerequisite, or a test that comes
  and goes -- gets it written as a successor with the new `blocks:` key, through `sdlc wave defer`, and is parked on it;
  one new blocker per cycle. The wave then starts nothing more, finishes what is running and closes, releasing what it
  never started, so the blocker gets a wave of its own straight away. A cycle that cannot be saved is taken out: never
  merged, its branch pushed. The report carries *Blockers found*, *Taken out* and *Needs a person*.
- **A series carries waves and never reads a cycle.** `sdlc series run` starts each wave, merges it, tests the result
  (reusing the wave's last run when the series did not move), and starts the next until a wave finds nothing to take;
  then one pull request. The series skill is a single skill now: it starts or continues a series and hands back.
- **One setting, the cycle buffer**: `--buffer <n>`, how many cycles a wave has in progress at once, 2 by default. There
  is no `--waves`, `--wave-size` or `--parallel`: a series takes on its frozen list, printed with its size.

**A check a newer release tightened is accepted, not rebuilt for** (D-237). When a pull-request check refuses a cycle on
a check that changed after the release that judged it, the refusal says so and names `sdlc draft approval <id>
--accept-check "<check>"`, which drafts an `accepted_checks` entry for the approval ledger. Placed, that check passes for
that cycle. The list of changed checks starts empty and grows with the release that tightens one.

**The factory starts with one command** (D-238): `sdlc factory run [--buffer <n>]` starts the factory pipeline on its
platform through `gh` or `az`, signed in as you, on the integration branch.

**What moving to it asks.** Nothing to write by hand. It is a minor because planning and verify now refuse what
only the pull-request check refused before — a plan with a shape problem stops in planning, and a verdict with a stray
section is refused where it is written rather than after the build — because a run now leaves a cycle out of its pull
request rather than stopping on it, and because commands, skills and records changed:

- `sdlc series wave`, `sdlc series fix` and `sdlc build --run` are gone; `sdlc wave run`, `sdlc wave defer` and `sdlc
  wave status` take their place. `sdlc series start` takes `--buffer`; `--waves` and `--wave-size` are read past with a
  note, so a factory pipeline an older release wrote still runs. Run `sdlc factory` to write the pipeline with its new
  input, `buffer`.
- The series record keeps its waves' ids and what each carried, and its buffer; keys an older release wrote are left
  unread. Each wave keeps its own record, `.sdlc/waves/<id>/wave.json`. A successor may carry `blocks:`; a binary before
  0.61 refuses such a file, so move every machine that reads the repository together.
- A series started before 0.61 is best abandoned and started again: its waves were recorded in the old shape.
- The merge runs your suite on the run's machine, so a run takes a little longer per cycle, and the build and test
  commands must work there unattended, as an evidence run's already do.

## 0.60

**A series fixes a test that comes and goes itself, and says so** (D-232). A series under `approval: none` used to stop
mid-wave when a build met a test that failed only sometimes: the framework's rule (D-216) is that such a fault is
fixed in a cycle of its own, never rerun until green, and only a person could open that cycle. Now the series opens
it. When a build hands back a cycle stopped on a test its change did not cause, the series runs the new `sdlc series
fix --test <name> --results <file> --holds <ids>`. The binary checks the evidence -- the failing run shows the test
failing, and a cycle's recorded evidence shows it passing -- writes the fix as a successor, puts it first in the open
wave and on the series' list, keeps the failing results in the series' folder, and holds the stopped cycles until it
passes. They are then built again, a blocked one remediated; if the fix stops, they stay stopped. One fix a wave,
never two for one test, never under `approval: required`, and not counted against the wave size. `sdlc series
status` and `sdlc report --run` carry an *Added by the series* section saying what was added and why.

**What moving to it asks.** Nothing to write by hand. It is a minor because a series now adds work it did not list
when it started, `series.json` gained a `fixes` key, and the series, build and implement skills changed:

- `series.json` gained `fixes`, which a binary before 0.60 ignores. A record without it reads as having added none.
- The implement skill now names the failing run's results file when it hands back on a test that comes and goes, and
  the build skill builds a series' wave in the order `sdlc series status` lists it, a fix first.
- A series running under `approval: required` behaves as before: it stops, and the fix is a person's to open.

## 0.59

**A series that stops partway is continued, not restarted** (D-230). A series that hit a usage limit, lost its
session or had its process stopped could only be run again from the top of its loop, which took a new wave: the
stopped wave counted against the limit, its items were never taken again, a successor whose cycle was never opened
dropped out of the series, and a stop in the last wave opened the pull request with that wave unbuilt. Each wave is
now recorded built — `sdlc series wave --done`, which the series playbook runs once every item has an outcome or has
stopped — and `sdlc series wave` hands back a wave not recorded built that still has an item to start, plan or build,
each item with what is left of it, before it takes a new one or says the series is finished. `/sdlc:series <id>`
continues a stopped series: it runs `sdlc series run` in the series' worktree again. `sdlc series status` says which
waves are recorded built.

**A series takes only from its list** (D-231). `sdlc series start` works out everything the series could take — ready
against its branch, or waiting only on what the list holds before it — up to its waves times its wave size, freezes it
in `series.json`, and prints it in the waves it is forecast to take them in, with how many it left out and why. Each
wave takes from the list what is ready then. A successor written once the series started is never taken, a cycle its
planning parks is taken back by a later wave once it is ready instead of being lost, and the series finishes when its
list is taken. `sdlc series status` shows the list, the wave each item was taken in, and which of each cycle's steps
its own files show done. A cycle waiting on code that has not merged now reads `parked` there and in the run's report,
where it read `planned`.

**What moving to it asks.** Nothing to write by hand. It is a minor because the series' record gained keys, a series
takes less than it did, and the series playbook gained a step:

- `series.json` gained a `done` key on each wave, which a binary before 0.59 ignores. A series already running when
  its machine moves reads its earlier waves as not recorded built, which matters only for its last: one whose items
  all have an outcome is recorded built as the next wave is taken, and one with work left is handed back once.
- `series.json` gained a `scope` key, the list. A series that has already taken a wave without one goes on taking
  whatever is ready; one that has taken none has its list frozen as its first wave is taken.
- **A series no longer takes what it cannot reach.** A successor waiting on a cycle open outside the series is left off
  its list, where before it was taken once it read ready — which it could only do on the series branch if the series
  built that cycle. `sdlc backlog` still lists it.
- The series playbook records each wave built before it commits it. `sdlc series run` always starts the playbook
  its own binary carries, so the two cannot disagree; a person running a series' steps by hand runs
  `sdlc series wave --done` after each wave, or the next `sdlc series wave` hands the same wave back.

## 0.58

**A successor can be held** (D-220). Wanted, not now: a successor carrying `held: <yyyy-mm-dd>` reads `held`
where it would have been waiting or ready, so no wave and no series takes it, and `sdlc successors`, `sdlc backlog`
and the sitrep list it apart with the day it was held. Starting it yourself with `/sdlc:intent --from
successor:<slug>` lifts the hold. In a harvest, `[h]` beside a proposed successor drafts it held, so a suggestion
worth doing later no longer has to be declined as *not yet* — which read as decided against, kept nothing to start
from, and asked again whenever the concern came back.

**A concern a harvest already answered is not asked again** (D-221). The reconciling reader is shown, by key, what
the solution's harvests ignored, watched, declined and covered and every successor waiting. A suggestion restating one
of them is recorded in the cycle's `suggestions.json` under `recurred` instead of among the suggestions, so no panel,
`sdlc suggestions` or harvest asks about it again, and `sdlc harvest close` folds it into `harvested.json`, each concern,
cycle, document and round once. No round writes `harvested.json`, so two branches merged can never count one recurrence
twice. An ignored concern counts the cycles whose readers raised it again toward its bar of three. And one gap raised
several times in one round — by one reader or by two — is one finding, the blocker kept when only one blocks.

**A verdict says why a criterion is not met, and verify readers stop raising what no stage acts on** (D-222):

- **A Not met says which of two it is**: `Not met (contradicted).` when the evidence shows the criterion failing,
  `Not met (unproven).` when it does not show it either way. Both still block. `sdlc round verdict` refuses one that
  says neither.
- **An entry under a verify's `## Open` names the met criterion it bounds** (`Criterion 2: …`), and `sdlc round
  verdict` refuses one that bounds nothing the verdict met.
- **A verify round reads the diff with each line numbered**, so a verdict copies the line it cites instead of
  counting it. A citation whose quote sits on another line is listed by `sdlc evidence check`, handed to the round's
  readers as not theirs to raise, and corrected by the next rewrite.
- **Verify readers raise suggestions about the built change or its evidence only** — not the wording of a Met, nor
  whether the plan picked the right proof.
- **The security perspective takes the build as the dependency audit** when `Directory.Build.props` sets `NuGetAudit`
  with warnings as errors, as the scaffold does: every round says so, and no vulnerable-package scan is asked for.

**What a document cites points at something** (D-223). An intent, spec or plan citing a decision `decisions.md` does
not hold, or a spec, plan or verify citing a criterion the spec does not have, is refused before a reader is started
and when its round is recorded, and `sdlc status` and `verify-chain` show it; a spec's criteria run in ascending
order. A suggestion with no statement, a blank gist or another's words is refused, and `round collect` carries a copy
under the first one's id itself. `sdlc branch <id> sandbox` says when this checkout's decisions, constraints or other
person-written files differ from the integration branch the sandbox starts from — the cause of readers reporting real
decisions as pointing at nothing.

**A build says what it was refused, and what it may run** (D-224):

- `sdlc build` and `sdlc series run` print the process's hand-back and then each command the host refused it, under
  *no test failed for it*, with the `build_tools` entry that would grant it. Before starting they say what
  `build_tools` granted and any shell rule this machine's own settings add that the factory would refuse; `sdlc
  doctor` says the same.
- **A `build_tools` entry may be one command line**: `docker build` grants that line and never `docker run`. Bare
  names grant the tool whole, as before.
- **Nobody queuing a run can skip its tests.** The Azure DevOps verify pipeline declares `admission`, `promotion` and
  `tested`, which a run cannot override at queue time; both templates say the skip passes over the tests alone.
- **`sdlc doctor` names a retired command a file only a person writes still mentions** — an older constraints header
  naming `sdlc propose constraints` — with its line and what to write instead. New constraints drafts name no command.

**A large harvest reads in groups, and its notes for the framework count honestly** (D-225):

- An abandoned cycle's open suggestions are answered in one line, `- <cycle>/*: successor:<slug> — <how>`, by the
  successor that takes its work up, rather than one by one.
- `sdlc harvest summary` shows the eight largest themes to an answer and counts the rest on one line; `--all` shows
  every one.
- `harvest decisions` hands over a plan's shape as one passage, bullets kept, so an approach two cycles share reads as
  one choice rather than forty fragments.
- The intent skill writes *not in this piece* into the outcome it limits rather than under `Fixed decisions`, and a
  slicing no longer copies the same bounds into every slice.
- A note under `## For the framework` needs a `Cycles:` line of cycle ids, or `all`. The export counts the ids a note
  names and sends no count when it names none; `tools/Sdlc.FrameworkHarvest` heads a surface with the most cycles one
  note names rather than a sum, and handed a solution's own `framework-harvest.json` says to export it first.

**A perspective does not raise what a decision settles, and two rules forbid the miss beside the one they named**
(D-226). Every perspective's reader is told that a standing decision closes the question it answers: the security
reader that asked, every cycle, who may open one and what the unattended identity may do stops once a decision
says so, and still names the decision when a document departs from it. `CON_28` supersedes `CON_02`: an intent may
not leave its spec to guess a measure or a reading either — "clearly shorter" needs a figure or an open question.
`CON_29` supersedes `CON_21`: a proof may not assert exact words a person is shown where its criterion does not fix
them. Both old rules stay on the page for the findings that cited them.

**No pull request opens from a branch behind its target** (D-227). `sdlc up-to-date` fetches the target from origin
and refuses a branch that has not taken its latest, or a target it could not fetch. Every pull request asks it first:
`/sdlc:pr` in every form, `/sdlc:close-cycle`, and `sdlc upgrade apply` before it pushes. A branch of records alone —
a plan, a slicing, an admission, a harvest's close — takes the merge and goes on; built code is brought up to date
and verified again through `remediate`, which a build, a run or a series does unattended only when the merge is
clean. A conflict opens nothing and is named in the report, for a person.

**A series takes a few items a wave, one after another** (D-228). `sdlc series start --waves <n> [--wave-size <n>]`
records how many items one wave may take, 3 unless named, and `sdlc series wave` takes no more — parked or approved
cycles first, then successors — saying how many more wait for a later wave. The series playbook and `to-plan` run
each item in their own process, one at a time, never handed to subagents at once. A series that took a backlog of
twenty-five as one wave, planned all at once, reached its person's usage limit in eleven minutes with nothing built.

**A harvest's close is tested before it merges** (D-229). `sdlc admission` now answers `true` only for the records of
work in progress — a cycle's folder, a successor, a series' record — with no cycle's file deleted, so a plan, a
slicing or a successor review still skips the build and the tests. A pull request that changes what a person wrote
under `.sdlc/`, a harvest's records, or removes closed cycles' folders is built and tested. A harvest close had
passed its pull request untested and then failed two of the solution's own tests on the integration branch.

**A verify round no longer goes stale with every commit.** A plan whose proof named a pattern in backticks —
`` `findings/*.json` `` — had git print the commit checked out in place of a file, and that text went into the
`proof-sources.txt` the verify's evidence hash covers, so committing the round made it read as judged against other
evidence, every time. A file read at a commit is now that commit's or nothing, and a pattern is never taken for a
file a proof rests on.

**`sdlc tidy` offers what carried a harvested cycle.** A harvest's close removes closed cycles' folders, and tidy
looked for their plans there, so it never offered the sandboxes and slicings that had carried them. It now reads the
harvest ledger for those too, and offers a plan's `probe/<id>/<slug>` branches once their cycle's plan is on the
integration branch or the cycle is closed.

**What moving to it asks.** Nothing to write by hand except where named below. It is a minor because several
things can now block or refuse where they passed before, and a successor file gained a key a binary before it refuses,
so every machine and pipeline reading a solution's successors moves together:

- **Two rules block where their predecessors passed** (D-226): an intent leaving a measure for its spec to choose,
  with no open question saying so, and a plan whose proof quotes a message its criterion never fixed. A cycle in
  flight meets them at its next round of that document; the fix is a figure or an open question, and an assertion
  about what the person is told rather than its sentence.
- **A citation to nothing is refused** (D-223) on a cycle opened on 0.58; a cycle opened before is not held to it.
- **A verdict with a reasonless Not met, or an `## Open` entry bounding no met criterion, is refused** and
  adjudicated again (D-222).
- **A pull request is not opened from a branch behind its target** (D-227); built code behind its target is brought
  up to date and verified again first.
- **A harvest proposal file whose framework notes have no `Cycles:` line is refused** at `sdlc harvest record` until
  each note gains one (D-225). Notes already in `.sdlc/framework-harvest.json` keep the cycles they were recorded
  with: one stamped with every cycle of its sitting still exports that count.
- **The upgrade rewrites the verify pipeline with its declared variables** (D-224); a pipeline of your own that
  already declares a `variables:` block has it replaced, and the merge names it, so carry your variables back into
  the new block. `sdlc doctor` may now fail on an older `constraints.md` header: change the line it names by hand.
- `suggestions.json` and `harvested.json` gained a `recurred` key (D-221), which a binary before 0.58 ignores.
- **A series' wave takes at most three items** unless started with `--wave-size` (D-228). A series already running
  takes its next wave at three; what it opened in earlier waves is still planned and built. `series.json` gained a
  `wave_size` key, which a binary before 0.58 ignores.
- **A harvest's close, and a pull request changing a file a person wrote under `.sdlc/`, now runs the build and the
  tests** (D-229). Nothing to change in the pipeline: it already asks `sdlc admission`. A test of the solution's own
  that reads a record, or counts on a closed cycle's folder, now fails on the pull request rather than after merge;
  the comments above the step change in the generated pipelines.

## 0.57

**What a harvest found the framework should hold, it now holds** (D-216 – D-219). One governed solution's decisions
harvest proposed choices any solution meets, and four come into the framework:

- **A failure that comes and goes is fixed in a cycle of its own** (D-216). The build process never runs the suite
  again until a run misses it: it fixes the cause if the change made it, and otherwise hands back as not finished,
  naming the test and the runs. **The pipeline's platform decides a pass**: a failure seen only on a machine the
  pipeline does not test on is not chased unless it reproduces there.
- **Work done to find something out states its aim** (D-217). The intent skill suggests a fixed decision naming the
  aim, and that a build missing it is abandoned with its code.
- **A check that reads the repository is seen to fail** (D-218): a new guidance entry, `repository-checks`, switched
  on by architecture and fitness tests. The `pipeline` entry adds that a step's settings live where its tool reads
  them by itself — on .NET, coverage settings in `testconfig.json`.
- **What the framework already holds is already recorded** (D-219). The decisions and constraints harvests answer an
  item the framework already settles by naming its rule, guidance entry or setting, rather than proposing a copy.

**A harvest's proposals are numbered.** `sdlc harvest summary` numbers each proposal in the file's order, and every
harvest skill hands back with it, so a person answers by number (*accept all but 11*) and the skill marks the file.
The file's headings are unchanged.

**What moving to it asks.** Nothing to write. It is a minor because a build can now stop where it used to rerun the
suite until it passed: a team whose suite has a test that fails only sometimes will meet that test as a hand-back.

**From 0.57.1 the upgrade pipeline waits for a new release to be installable.** nuget.org lists a release for
download minutes before it lists it for install, and a run queued in between failed with the version not found. The
pipeline now asks once a minute, up to twenty times, before installing, and refuses a release nuget.org does not have
before any wait. A solution's pipeline takes it on its next move. Nothing a cycle is judged on changes.

## 0.56

**The release being moved to makes the move** (D-213). `sdlc upgrade apply` moves a solution to the release that
runs it: adoption, the factory's merge, what an upgrade may carry committed on `upgrade/sdlc-<release>`, and that
commit held to the same upgrade check its pull request will run. With `--push` it then pushes the branch and opens
the pull request, and only when the check holds. The upgrade pipeline shrinks to settling the release, installing it
and running that command as it, so a fix to how a move is made reaches a solution on its next move rather than after
a person moves it by hand. A person may run it too, from the integration branch: one command where `sdlc upgrade`
used to print four. What each release changed that a later one undoes — the pipelines 0.53 moved, the steps
templates stopped writing — is one list the binary carries, read from the files, so a solution any number of releases
behind takes what it still needs. It moves up only; to go back, revert the upgrade's pull request.

**What moving to it asks.** The first move to 0.56 is made by the solution's current upgrade pipeline, as before, or
by hand where that pipeline cannot open a pull request (any written before 0.55.1): install 0.56 into the tool
manifest on the integration branch, then `dotnet sdlc upgrade apply --push`. The pipeline it writes makes every move
after that. Nothing a cycle is judged on changes; it is a minor because the upgrade pipeline's shape and what
`sdlc upgrade` tells a person to do both changed.

**From 0.56.1 a reader that stops says why, and takes no other reader with it** (D-214). A reader that exited before
reading its whole prompt used to end the whole run with *The pipe is being closed.* and nothing else, and every
reader still running left an empty answer. Now it fails alone, with what it said, and the rest carry on. At most
`SDLC_READERS` readers run at once, 8 unless set on the machine, so a harvest no longer starts every reader
together. Every run writes `run.log` beside its prompts, a line as each reader starts and ends, and a failed reader's
own words to `<reader>.err`; with `SDLC_TRACE` set, each reader's host writes its debug log there too. `sdlc settings`
shows both variables. **A `doctor` skill** runs `sdlc doctor` and answers the one check the binary cannot, whether
this session has the whole plugin (D-215): the plugin has thirty skills. Nothing a cycle is judged on changes.

**From 0.56.2 the upgrade pipeline can make the move it was written for** (D-213). It installs the release into the
tool manifest and then runs `sdlc upgrade apply`, which refused the manifest it had just changed as a change of the
team's not yet committed, so every run of the 0.56 pipeline stopped there. The same refusal met a person moving by
hand as above. A manifest whose only change is pinning the release being moved to is now the move's own and
committed with it; one changed in anything else is still refused. Nothing a cycle is judged on changes.

## 0.55

**Three sizes of run, each ending in one pull request** (D-205). A cycle is `/sdlc:build`, as before. A **wave** is
`/sdlc:wave`, renamed from `/sdlc:next`: every successor and parked cycle ready now, planned with the person in one
sandbox, then built one after another on `wave/<id>` into one pull request; under `approval: required` it still stops
at the approvals first. A **series** is `/sdlc:series`: wave after wave into `series/<id>`, in one worktree, until the
number of waves a person set or an empty backlog. Under `approval: none` it suggests each successor's intent, plans
and builds without asking anybody; under `approval: required` it plans nothing and builds approved cycles in wave
order. A blocked verification stops only that cycle and the cycles that depend on it. Its record,
`.sdlc/series/<id>/series.json`, is written only by the binary. `sdlc build --run`, `sdlc series start|wave|status|run`
and `sdlc branch <id> wave` are new. **The factory runs only series**: its pipeline's `cycle` input is replaced by
`waves`, and its process is started by the binary with its tools named, no longer with permission checks off.

**Readiness is judged against the branch the work builds onto** (D-206): a predecessor is ready once its passing
verify is committed there — the integration branch for a cycle or a wave, `series/<id>` for a series. `--onto
<branch>` on `backlog`, `cycles --queued`, `unpark`, `lead show` and `successor start` names it, and a run's branch
implies it. In a run each cycle's evidence is measured from the cycle before it; a cycle recorded again keeps its
base, and a merge of the integration branch taken in after the base is measured out of its change — recorded as
`merged.sha` beside `base.sha`, which needs git 2.38 or later. The pull-request check for `wave/<id>` and
`series/<id>` runs the whole chain for every cycle the run changes, then requires every test named in every built
cycle's plan to have passed at the run's last recorded run, and every change outside `.sdlc/` to belong to a built
cycle's recorded change.

**One report per run** (D-207). `sdlc report --run` renders the report a wave or a series ends on: a short entry per
cycle with its outcome, deviations, choices and concerns, a section per wave of a series with the forecast beside
what ran, what stopped and what it held back, every intent line a series left `(inferred)`, and every rule, decision
and successor named with its text. It is the pull request's body below a brief summary the agent writes, and a copy
goes to `.sdlc/reports/`.

**A series is abandoned in one step** (D-208): one abandonment record beside the series' record, printed by `sdlc
draft abandon --series <id>` and placed by a person, abandons every cycle that exists only in the series; an approved
cycle already on the integration branch stays as it stands, to be built again. A rejected series' cycles are gathered
from its branch for a harvest, and `sdlc harvest close` removes the series' folder with its last cycle.

**A harvest may answer a suggestion *covered*, and hands back by theme** (D-209). Under `## Covered`, a line names
the rule, decision, successor or file that already handles a suggestion; `sdlc harvest record` checks it exists and
refuses the sitting when it does not. A covered line's `Concern:` takes a tallied concern out of the ignored and
watch tallies. Declined, covered and ignored lines may be grouped under `### <theme>` headings. `sdlc harvest summary
<proposal file>` prints each answer counted by theme and every id the file names with its text, and every harvest
skill hands back through it; `sdlc harvest --history` shows ids with their text too.

**What moving to it asks of a solution:**

- **`/sdlc:next` is now `/sdlc:wave`**, with no alias. A wave's cycles now go out in **one pull request**, not one
  each.
- **The factory pipeline's `cycle` input is replaced by `waves`.** Rewrite it: run the upgrade pipeline, or `sdlc
  factory --keep` on a branch and merge it — a pipeline still carrying the old `build the queue` step does not carry
  this release's steps, so it is rewritten and the team's pool named. Its process now runs with its tools named
  rather than with permission checks off, so **a solution whose build needs a command beyond the defaults declares it
  in `build_tools`** in `solution.md` (D-202), or the factory's run is refused it.
- **Harvest suggestions have a fourth answer.** A concern a rule, decision, successor or file already handles goes
  under `## Covered`, not `## Declined`; a covered line naming nothing real refuses the sitting at `harvest record`.
- **`.sdlc/series/` is new.** Its `series.json` is written only by the binary and denied to agents, as the harvest
  ledger is; the abandonment record beside it is a person's file.

**From 0.55.1 the upgrade pipeline can finish a move.** Until it, no run could open its pull request, on either
platform: the script ran `sdlc init` before setting a git identity, so adoption's own commit failed on any agent
without one; had it succeeded, it would have left nothing staged for the script's commit, which then ended saying
the release writes nothing new. The identity is now set first, adoption's commit is taken back into the working
tree, and only what an upgrade may carry is staged, as before. The script runs the release through the tool manifest
(`dotnet sdlc`) rather than replacing the agent's global binary, which failed with *Invalid cross-device link* on an
agent image that carried an older release in a lower layer. And `sdlc init` now commits the pipelines it moves into
`.azuredevops/` (D-203) whole, rather than leaving the old files deleted and the new ones untracked. A suite test now
runs the script under bash, with no git identity, against a throwaway remote. **A solution's upgrade pipeline is the
copy on its own integration branch, so its first move to 0.55.1 or later is made by hand, once**: `dotnet tool update --local
MofonCode.Sdlc.Cli --version <release>`, `sdlc init`, `sdlc factory --keep`, on a branch, into a pull request. The
pipeline it writes makes every move after that.

**From 0.55.2 a machine's upgrade no longer looks broken after a build past `.0`.** A plugin installed from the
marketplace says `0.55.0` whatever the build, because the build is stamped only into the package (D-197), yet `sdlc
version`, the `upgrade` skill's check and the install guide all said the plugin's number had to match the binary's,
so every upgrade to a `.1` or later reported one half behind. They now compare the first two numbers, as the
session-start check already did. `sdlc doctor` expects `Skills (29)`, not 28. Nothing changes for a solution.

**From 0.55.3 a version move asks less.** `sdlc factory --keep`, which the upgrade pipeline runs, no longer rewrites
a factory pipeline whose framework steps an older release wrote: it writes this release's steps and carries the
team's pool and its own steps into them, each named in the report and the upgrade's pull request, so a person checks
none is a step an older release wrote and this one dropped (D-210). Only a file it cannot read that way is rewritten,
as before. And taking an intent to plan is a *go*: `to-plan` no longer stops on lines still marked `(inferred)`, but
adopts each as written and names it when it hands back, for a person to correct any afterwards (D-211). Nothing a
cycle is judged on changes.

**From 0.55.4 a version move writes both pipelines.** The merge no longer carries a step an older release wrote: one
whose name a release dropped, or one reading a parameter this release no longer declares, is left out and named,
and an action at an older version is replaced rather than kept beside the new one (D-212). On Azure DevOps `sdlc
init` merges the chain check, `.azuredevops/sdlc-verify.yml`, the same way rather than printing this release's steps
for a person to bring in. Run against a governed solution's 0.51 to 0.55 move, both pipelines came out identical to
the copies a person had made by hand. Nothing a cycle is judged on changes.

## 0.54

**A harvest keeps what it found about the framework** (D-204). Notes under `## For the framework` were written into a
report git ignores and lost at close. `sdlc harvest record` now keeps them in `.sdlc/framework-harvest.json`, each
headed by the part of the framework it is about, with a kind — `cost`, `missing` or `defect` — the releases its
cycles ran on, and its evidence, which stays in the solution. `sdlc harvest close` keeps each closed cycle's
releases, what each reader raised, and what each document cost. `sdlc harvest framework` prints what of both could
be handed to the framework's maintainers, without the evidence, cycle ids, files, commits or the solution's own
rules, and `--out` writes it as a file. It sends nothing. The constraints report prints the release each cycle ran
on, and `harvest-constraints` notes a rule any solution would need as `missing` as well as proposing it locally.

**What moving to it asks of a solution:** a proposal file written by an older release whose `## For the framework`
headings carry no surface or no `Kind:` line is refused at `sdlc harvest record`. Record it before moving, or give
each heading a surface — `stage:verify`, `perspective:security`, `CON_06` — and a `Kind:` line, then record.

## 0.53

**The framework's Azure DevOps pipelines move into `.azuredevops/`** (D-203), named as on GitHub:
`sdlc-verify.yml`, `sdlc-upgrade.yml` and `sdlc-factory.yml`. A team's own `azure-pipelines.yml` is no longer in the
way, so a solution that already had CI gets the chain check written rather than printed. The chain check is kept
while it carries the release's steps, with the team's own beside them.

**What moving to it asks of a solution on Azure DevOps:** take this release by hand, not through the upgrade
pipeline, because the one an older release wrote commits only the paths it knew. On a branch, `sdlc init` moves
each framework pipeline from the root unchanged, your own steps with it; merge that by pull request. Then point each
pipeline in Azure DevOps at its new path — **Edit > ... > Settings > YAML file path** — and the build validation
policies follow. `sdlc doctor` says so while any is left at the root. On GitHub, nothing.

## 0.52

**A build's own process can run its own steps** (D-202). `sdlc build` started its process without the skills its
playbook runs, so on a machine whose own settings did not already allow them, every build was refused `implement`
and ended without a report. The process is now allowed `implement`, `verify`, `remediate`, `pr` and
`resolve-conflict`, and the suite holds that list to the skills table.

**A solution names the commands its build needs beyond the framework's own**, in a new optional key in
`solution.md`: `build_tools: pwsh, docker`. Each bare command name is allowed to the build's process, and nothing
wider. The build playbook now says how a headless process writes its commands so a permission check can read them,
and the refusals guide has an entry for a tool the build's process was not given.

**What moving to it asks of a solution:** nothing, unless its build runs a command beyond `sdlc`, `git`, `dotnet`,
`gh` and `az` — an evidence script's shell, a container. Then add it with `sdlc draft solution` and a rename. A
person who allowed the sdlc skills, PowerShell or Docker in their user-level settings to get a build through can
take those rules back out.

## 0.51

**The upgrade pipeline runs on the agent the platform names** (D-201). On Azure DevOps it runs on the pool the
pipeline variable `SDLC_AGENT_POOL` names: a pool of your own, or `Azure Pipelines` for a Microsoft-hosted agent. An
organization with no Microsoft-hosted parallel job could not run it before. On GitHub, the repository variable
`SDLC_RUNNER` names a label of your own runners, and unset it takes a GitHub-hosted runner as before.

**What moving to it asks of a solution on Azure DevOps:** set `SDLC_AGENT_POOL` on the upgrade pipeline before its
next run, and for a pool of your own, let the pipeline use it once, under the pool's Security > Pipeline
permissions. Unset, a run fails with *Could not find a pool with name $(SDLC_AGENT_POOL)* and changes nothing. A
solution taking 0.51 by a run of its 0.50 pipeline sets it before the run after.

## 0.50

**An intent is suggested and confirmed, and the interview is on request** (D-200). `/sdlc:intent` reads the
solution's decisions, rules, declared stack and the code your request touches, writes `intent.md` straight away and
prints it, with every line that is its own reading marked `(inferred)` — a premise carried from a lead you never
said included. It asks in one message about those lines, a departure from a recorded decision, and the
perspectives it added, and edits the file as you answer. `--interview` asks one question at a time as before; a new
solution is always interviewed, and the skill offers the interview when a request is too thin to read a direction
from.

**An intent that still marks a line `(inferred)` is a shape problem**: its panel names it, `to-plan` stops that
cycle, and `verify-chain` refuses it at the pull request.

**A solution takes a release by running its upgrade pipeline, and a machine by `/sdlc:upgrade`** (D-201). Adoption
now writes `.github/workflows/sdlc-upgrade.yml`, or `azure-pipelines.upgrade.yml` on Azure DevOps. A person starts it
on the platform, naming a release or leaving it empty for the newest. It moves the pin, runs adoption and
`sdlc factory` as that release, and opens the pull request the upgrade check accepts. It never runs on a schedule.
On GitHub it needs a GitHub App's id and key (`SDLC_UPGRADE_APP_ID`, `SDLC_UPGRADE_APP_KEY`), because a pull request
opened with `GITHUB_TOKEN` starts no workflow. `/sdlc:upgrade` moves this machine's binary and installed plugin to one
release and checks they agree. `sdlc upgrade` points to the pipeline where a solution has one. **From 0.50.1** the
pipeline runs `sdlc factory --keep`, which leaves a factory pipeline as the team has it, its own pool and steps
included, while it still carries every step the release writes; one that does not is rewritten, the team's pool is
named, and the pull request says to put back what the team added. Before it, every run rewrote the file and dropped them.

**A release no longer asks for an agent to be rebuilt.** Every run already installs the release its branch pins, so
the image's copy is a cache. The new **agent-image** guidance says how a solution keeps its own agent's image
current: the definition in the repository, and a rebuild a pipeline asks for and checks. Open cycles stay on the
release they opened on.

**What moving to 0.50 asks of a solution.** The move to 0.50 itself is by hand, as before, and it writes the
upgrade pipeline. Set up its token once, as the installing guide's Update section says. Every move after that is a run.

**A minor** because what the intent stage asks of a person changes, and an intent can now be refused for a mark
left in it. No intent written before this release carries one.

## 0.49

**Every merge to main that ships is a release a person approves or rejects** (D-197). The framework builds from one
branch: a feature branch is squashed into `main`, `ci.yml` builds and tests it, and `cd.yml` waits for approval and
publishes. There is no `development` branch and no preview. The version is `<major>.<minor>.<build>`: the line is
declared, and the build is counted from the merges since it moved, so `0.49.0` is the first and every release after
it the next number. The major stays 0 while the framework is alpha.

**An agent may run adoption** (D-199). The hook no longer refuses `sdlc init`, so the `init` skill runs it rather
than handing you the line, an agent refreshes a solution after an upgrade, and a commit message or search that
mentions the command is no longer refused. What adoption decides it still only drafts, and you place each draft;
the skill then commits what you placed, since the rename was the decision.

**The session-start check compares the release line.** A plugin installed from the marketplace says `0.49.0`, and a
binary from any build of 0.49 is the same release to it.

**A trunk is supported as a setting** (D-198). Name the default branch as the integration branch --
`integration_branch: main` -- and `sdlc branch-policy` prints one squash policy and no promotion, where it printed
two policies that left no way to merge. It asks the platform which branch is the default, as `sdlc doctor` already
did; unanswered, it prints both and says which a trunk skips. The pipeline guidance says how a trunk delivers to
dev and prod on GitHub and Azure DevOps, and that a build nobody promoted ends cancelled or skipped, never red.

**A proof table's Case is not read as a test.** A criterion's first row whose Case opened with a name in backticks
-- a file, `pipeline.yml` -- joined the run of test names the entry opens with, and `verify-chain` refused a
verified cycle because no test of that name had passed. The chain now reads only the Test column as names, so a
plan that met this needs no reopen: run `verify-chain` again on a build that has the fix.

**A minor** because the numbering changes what a solution pins: from here a pin names a build, and the newest build
of a line is the one to take. No cycle blocks differently.

**Moving to it.** Pin `0.49.<build>`, the newest on nuget.org, with `dotnet tool update --local
MofonCode.Sdlc.Cli --version <it>`, then `sdlc init`, as for any release. There is no preview to pin any more.

## 0.48.0

**A pull request that changes only `.sdlc/` is not built** (D-193). `sdlc admission` answers `true` whenever every
path a pull request changes is under `.sdlc/`, whatever the branch, so a harvest or a successor review skips the
build and the tests as a plan already did. The chain still judges each one, and the harvest check already parses
the records and successors it carries. A pull request carrying successors alone had taken a governed solution's
full run: thirteen minutes, ten of them one end-to-end suite.

**A promotion always builds, and skips the tests the integration branch already ran** (D-196). Both generated
pipelines ask the platform for this pipeline's green runs on the source branch and hand them to the new
`sdlc tested`, which says `true` only when the promotion merges exactly that tip and a green run of it is listed.
The build still runs, so the release carries its own version. Anything else runs everything.

**Guidance: the framework's opinion, handed to a plan, overridden by the solution** (D-195). A guidance entry is a
short document naming the files that switch it on. The framework's are in the binary; a solution's own under
`.sdlc/guidance/` replace them by name. `sdlc guidance <id>` hands a plan the entries its declared files switch on,
and the `plan` skill reads them last — after the code, the decisions and the rules — and says why in a line where
it departs. Nothing judges a plan against guidance and it never blocks. The first entry is the pipeline.

**Every concern the harvest counts keeps its reason** (D-194). A concern watched below the bar, or ignored, carries a
`Why:` line — what it prevents and what it promotes — so the case for it survives the cycle folders it came from.
`sdlc harvest --history` prints it.

**A minor** because a stage writes more than before: a plan reads guidance and says why where it departs, and a
harvest sitting writes a reason under each new concern. The pipeline templates gain a step.

**Moving to it.** **A solution on GitHub** receives the new promotion step in the upgrade pull request that moves its
pin, written by `sdlc init`. **A solution on Azure DevOps** whose `azure-pipelines.yml` was its own before adoption
gets the template printed rather than written, as always: place the step named *has the integration branch already
tested this*, and the `ne(variables.tested, 'true')` condition on its test and publishing steps. Without it,
promotions keep running the tests and nothing else changes. The records-only skip needs no pipeline change: the
pipeline already asks `sdlc admission`, which answers the wider question once the pin moves. For the promotion step
to read the runs, a GitHub workflow's token needs to read actions, and an Azure DevOps build service needs to read
builds; where it cannot, the tests run.

## 0.47.0

**The framework says what it is, in one definition, everywhere it introduces itself.** The README, `CONCEPT.md`
§1 and both plugin manifests carry the same statement word for word, and `marketplace.json` and the package page
open with its first sentence; the README leads with why to choose it and the steps a
person walks; Where it stands is one row per capability; and this file holds the release history the
README used to. The package page nuget.org shows is rewritten in the same voice, with its skill and
protected-file counts corrected and held by the suite, and the definition's first sentence is held in every place
the framework introduces itself. The documents, guides, skills and the binary's own help were read against each
other and brought into agreement. No solution that adopted the framework is named anywhere in the repository:
evidence a release rests on is described, not attributed.

**A blocking finding must stand on a rule that binds the document it judges.** A blocker citing a superseded rule,
another document's rule or an id nobody issued is drafted as a suggestion saying so, and `sdlc round` refuses a
draft that still carries one (D-174). A perspective blocks only on the rules its document lists as bullets, where
they bind: operability on `CON_20` at a spec, the others on nothing (D-175). Three rules now forbid what their
readers were already told to apply them to: `CON_25` supersedes `CON_07.2` and holds a change to what the plan or a
deviation describes in any file, `CON_26` supersedes `CON_05` and counts a criterion another rule requires as
supported, and `CON_27` supersedes `CON_24` and accepts a decision deviation as a declared departure (D-176).
`CON_12.2` and `CON_10.3` are wording revisions. A finding carries its rule's own line word for word: `round
collect` copies it in, and `sdlc round` refuses a new finding quoting it otherwise (D-177). Rounds already recorded
are not judged again.

**A person walks five steps, and *build it* goes all the way to the pull request** (D-178..D-182). Begin an
intent, take it to plan, approve (when the solution requires it), *build it*, review the pull request. *Build it*
takes the approved plan out of its sandbox itself, then, in a process of its own — the factory's path for one
cycle, asking nothing — builds, verifies, remediates while that is working and opens the pull request. A stalled
remediation may take one different approach as a deviation, never changing what *done* means or widening the
cycle, before it escalates when that stalls too or three deviations bend the same text; the every-fourth-pass
check-in is gone (D-179). Where the approved text was silent and a reviewer would want to know, the build records
a **choice** in `deviations.md` (D-180). It hands back **the report** — every deviation, every choice and every
concern, `sdlc report <id>` — which leads the pull request, and **merging accepts it**: deviations are no longer
answered in the approval ledger, the pull-request check and a reopen no longer wait on an answer, and
`draft approval --accept/--decline` is gone. To change a line of the report, a person says what instead and
remediate changes the code on the same pull request, asking until the instruction says what to do (D-181). No step
names a new session or an admission, and the pull request no longer asks about a harvest: the report's last line
suggests it once the pull request has merged (D-182).

**The binary starts every process the chain runs** (D-183). No skill starts a reader, an adjudicator or the build
itself any more, so a skill needs no permission to start one and no multi-line shell its host could not
pre-approve — which is what kept a headless build from getting past its first reader. `sdlc round run` starts a
round's readers, `sdlc harvest read` and `sdlc harvest review` a harvest's, and `sdlc build` is *build it*: it commits
the approval a person placed if it is uncommitted, admits the plan, prepares the build's worktree and starts the
build there with its tools named and permission checks on. A person's change at the pull request, and their
instruction after an escalation, reach remediate: `sdlc cycles --here --for remediate` finds a cycle `blocked`,
`escalated` or passed with its pull request open, `sdlc branch <id> remediate` prints the worktree to work in, and
`sdlc evidence --retire-pass` retires a pass a person asked to change. The panel sends a blocked cycle to
remediate. A deviation never narrows a criterion: one the code cannot meet escalates (D-179).

**Every skill is a playbook or does one job, and building has one name** (D-186..D-188). The kind is what a skill
does, never who starts it. A **playbook** composes: it runs other skills and does no stage work itself — `to-plan`,
`next`, `build`, `remediate` — and what runs what never loops back. Every other skill does one job, one kind of
output, and starts no other. **`steer` and `resolve-conflict` are single skills now**: `steer` writes a correction
and `to-plan` checks again after it — `/sdlc:to-plan <id> "what to change"`, or just saying it, is how a person
steers — and `resolve-conflict` resolves and records evidence, pushing nothing, while *fix it* (`remediate`) runs it
first on a pull request that conflicts, then verifies and updates the pull request. The skills index declares each
one's kind in a table the suite holds, with four tests, and AGENTS.md states the rule. **`build` is the one
name for building**: given an id it builds that cycle, given none every approved one, and with `--unattended` it is
the build's own process and the factory's run. `batch-build` and `sdlc build-run` are gone, with no alias: `sdlc
build [<id>]` starts the build, and is the one stage name the binary runs rather than answers. **`implement`** is a
new skill — the code, the tests, the deviations and choices, and the evidence — which `build` hands the plan and
`remediate` hands findings or a person's instruction; `remediate` is the *fix it* playbook around it. **The loop
leaves the stage skills**: `intent`, `spec` and `plan` each write their document and stop, and `to-plan` runs the
interrogate-and-refine loop on each — the intent's first — handing back once (D-188, reversing D-29).

**Mining becomes a harvest, read one aspect at a time, and only from completed cycles** (D-189..D-192). A cycle is
**completed** once its pull request merged after a passing verify, or a person abandoned it, merged or not: a cycle
stopped before any of it merged is read from its own branch, only what the harvest keeps reaches the integration
branch, and `sdlc tidy` lists the branch once the harvest merges; nothing still in flight,
and nothing that passed verify without merging, is read or counted (D-190). The `harvest` playbook runs five skills,
each one aspect and callable alone — `harvest-constraints`, `harvest-decisions`, `harvest-suggestions`,
`harvest-stack`, `harvest-areas` — one at a time, each handing back a short report for the person to mark before the
next starts (D-191). **A decision is defined** (D-189): a choice with a real alternative that future cycles will meet
again, whose reason is not in the code, and that forbids nothing. A person's own words — a fixed decision, an
abandonment or reopen reason, a declined deviation — qualify once; a plan's prose only when the same choice recurs in
two or more cycles; a fixed decision marked unconfirmed never. An abandoned cycle gives its reason, its findings and its
suggestions, never its plan's approach. **A cycle closes only once every aspect is answered**: `sdlc harvest close`
checks the ledger, records each closed cycle and commits the removal of their folders on a `harvest/<date>` branch,
and `close-cycle` pushes it and opens the pull request (D-192). The ledger is `.sdlc/harvested.json`. **`propose` is
retired**: its constraints and decisions are harvest aspects, a rule a person has in mind is `sdlc constraints --new`,
and the theme's skeleton is `sdlc theme`, now a skill of its own. `sdlc mine`, `sdlc draft mining` and `sdlc propose
...` answer with their new names. The skill count is now twenty-seven.

**A minor** because a round may now demote or refuse what it recorded as blocking before, three rules change
what is forbidden, a deviation narrowing a criterion is refused, and a person walks different steps: they no longer
admit a plan, open a session for the build, say *open the pull request*, or answer deviations in a file; and
*take it to plan* now checks the intent, which the intent skill no longer does itself; and a harvest reads only
merged or abandoned cycles and closes one only once every aspect is answered.

**Moving to it.** A cycle in flight keeps its deviations: one answered in the approval ledger before this release
is still read as answered, and one left unanswered no longer holds the pull request — merging accepts it. A
criterion narrowing a person accepted before this release still holds; a new one is refused. **A solution with
a factory pipeline** receives `/sdlc:build --unattended` in place of `/sdlc:batch-build --pr --unattended` in the
upgrade pull request that moves its pin, which `sdlc upgrade` lists; nothing else needs a hand edit.
**A solution that used `sdlc propose` or `/sdlc:mine`** runs `/sdlc:harvest` instead; the old commands answer with
their new names. No solution had a `mined.json`, so there is no ledger to move.

## 0.46.0

**Four design gaps found by mining a real solution's cycles are closed.** A criterion only the run as a whole
could show, such as how long the suite takes, now breaks `CON_12` at spec, and the spec readers are told what the
evidence is (D-167). A proof living in code the change did not touch is handed to the verify as that test's
block, or a file the proof names (D-168); on one real cycle that is 98 KB per reader, cached with the shared
block. A run keeps its timings in `timings.json`, which no reader sees (D-169). `sdlc upgrade` prints everything
an upgrade moves, in order (D-170), and `sdlc suggestions <id> --renumber` mends an id a merge recorded twice
(D-171). In an adopted solution the plugin's hooks step aside for the ones adoption wrote, so each check speaks
once (D-172), and a successor can be marked as a gap in the framework, which mining lists to be filed there
(D-173). **A minor:** the widened rule can block a spec that passed before.

## 0.45.0

**A round costs about half.** The block every reader shares is handed over as a system prompt with one reader
started first, so the host caches it, and readers start outside the checkout, so they are no longer handed the
project's memory and git status (D-163). On one real plan round the blind readers went from about $0.79 to $0.33;
a verify round has not been measured. Perspectives read a cycle's first verify round only (D-164), a verdict
conceding on evidence a round already judged goes to remediate without another round (D-165), and `sdlc mine
--cycles` mines a backlog in batches (D-166). **A minor:** the prompt files changed shape, so a 0.44 skill
driving this binary would hand its readers only their own part.

## 0.44.1

**The binary does the hand work mining found.** A session settles earlier findings with `round collect
--answered/--withdrawn` instead of editing the round file. A person's answers to deviations are drafted in with
`draft approval --accept/--decline`, `draft solution` moves the approval and the coverage floor, and the approval
rename uses absolute paths, so it works from any worktree. `sdlc branch <id> build` finds a plan on an admission
branch. `sdlc tidy` prints the removal of what has merged, and the panel stops offering a pull request after the
merge (D-162). Nothing a cycle passed before blocks now, so it is a patch.

## 0.44.0

**What mining found in the plumbing is fixed.** The adjudicator reads the coverage, so a criterion about the
floor can be met. `verify-chain` fails when git would leave an evidence file out of the commit, and a new cycle's
ignore file keeps them in. Recording a new run retires a blocked verdict instead of refusing at the end of the
run. A fenced verdict is taken, a plan's areas are checked before its readers run, and the status panel stops
listing every successor (D-161). **A minor:** the chain has a check it did not have.

## 0.43.0

**No artifact declares a format version.** Every file a cycle wrote said `framework_version: 1.0.0`, which read
as the framework's release and was never true, and nothing read it; the format moved twice without it. It is no
longer written or required, and a file written before carries it harmlessly: an older cycle reads, verifies and
stays signed as it was (D-160). The release a round ran on is in its findings ledger, as before. **A minor:**
what a stage writes changed; nothing that passed now blocks.

## 0.42.0

**The seven-step cycle.** A person walks seven steps — begin an intent, take it to plan, steer, approve, build,
fix, open the pull request — and can say each in a sentence; every hand-back offers the next one in words, and
the panel names the step rather than `interrogate` or `refine` (D-158). `batch-plan` is now `to-plan`, takes one
cycle or every one, picks a cycle up where it stopped, and drafts the approvals. A green build verifies itself,
and remediation verifies again after each pass and goes round while it is working, checking in every fourth pass
(D-159). The new session is named once, before the build. **A minor:** a person types different things, and
`batch-plan` is gone.

## 0.41.0

**The coverage floor.** The whole codebase was held to the highest rate it ever reached, with no slack, and one
real solution at 99% refused a cycle that did nothing wrong once its test harness changed how coverage was
measured. Now a codebase at or above `coverage_floor` in `solution.md` holds whatever its baseline, and the
baseline follows it; under the floor it may still not fall (D-157). The key is new and defaults to 80%, so an
existing solution needs no edit. **A minor:** what a cycle is refused for changes, and a person has a key to
write.

## 0.40.0

**Deviations.** A build or a remediation that cannot follow the approved text records a deviation in
`deviations.md` and keeps going, instead of stopping for a reopen; every verify reader judges against it, and a
person answers each one with the same approval drafter before the pull request (D-156). **A minor:** build and
remediate write a new file, the verify readers read it, a change departing from the plan with no deviation
describing it is blocked, a reopen is refused while a deviation is unanswered, and the pull-request check waits
on the answers.

## 0.39.0

**Mining, areas and husks.** Reading the record across cycles is now `/sdlc:mine`; `converge` means only a
document's rounds settling (D-148). A recorded entry's title is its headline, held to fifteen words and each
clause to sixty. A solution may name the parts of its code in `areas.md`, built up from what plans propose, and
every reader then gets every headline but in full only what its change reaches (D-150, D-151). `sdlc mine record`
turns mined cycles into husks whose folders a person deletes through a pull request the check admits as mining
(D-152). **A minor:** a plan of a cycle opened on it names its areas, or its round is refused. Since 0.39.1 the
report lists the finished cycles' open suggestions, and a suggestion mining ignores is tallied by concern so one
ignored in three cycles reaches the bar (D-153). 0.39.2 lets an upgrade pull request keep a solution's own
factory pool while taking the release's other sections (D-154). 0.39.3 fixed `sdlc admit` crashing when it sorted
two approved plans.

## 0.38.0

**Planning in a sandbox, parking, and an intent that can still change.** The intent skill opens one worktree on
`sandbox/<id>` for every cycle a piece of work turns into, and `sdlc admit` composes what is approved onto an
admission branch the check already knows (D-144). Before the spec, `/sdlc:steer` takes a correction in words that
may add, drop or reword an outcome, and `/sdlc:intent --reslice` splits an intent or joins several (D-141). A
skill acting on one cycle takes its id as optional, and `sdlc cycles --here` names the cycle or lists the ones to
ask about (D-142). `sdlc park` keeps a plan that needs another's unbuilt code, `sdlc backlog` shows the parked and
the successors in the waves they come ready in, `sdlc unpark` takes one back once its predecessor merged, and
`/sdlc:next` plans whatever the last merges made ready (D-145..D-147). The factory is started by a person, never
on a schedule, and has no Operate step (D-143); a solution with a factory pipeline from an earlier release keeps
its schedule until somebody runs `sdlc factory` again and commits it, and `sdlc doctor` names it a problem until
then. `sdlc new` no longer refuses uncommitted work, which the plan switch refuses instead. `sdlc discard` says
what throwing a sandbox away would lose, and an abandoned cycle reaches the integration branch as a record by
`sdlc admit`.

## 0.37.0

**The decisions run through the whole cycle.** Every reader of an intent, a spec, a plan and a verify is handed
the decision record, a departure is declared where it arises and reported at the gate (`CON_24`), and a new
reader at verify holds the change itself to the plan and the decisions. **A minor:** a round may now block what
it passed before, since the rule against changes outside the plan's purpose reached no reader until this.

## 0.36.x

- **0.36.10 — running without approvals.** `approval: none` in `solution.md` lets a cycle build once its rounds
  are clean; a blocker, an uninterrogated document and a document edited after its round still refuse. Under
  it, nothing local anchors a findings ledger: an agent could rewrite one, and git history and the pull request
  are what remain (D-137). `sdlc settings` shows each setting and whether it was written or defaulted.
- **0.36.8 — branch policy has a default, printed rather than applied, on both platforms.** Pull requests only
  into the integration and default branches, nobody bypassing, the check required on both, squash into one and
  merge commits into the other, and only the integration branch or a `release/*` branch promoting, which the
  pipeline's `sdlc promotion` decides. `sdlc branch-policy` prints the commands and `doctor` reads them back
  (D-136); `--approvals`, `--owner` and `--self-approve` add reviewers, a required approver, and an author
  standing in for one.
- **0.36.7 — a cycle can run on a change to the framework nobody has published.** `SDLC_DEV_BUILD` hands every
  `sdlc` in a terminal to a local build, which calls itself `-local`; a cycle any round of which it wrote is a
  test run, and `pr-ready` and the pull-request check refuse it (D-135).
- **0.36.6 — dependency moves need no cycle.** A pull request that only moves versions in
  `Directory.Packages.props`, `global.json` or the tool manifest is checked by comparing everything else; a
  package added or removed is still a cycle's (D-134).
- **0.36.5 — the upgrade check compares a pipeline step by step.** 0.36.4's word-for-word comparison refused a
  real solution's move to it, which merged on a policy override; 0.36.5's comparison passes that same change
  replayed in a copy of the repository, and refuses an edited step of its own (D-133).
- **0.36.1 onward — a preview per patch.** `.github/workflows/ci.yml` publishes to nuget.org: a preview from each
  merge into development that ships, and a release from each merge to main once a reviewer approves it (D-135).
- **0.36.0 — a cycle runs on the release it opened on.** A solution pins the binary in
  `.config/dotnet-tools.json`, and the global `sdlc` hands every command on to that release. The release carries
  its own skills and hooks, and `sdlc claude` starts a session with them; plain `claude` loads the installed
  plugin, and a session-start hook says when that is another release (D-131).

## Before 0.36

- **The convergence changes.** The proof rules block what a test never reaches rather than what a reader can
  imagine (`CON_21` and `CON_22` supersede `CON_06` and `CON_08`, D-127); a suggestion may only sharpen an
  outcome (D-128); a plan probes the platform behaviour it rests on (D-129), proves in a table, and a verify is
  rewritten in place (D-130); each round records the release that wrote it (D-131); a criterion lists the cases
  it covers, so a case nobody listed is a suggestion at every later stage (`CON_23`, D-132). They were drawn from
  one real cycle of 88 rounds and six reopens. D-128's, D-129's and D-132's shape rules hold only cycles opened
  under them.
- **0.35.0 — `PRO_05`**, which asks a plan adding script to a Blazor page what Blazor already does. It reaches no
  solution adopted before 0.35.0 until a person adds its row to that solution's `techstack.md`.
- **0.32.0 — test output stays out of the commit.** A cycle opened before 0.32.0 keeps its committed `.trx` and
  `build.log` tracked: the ignore patterns stop new ones only, and `git rm --cached` removes the old.
- **0.31.0 — the findings ledger.** An artifact's rounds are one file, `findings/<artifact>.json`: each finding
  stored once, each round chained by hash, and an approval anchoring the round each ledger had reached (D-107). A
  cycle still holding round files is converted by its next round, with nothing to run. On a copy of one real
  cycle that took the planning documents from 17 MB of round files to 1.9 MB of ledger, with the same findings
  standing.
- **0.30.0** adds host tests to the skeleton, which a solution scaffolded earlier does not have, and `doctor`
  asks the platform whether branch policy requires the check (D-106).
- **0.29.0 — rounds through the binary, and coverage on the change.** A round is written by `sdlc round`, which
  refuses one out of the chain's order, and the hook denies writing one any other way (D-101). `verify-chain`
  refuses a change whose added lines are under 70% covered or that lowers the codebase's coverage, so a build
  records `--coverage` (D-103). The run mode `batch` is now `test`: an AppHost reading `SDLC_RUN_MODE=batch` has
  to read `test`, and the architecture suite a solution was scaffolded with before 0.29.0 does not carry the
  launch-profile test (D-102). `/sdlc:intent` plans each cycle in a worktree of its own (D-105). The .NET
  profile's *fake data and seeding* row reaches no existing stack until a person answers it.
- **0.28.0 — `PRO_04`**, an Aspire AppHost once a solution runs more than one process. It reaches no solution
  adopted before 0.28.0 until a person adds its row to that solution's `techstack.md`. 0.28.1 gave the factory's
  `claude` a credential, so a verify run unattended is interrogated.
- **0.20.0 — the declared stack is the only source of stack rules.** A solution adopted before 0.16.0 that never
  listed its stack rules is held to none: its old `profile:` line in `solution.md` is no longer read (D-81).
  `sdlc doctor` says so; `sdlc draft techstack` and a rename put the rules back.
- **0.18.0 — the pre-push hook is gone** (D-78): it was written and never installed, and where it ran it refused
  a push of work in progress. A solution adopted before 0.18.0 still has the file, and a clone that set
  `core.hooksPath` still runs it until somebody deletes the file or unsets the key.
- **`standard: profile` is named after something no solution records any more.** The key still means what it
  meant — new work follows the framework's conventions rather than the surrounding code — and the value was left
  alone because every existing `solution.md` is protected and already says it.
- **Iteration 3** shipped as `0.8.3` and is archived on the `archive/v03` branch.
