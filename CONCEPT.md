# ai-sdlc — concept

**Iteration 4.** Rewritten 2026-10-02 from a reconciliation of the previous draft against the
implementation, which closed twenty-four contradictions. That working-through is commit `adf15cc`
and is not carried forward as a file. Every decision since has been folded into the section it governs as it
merged, and §1 was restated on 2026-11-14 as the definition the README and the plugin manifests carry.

The original longhand draft is preserved unedited in [`CONCEPT.raw.md`](CONCEPT.raw.md).

**How to read this.** Sections 1 to 18 state what is true. Section 20 says why, one decision at a
time, with what was rejected. No section repeats a reason, and no decision repeats a design — one
fact, one owner. A statement in the design carries a `(D-nn)` marker where a decision governs it.

**Where a term is defined.** This document argues; it does not define. [`docs/README.md`](docs/README.md)
is the components document — every concept the framework names, with what it is, what uses it and where
it lives, in one or two sentences each. Read it first if a word here is unfamiliar, and put a new
concept's definition there rather than in the section that happens to introduce it.

Iteration 3 shipped as `0.8.3` and is archived on the `archive/v03` branch of this repository.
Where this document says a thing already exists, that is where it exists.

---

## 1. What this is

**ai-sdlc holds an AI coding agent, and the people directing it, to what was written down.**

Every change is planned before any code exists, challenged by a reader that never saw it written, approved by
a person against the exact text, and proved from recorded evidence. A pull-request check refuses anything
missing a link. The solution's rules and decisions live in the repository beside its code and carry from one
cycle to the next, so every stage of every change is read against everything settled before it. Whatever
contradicts them is brought into the open, for the person and the model alike, rather than slipping through.

That statement is carried word for word by the README and both plugin manifests; `marketplace.json` carries its
first sentence, and the package's page and `<Description>` open with it. This document is the
argument for each part of it. Three things it exists to make possible:

- **A person approves a plan before code exists**, and the approval is recorded against the exact
  bytes that were approved (§5).
- **Done is fixed before the code, and the verdict traces back to it.** A spec's criteria, and the cases
  each lists, close what *done* means for the cycle; the plan names the test that proves each one; a process
  that never saw the build adjudicates from the recorded evidence. Only what breaks that line, or a rule
  cited by id, blocks — everything else is a suggestion, which is what lets the loops end (§4, §6, D-127,
  D-132).
- **What was settled carries forward.** The solution's constraints and decisions are files in its
  repository, every reader of every cycle is handed them, and a departure from one is declared where it
  arises and shown to a person at the pull request rather than made silently (§7, §8.1, D-139, D-181).

**Approved plans can then build unattended**, one or many at a time (§10). That is a capability the three
make safe rather than a reason of its own: a cycle that cannot be made to pass stops and escalates, and its pull
request stays a draft nobody merges until a person decides (D-85).

The change moves through phases, each producing a file the next phase reads, and each file is challenged
against a fixed set of rules before it advances. Nothing advances on assertion. It is host-agnostic: the hooks
speak to more than one agent, and the merge check depends on none.

It has a strong opinion about the stack it scaffolds, and that opinion is swappable. The rules are
stack-neutral and travel to any stack; **the tool itself needs .NET**, so host-agnostic is not
stack-agnostic.

---

## 2. Principles

### 2.1 Enforcement lives below the agent

The agent is never the thing enforcing a rule. Three layers, and only the last is a guarantee:

| Layer | Mechanism | Bypassable by | Purpose |
|---|---|---|---|
| Advisory | skill and instruction text | the agent, constantly | guidance |
| Local deterministic | the `sdlc` gate binary, a pre-tool hook, a turn-end hook | a human with a shell | fast feedback |
| Non-bypassable | `sdlc verify-chain` as a pull-request check, plus branch policy | nobody without repo admin | the guarantee |

The promise made to a team is the third layer: **nothing merges unless the artifact chain is
complete, approved, and hash-matched.**

A rule of its own, carried from iteration 3: **a directory that appears enforced and is not is
worse than one that never pretended.** A check that silently does nothing — a CI job with no
credentials, a hook that fails to start — is the failure mode to design against.

### 2.2 The gate is a program, not a prompt

One executable owns every process constraint and exits non-zero with the warning text. Every skill
on every host does nothing but call it. The same binary runs in the pre-tool hook, in the turn-end hook, and
in the pipeline — one implementation, three call sites. It carries the schema evaluator with it, so
artifacts are fully validated where they are written.

**The command line is the mechanism** (D-26). If an MCP server ships, it is a surface over the same
commands rather than a second implementation.

### 2.3 Constraints belong in the lowest layer that can hold them

1. **The compiler.** Analyzers, `TreatWarningsAsErrors`, `.editorconfig` severities, central package
   management. An analyzer is the most host-agnostic enforcement there is — the build rejects the
   code whichever agent wrote it, with no hook and no adapter.
2. **A schema or a hook.** Anything mechanical about an artifact: a required section, a key that must
   be present, a file the plan did not declare.
3. **A constraint.** Only what needs reading comprehension — whether a spec answers its intent,
   whether a criterion is testable, whether a proof reaches its claim.

**Analyzers police the code, schemas and hooks police artifact shape, constraints police the
reasoning.** §7.2 makes this an admission test the library applies to itself.

### 2.4 Judging and editing are separate acts

`interrogate` judges and never edits. `refine` and `remediate` edit and never judge.

The corollary: **nothing that reacts to a failing test may edit a planning document.** If a red test
can cause an agent to adjust the spec, the criteria become whatever the code happens to do.

**What enforces it is the gate, not the hook.** The hook denies every agent write to `approval.md` and
cannot do more than that: it sees a tool call, which carries no skill identity, so it cannot tell an
edit to the spec made by `refine`, where it is the whole job, from the same edit made by `remediate`,
where it is the inversion (D-43). What catches the inversion is slower and certain — a planning
document edited after approval no longer matches the hash the ledger recorded, so `sdlc gate` and
`sdlc verify-chain` both refuse and name the document. So the inversion cannot reach a merge; it can
waste a cycle before the gate catches it. §6.3 says which guard is which.

### 2.5 Side research and evaluation run in a new process

The main window keeps only what it needs to decide. Interrogation, fresh readers, and any
go-and-find-out step run in their own process (D-01).

The verdict is one of them. The session running `verify` assembles what the adjudicator reads and records
what it returns, and a blocking finding against the verdict is answered by a new adjudication rather than
an edit. Every such process is started with `SDLC_READER=1`, so a red build's turn-end gate lets a reader's
turn end with its verdict (D-109).

**The binary assembles what a reader reads and collects what it says; the reader judges** (D-117). Which
files, in which order, under which headings is deterministic, so `sdlc round prompt` writes every
reader's prompt and `sdlc round collect` validates every answer into a draft round. A reader is started
with no tools, because everything it may read is in its prompt (D-118). **The binary starts it too**: `sdlc round
run` launches every reader, a harvest's readers and the build's own process are started the same way, and no skill
types a launch line or runs with the host's permission checks switched off (D-183). **No more run at once than
the machine allows, and every run keeps a log**: each reader's start and end in `run.log` beside the prompts, and a
failed reader's own words beside its answer, so a run that stops partway says where and why (D-214).

### 2.6 Flexibility comes from making compliance cheap

Not from making constraints optional. Where the correct path is expensive, the answer is a tool that
makes it affordable — never a shortcut around it (D-17).

### 2.7 The plugin does not govern itself

ai-sdlc is not an ai-sdlc solution. If it were, a change to a constraint would be judged by the
constraint it changes, and a defect that blocks the pull request would also block the fix for that defect.
The process is exercised by solutions that adopted it, and the worked example in `docs/samples/` walks one end
to end; no cycle runs here. **This repository names none of them** — evidence a decision rests on is described,
not attributed.

---

## 3. The cycle

```
intent -> spec -> plan -> build -> verify -> pr
                            ^         |
                            +- remediate (while reducing) -+
```

| Phase | Answers | Produces |
|---|---|---|
| `intent` | why this change exists | `intent.md` — the problem, not a solution |
| `spec` | what done means | `spec.md` — acceptance criteria, each testable |
| `plan` | how | `plan.md` — the approach, the files, the proof per criterion |
| `build` | the change itself | a diff, plus build and test evidence |
| `verify` | whether the change did the spec justice | `verify.md` — an outcome and its findings |
| `pr` | integration | a pull request |

Two loops run inside the phases:

```
interrogate -> refine -> interrogate         an artifact, until it stops converging
verify      -> remediate -> verify           the code, while each pass reduces what is open
```

**Neither loop counts rounds, and both stop on oscillation.** An artifact loop stops when one rule has
been answered and raised again three times (D-65). A remediation loop that stops converging — a pass undoes
earlier work, or two in a row reduce nothing — may take one different approach, recorded as a deviation, and
the next pass must then reduce what is open; it stops on the second time, or when three deviations bend the
same approved text (D-66, D-179). **A remediation halt sets the verify outcome to `escalated`,
and `pr` refuses it except as a draft (D-85). An artifact-loop halt reports and hands back to a person:** what decides whether
the artifact advances is still its open blockers, which already refuse the build (D-65). The
reason neither is a count: on the intent that ran eleven rounds, round seven found that the headline
change was unreachable and round eleven found that no success criterion failed if it were skipped
entirely — and a cap low enough to catch a loop going in circles would have stopped it at four.

**A person walks five steps** (D-182): begin an intent, take it to plan, approve — under `approval: required` —
build it, and review the pull request. *Build it* carries the cycle the rest of the way in a process of its
own: it admits the plan, builds, verifies, remediates and opens the pull request, and hands back one report of
every deviation, every choice the approved text left open, and every concern (D-178, D-181). Merging the pull
request is how the person accepts what the report says; asking for a change sends the build round again into the
same pull request.

**The loop is a playbook's, not a stage's** (D-188). `intent`, `spec` and `plan` each write their document and
nothing else; the playbook that drives them — `to-plan` for all three, after `steer` when a person said what should
change, and `wave` and `series` through `to-plan` — runs interrogate, refine, interrogate again until the round is clean, a
reader reports a conflict, or the loop is stuck, then reports and hands back. **A playbook composes other skills and
does no stage work; a single-responsibility skill does one job and starts no other skill; the kind is what a skill
does, never who starts it** (D-186).

A stage will not run until the artifact before it has an interrogation round with no open blocking
findings (§5.4).

### 3.1 Every change to what the solution does runs the full chain

`intent` suggests the intent from the record, or interviews the user, and establishes whether this is a new solution, a feature addition, a
feature change, or a bug fix. **Intent, spec and plan are all required, always.** The classification
informs how each artifact is written — a bug fix's spec derives its criteria from a reproduction
rather than a desired outcome — and never skips one.

**The type is settled before anything is written, because it decides what the intent must say** (D-95).
A person may name it — `--type bug`, `add` or `change` — and a lead may carry it; a new solution has no
flag and is detected, as a scaffolded solution with no cycle yet approved.

**The intent is suggested from the record and confirmed, and the interview is on request** (D-200). The skill
reads the decisions, the constraints, the declared stack and the code the request touches, writes `intent.md`
at once, and marks every line that is its own reading `(inferred)` — a premise carried from a lead the person
never said included. It asks, in one turn, about each mark, a departure from a decision, a bounding word and the
perspectives, and nothing a file answers or no answer would change; it edits the file as the person answers, and
the schema refuses an intent that still carries a mark. Taking the intent to plan is the person's *go*: `to-plan`
adopts each line still marked and names it in its hand-back (D-211). `--interview` asks one question at a time, by type, each
with example answers, and a new solution — or a request too thin to read a direction from — is interviewed. On
either path *not sure* is an answer with a place to go. The intent's sections are the same for every type and
both paths: the questions vary, the contract downstream does not.

**Work is sliced into atomic cycles before any opens, and the person decides the slicing** (D-25, D-125). **The
pieces are planned together, in one sandbox** (D-144), and what is approved leaves it by `sdlc admit`: an
admission branch the pull-request check already knows, which `/sdlc:pr --plan` pushes as a plan pull request into
the integration branch, and which a solution with no remote builds from. A plan only in a sandbox is admitted before
it builds while there is an integration branch to admit it to, and *build it* runs that admission itself (D-162,
D-184).
`intent` may first propose the most atomic slicing it can find: a piece is **atomic** when it can be built,
verified and merged against the integration branch as it stands, without any other open cycle. The person
accepts it once — merging pieces, or marking one atomic — and nothing is sliced unattended. Each piece that
needs nothing unmerged opens as a cycle of its own; a piece that needs another's code waits as a **successor**,
a file and not a cycle, until what it succeeds has merged (§3.4). **A piece already planned that turns out to
need another's unbuilt code is parked rather than thrown back** (D-145): `sdlc park` keeps its id, spec and plan,
writes `parked.md` naming what it waits on, and the build queue holds it back until `sdlc unpark` takes it back
and its spec and plan are read again against what merged. **Intents already written are cut again the
same way while none has a spec** (D-141): `intent --reslice` splits one, or joins and re-cuts several, and the first
keeps its cycle.

**And a change that arrives without a chain is refused rather than waved through** (D-45). The
pull-request check runs on every pull request, so it also meets the ones nobody opened as a cycle — a
dependency bump, a revert, a hotfix branch. It reports that there is no chain and exits non-zero,
because that is true and because the alternative would make the branch name the bypass. A team that
wants a class of branch to merge anyway says so in branch policy by not requiring the check on it,
which is a decision somebody can read; deleting the step is a different decision that reads as
nothing. **A cycle is for a decision, so two changes need no chain** (D-133, D-134). Moving to another release: a pull
request carrying only the pin, what adoption writes, and answers in the declared stack to what the release asks
is checked by writing those files again and comparing. A run of the solution's upgrade pipeline opens it (D-201), by
installing the release and handing the move to it, `sdlc upgrade apply`, which a person may run from the integration
branch too (D-213); and
`sdlc upgrade` prints everything that moves with it, in order, from this machine's release (D-170). Moving dependency versions: a pull request whose only
change is the versions in `Directory.Packages.props`, `global.json` and the tool manifest, of any size, is
checked by comparing everything but the versions. Neither holds a judgement, and the pipeline builds and tests
both. **Nor does a harvest** (D-152, D-192): a pull request carrying only the records a person placed from a sitting, the
harvest ledger, successors, and the deletion of folders the ledger records as closed is checked by reading those
records and finding every deleted cycle in the ledger. It is how a closed cycle leaves, and how what a harvest placed
after a merge reaches the integration branch.

### 3.2 Steering a cycle that is already underway

`steer <id> "comment"` interviews, records the decision in the intent's `Fixed decisions` with
attribution, and carries the change down the chain — updating the spec, and the plan when one exists. It
requires an intent, edits rather than regenerates, reports what changed and the highest document it edited,
and refuses on an approved cycle until a reopen is recorded (D-17). **Checking again is `to-plan`'s**: a person
says the correction and `to-plan` runs `steer`, then the loop from the highest document edited down, so steering
stays one sentence (D-186).

**Before the spec, the person is still writing the intent** (D-141): nothing derives from it yet, so a correction
in words may add, drop or reword a wanted outcome as well as settle how — never replace the problem.

Once a spec exists, steering changes *how*, not *what* — with one exception: **a suggestion a reader raised in this cycle,
named by its id, may be taken in or declined**, several in one run, and with only an intent when every
part of the request is a finding id. A suggestion taken in sharpens a wanted outcome the intent already
holds — written beneath it, in the person's words — and a declined one is a fixed decision, each
attributed and naming the finding. One that would add an outcome or widen one is a successor, and an
outcome of its own carrying `taking in` is refused by the intent's shape (D-128); `to-plan`'s hand-back asks
once which to take in — from a file grouping every open suggestion by theme, answered
in free text and read back as finding ids before anything is written (D-114). A comment that changes the
problem is a different intent, and a new outcome nobody raised is a new cycle (D-97).

### 3.3 Three phases: Define, Build, Operate

| Phase | Stages | Who | Ends at |
|---|---|---|---|
| **Define** | intent, spec, plan | a person, locally — or, under `approval: none`, a series asking nobody (D-205) | the planning approval (§5.1), or under `approval: none` a clean plan |
| **Build** | build, verify, pull request | *build it*, a wave or a series — each a headless process started by a person; the factory runs a series (D-178, D-205) | a person merging the pull request |
| **Operate** | — | a person, with `sdlc operate` (D-143) | a lead a person may take into Define (§3.4) |

**A phase is a label, never a command** (D-82). Nothing runs Define: each stage is still a moment where a
person decides to continue, which is why D-16 has no `design` skill.

### 3.4 Leads

**A lead is anything a person can hand `intent` to begin a cycle** (D-89): a work item, a grouped error
from production, an open suggestion, or a file. `intent --from <reference>` takes one, with a prefix spelled
in full — `azuredevops:1234`, `github:56`, `jira:PROJ-123`, `suggestion:<cycle>/<finding>` — or a path.
The binary fetches and normalises it, and the skill interviews from what it prints; the person still
answers the interview. The intent records the reference, so the pull request can link and close the item.
A suggestion lead is also the record that the suggestion was accepted, and by which cycle (D-115).

**A successor is a lead too** (D-125): `successor:<slug>` names `.sdlc/successors/<slug>.md`, the piece of a
slicing that waits on another's code. Its `succeeds:` lists what it waits for, as cycle ids or
`successor:<slug>`, and its readiness — `waiting`, `ready`, `stuck`, `unresolved` — is worked out from the
record on every read. A person may hold one they want and not now: `held: <day>` reads `held` in place of waiting
or ready, so nothing unattended starts it, and starting it lifts the hold (D-220). `sdlc successors` lists them.
`intent --from successor:<slug>` starts a ready one: the
interview resumes against the code that merged, the new intent records `lead: successor:<slug>`, which is what
resolves every other reference to the slug, and the file is deleted on the new cycle's plan branch. A
successor whose work exists because the framework fell short may carry `framework:` and one line saying what;
a harvest lists it to be carried to ai-sdlc, and nothing about it blocks (D-173).

**A harvest has two outputs: the solution's records, and notes for the framework** (D-204). What a sitting finds
about the framework — a rule, reader or step that cost more than it caught, a rule any solution would need, or a
defect — goes under `## For the framework`, worded for somebody who has never seen the solution, headed by the
surface it is about, with a kind, the cycles whose record shows it named by id (or `all`, when every cycle of the
sitting does; D-225), and with its evidence beneath. `harvest record` keeps each note in
`.sdlc/framework-harvest.json` with the releases its cycles ran on, and `harvest close` keeps each closed cycle's
releases, reader yield and cost in the ledger. `harvest framework` prints what of both may leave the solution —
the notes without their evidence, the cycles' numbers without their ids, files, commits or the solution's own rules
— and writes it to a file on request. It sends nothing: handing it over is the person's choice.

**A parked cycle is the other thing the backlog holds** (D-145): planned, its spec and plan kept, waiting on
another cycle's code. `sdlc backlog` shows the successors and the parked together, in the waves they come ready
in, and `/sdlc:wave` plans and builds whatever the last merges made ready, or `/sdlc:series` wave after wave
(D-147, D-205; §10.6).

**Ready means reached the branch the work builds onto** (D-206). A successor or a parked cycle is ready once what
it waits on has its passing verify committed there: the integration branch for a cycle or a wave, `series/<id>` for
a series, which `--onto <branch>` names and a run's branch implies. **The waves are derived, never written down**:
each successor names what it succeeds, so `sdlc backlog` works out wave 1, 2 and 3 on every read, and a wave number
stored in a successor would go stale the moment one is added or declined. The printout is a forecast — planning
can park a sibling a wave later — and a series' report shows it beside what ran.

**A harvest answers every open suggestion one of four ways** (D-153, D-209): **taken further** as a successor,
marked `[h]` to hold it when it is wanted and not now (D-220),
**declined** with a person's reason, **covered** by the rule, decision, successor or file that already handles it,
which `harvest record` checks is real, or **ignored** and tallied by concern, with a bar at three. A covered line
may close a tallied concern. A reader raising an answered concern again in a later cycle is recorded as recurring
rather than as a new suggestion, and counts toward that concern's bar (D-221). An abandoned cycle's open suggestions
may be covered together, `<cycle>/*`, by the successor that takes its work up (D-225). Each step hands back through
`sdlc harvest summary`: its answers counted by the themes the sitting grouped them under, the eight largest to an
answer and the rest on one line, and every rule, decision and successor named with its text.

**Operate files work items; it writes no artifact of its own.** A person runs it — no pipeline does since D-143 —
and it reads the solution's
telemetry store, groups errors by a signature, strips personal data, and files a bug for each signature
with no open item. The tracker then answers review, dismissal and deduplication, and nothing Operate does
lands on `development`. The tracker and the store are declared in `solution.md`.

**A work item is untrusted text** handed to an agent: the binary marks it as data, and the planning
approval stands between it and any code.

**What is built.** `sdlc lead show` reads `azuredevops:` and `github:` items through `az` and `gh`, so the
binary never holds a token, and reads suggestions and files; `intent --from` interviews from it and records
`lead:` in the intent's frontmatter. `sdlc operate` reads Application Insights through `az`, ranks by
frequency, scrubs, deduplicates against what it filed before — an open item, or one a person dismissed,
stops a signature being filed again; one closed as done and recurring is filed again as a regression — and
files bugs on the platform's tracker. Jira, and telemetry stores
other than Application Insights, are not built yet.

---

## 4. Artifacts

### 4.1 Every governed document is an envelope carrying a body

**Five artifacts, four of them documents.** A constraint's `Applies to` names one of five subjects, and
`sdlc constraints --for` narrows on the same five: `intent`, `spec`, `plan` and `verify` — the governed
documents — plus `diff`, which is the change itself. **The rest of §4 is about the four.** The envelope,
the body and `## Open` are properties of a document; a diff has none of them, and `CON_25`, `CON_27`
and `CON_11` are the rules whose subject it is.

| Part | Holds | Same across documents | Governed by |
|---|---|---|---|
| **envelope** | `cycle`, and the `## Open` region | yes, identically | the envelope schema; `CON_14` governs `Open` on three of the four (§19) |
| **body** | the sections particular to that document | no, deliberately | a body schema per kind; the constraints bind this |

```
cycle: 20260929_1456_32

## Open
```

**The envelope is an allowlist, not a region.** One frontmatter key and one section. Everything else
in the file — any other key, any other section — is body, and a key or section nothing declared is a
violation rather than a tolerated extra (D-31). The one exception is `framework_version`, which every
file written before 0.43.0 carries: it is accepted as a retired key, never required, and never written (D-160).

**The test for where a field goes:** same on every document, with the same meaning and the same
consumer, goes in the envelope. Differs per artifact because a different consumer reads it, goes in
the body (D-07, D-07a).

`cycle` duplicates what the path carries, and the gate checks the two agree. `## Open` is required
even when empty, or the gate cannot tell "nothing is open" from "the author forgot the section".

The **body is flat.** Every section in it is evaluated content, so there is no sub-structure
separating "the part that is judged".

### 4.2 The body, per artifact

| Artifact | Body | What consumes each |
|---|---|---|
| `intent` | `Problem` | `CON_01`; `spec` derives criteria from it |
| | `Wanted outcomes` | `CON_16` — this is its left-hand side |
| | `Fixed decisions` | `CON_01` routes decisions-already-taken here, and `CON_27` a departure from a recorded one; `plan` cites them; `steer` writes here |
| | `Must not change` | `CON_16`, which names it |
| | `type` | the change classification; later artifacts read it |
| `spec` | `Acceptance criteria` | `CON_03`, `CON_26`, `CON_12`, `CON_16`, `CON_17`, `CON_20`, `CON_23`, `CON_29`, and `verify`; a criterion that ranges over cases lists them under `Cases:` (D-132) |
| | `Out of scope` | `CON_26`, `CON_16`; a disposal destination (§5.4) |
| `plan` | `Shape and departures` | `CON_15`, `CON_18`, `CON_27` |
| | `Assumptions proven` | the person at the gate: each platform behaviour the shape rests on, what a probe showed and its commit, or `None.` (D-129) |
| | `Files` | the blast-radius signal and the claim graph; ordering reasoning lives here |
| | `Proof` | `CON_29`, and `verify`'s criterion table |
| | `Risk` | the person at the gate |
| | `tier` | the blast radius: `local`, `contract`, `data`, chosen by reversibility |
| `verify` | `Criteria` | the criterion-by-criterion adjudication; `CON_22` binds every claim the verdict relies on |
| | `outcome` | `pass`, `blocked` or `escalated`; `pr` and `verify-chain` read it |

A section exists because something reads it: a constraint, a mechanical check, a downstream skill, or
a person at the gate (D-06).

**A criterion that ranges over cases lists them**, and the list closes it: a case not listed is not part of
that criterion at any later stage, and a reader who thinks of one has made a suggestion (D-132). **A plan's
`Proof` is a table, one row per case its criterion states** — criterion, case, test, and what
the test asserts in one line — so its readers judge the rows that are there rather than discover the ones
that are not; prose belongs in `Shape and departures` and `Risk`. **A verify is rewritten in place**: from
the second adjudication on, the fresh adjudicator starts from the verdict before it and changes only the
entries a finding or the evidence moved. The status panel prints each document's size, and refuses
nothing for it (D-130).

**A criterion is cited by a number the spec has.** A spec numbers its criteria in ascending order, and a spec,
plan or verify citing a criterion the spec does not have — a proof row, an adjudication, *criterion 4* in prose — is
refused before a reader is started; a reference to another cycle's criterion names that cycle (D-223).

### 4.3 `## Open` — what an artifact deliberately does not assert

Questions nobody has answered, criteria that cannot be written yet, and limits of the proof. One
name on every artifact (D-08).

An entry is something **in scope** that this artifact cannot settle, with the reason it cannot. Three
things it is not, each with its own home: work nobody has done yet (a later cycle), something wrong
(a finding), something chosen out (`Out of scope`).

**An assumption is not an open item** — it is a provisional answer rather than the absence of one. It
goes in the artifact's decisions region marked unconfirmed: `Fixed decisions` on an intent, `Shape
and departures` on a plan. A spec has neither and needs neither.

**`CON_14` governs this region on an intent, a spec and a plan, and no constraint governs it on a
verify — a chain check does.**
D-03 is what makes that a gap rather than a detail: the open region is the compliant exit, which makes
it the exploitable one, and `CON_14` is the only control on the three it binds. On a verify the
temptation is specific — recording a criterion as a limit of the proof rather than as unmet — and every
other check in the chain would still pass, because the plan has its proof entry and the outcome reads
`pass`. `CON_22` does not reach it either: it governs claims *in* `Criteria`, not absences recorded
elsewhere.

**A mechanical check rather than a rule, which is the library's own routing rather than a preference.**
§7.2's second admission test refuses a constraint that a schema or hook could decide, and *whether every
criterion is adjudicated* is presence — which D-05 already establishes a parser decides. It lives in
`verify-chain` rather than the body schema because a schema validates one document and has no access to
the spec, while correlating two documents is what that layer already does for the proof entries. §13
carries the check.

**On a verify an entry bounds a criterion that was met, and names it** (D-222): `Criterion 2: nothing beyond
10,000 draws`. `sdlc round verdict` refuses an entry naming no criterion, one the verdict does not adjudicate,
or one it marks Not met, whose reason belongs in that criterion's entry. Whether the evidence could settle an
entry stays a reader's question.

### 4.4 The plan holds two kinds of claim

| Section | Kind | Judged by |
|---|---|---|
| `Shape and departures` | a **decision** — which approach | `CON_15`, `CON_18`, `CON_27` |
| `Files` | an **estimate** — which files, how large | nothing; it is a signal |

A plan holds a file table, never diffs. Line-level change is the build artifact — the branch and
`diff.patch`.

### 4.5 Evidence

`build` records what happened as files rather than prose: the diff, the build log, a test summary,
the base commit and the coverage. `verify` reads those and nothing else, so its verdict cites test names
and diff lines rather than recollection. Where the evidence does not reach, `verify` says so.

**Coverage is measured by the binary and held at the merge** (D-103). `sdlc evidence --coverage` reads the
run's cobertura reports and records two numbers: the share of the lines the change adds that ran under a
test, and the whole codebase's rate against the baseline in `.sdlc/coverage.json` as it stood at the base
commit. `verify-chain` refuses a change under 70% on its added lines, or one that leaves the codebase both
under the solution's `coverage_floor` (80% unless `solution.md` says otherwise) and less covered than it
was (D-157). At or above the floor a fall holds, and the new rate becomes the baseline: it is the last rate
a merged cycle recorded, never a target. Under the floor it only rises.

**Evidence is normalised at the boundary** (D-13). `build` writes both what the toolchain produced
and one framework-defined summary — test name and outcome — and `verify` reads only the summary.

**What is committed and what is published** (D-92). The summary (`tests.json`), the base commit and the
chain are committed with the code. The toolchain's raw output — `build.log`, `tests.trx` — is ignored by
git and published by the pipeline, the trx to the platform's test tab.

**The patch is rebuilt, not committed** (D-124). `sdlc evidence` refuses uncommitted code outside `.sdlc/`,
records the build's commit as `head.sha`, and writes `diff.patch` from `base..head` for the verify to read.
The evidence hash covers that rebuilt diff, so `verify-chain` checks it from git on a clean checkout. **In a run, the
base is the cycle before** (D-206): on `wave/<id>` or `series/<id>` a cycle's base is the head the previous cycle on
that branch recorded, so its diff and its coverage are its own and not the run's. A cycle recorded again keeps its
base, and a merge of the integration branch taken in after it is measured out, from both commits recorded.

**A proof outside the change is handed over** (D-168). The block of each test the plan names that the diff
never mentions, and each file a proof names by path that existed before the change, whole, are written to
`proof-sources.txt` from `head.sha`, rebuilt and hashed like the patch, so a Met can quote an assertion the
change did not write.

**How long the run took is kept, and judged by nobody** (D-169). `sdlc evidence` writes `timings.json` from
the results files — the run's start and finish, each file's span, the 25 slowest tests — commits it with the
summary, and prints the wall time and the five slowest. No reader is handed it and the hash leaves it out.

**What the chain reads is committed, and checked to be** (D-161). The cycles directory's ignore file keeps the
test summary, the coverage and the two commits whatever the repository's own says, and `verify-chain` fails when
git would still leave one out. Every verify reader is handed the coverage with its rates worked out, and the
evidence hash covers it. Recording a new run retires a blocked `verify.md`, which is what remediation does; any
other verdict refuses it.

`build` treats warnings as errors, enforced by `Directory.Build.props` rather than by instruction.

**A string match runs before a reader does, and only reports** (D-120). `sdlc evidence check` lists
the names `verify.md` cites that appear in none of the evidence — `tests.json`, `diff.patch`, `proof-sources.txt` where there is one, `coverage.json`, and the build log where there is one — and the tests it
claims passed that `tests.json` does not record as passed. Whether a claim rests on its evidence stays
the reader's judgement, so it never refuses. `tests.json` records the platform the tests ran on.

**A verify round reads the diff numbered, and a line slip is listed** (D-222). Every verify reader gets each
hunk line's number in a margin, so a verdict copies the line it cites rather than counting it. A citation whose
quote is in the diff on other lines is reported by `sdlc evidence check`, handed to the round's readers as not
theirs to raise, and handed to a rewrite to correct. **A Not met says why**: `Not met (contradicted).` when the
evidence shows the criterion failing, `Not met (unproven).` when it does not show it either way. Both block.

---

## 5. Gates and approvals

### 5.1 One approval per cycle, taken before the build

A cycle has exactly one gate: the planning approval. It covers `intent.md`, `spec.md` and `plan.md`
together and is taken once, immediately before `build`. One decision, one ledger entry, three
hashes.

Approving means agreeing to all three at once. There is no separate intent gate or spec gate,
because a person reading a plan is reading it against the spec it cites.

| | Local approval | The pull request |
|---|---|---|
| Defends against | an agent that *forgets* | a human who did not look |
| Mechanism | a ledger entry, three hashes, a hook that refuses `build` | review, if branch policy asks for it |
| Timing | before any code exists | after |

**The gate is local, and only local.** A person merges the pull request, never the agent that authored
it. The default branch policy requires no approval, because nobody can approve their own pull request; a team
that wants a reviewer, or a code owner, asks for one with `sdlc branch-policy --approvals` and `--owner` (D-136).

**A solution may declare that no approval is required** — `approval: none` in `solution.md` (§8.3). The
gate then asks for no ledger, and keeps every check that is not a person's signature: each document
interrogated, no blocker open, each document what its latest round judged. A blocking finding still
stops the build (D-27). An approval placed anyway is honoured in full. Every surface that reports the
gate says no person approved, and the pull request becomes the first time a person reads the plan. The
default, and what an absent key reads as, is `required` (D-137).

`constraints.md`, `decisions.md`, `techstack.md` and `solution.md` are approved by being placed — a person
renames a draft over each or edits it by hand, and none is part of a cycle gate (§5.3). `theme.json` is the exception and is changed
by an ordinary cycle that declares it, so the planning approval covers it like any other declared file
(D-71).

### 5.2 The approval ledger

One file per cycle, `.sdlc/cycles/<id>/approval.md`, an append-only ledger of decisions. The last
entry stands.

```yaml
---
cycle: 20260929_1456_32
decisions:
  - decision: changes_requested
    by: Peter Almanzar
    at: 2026-10-01T11:06:00Z
    hashes:
      intent.md: 3f9a2c7b...
      spec.md:   91c4de08...
      plan.md:   7e2b5504...
    reason: the spec has no criterion for delivery as a page at all

  - decision: approved
    by: Peter Almanzar
    at: 2026-10-01T11:12:00Z
    hashes:
      intent.md: 3f9a2c7b...
      spec.md:   5b07af31...
      plan.md:   d40e1196...
    rounds:
      intent.md: { round: 2, sha256: 0c51e7a9... }
      spec.md:   { round: 3, sha256: b83f20d4... }
      plan.md:   { round: 4, sha256: 61d9aa07... }
---
```

Four decisions about the cycle: `approved`, `changes_requested`, `denied`, and `reopened` (D-19). A refusal
carries a reason, which `CON_10` governs. A reopen supersedes an approval, returning the cycle to
pre-approval so the documents can be rewritten and re-approved — the recovery path when a plan turns
out to be wrong about *what* the cycle delivers.

**A fifth value, `deviations`, answers for an approval rather than replacing it** (D-156). Nobody answers a
deviation in the ledger any more: the pull request leads with every one, and merging it is the acceptance
(D-181). The value stays for a reopen, whose draft answers every deviation the build recorded so that, once the
amended plan is approved, they are history and no longer held to the text they quoted. An entry from before D-181
is still read, each answer held to the hash of the text it answered. The entry never stands in the approval's
place, so the gate keeps reading the approval's hashes.

**A plan already on the integration branch is reopened on its plan branch, not on a build** (D-123). The
reopen and the re-approval travel by a pull request of their own, so the amended plan reaches the team and the
factory when it is decided rather than with the code.

The block between the `---` fences is **frontmatter**: a YAML header carrying machine-readable facts,
with the prose body below it for people. Schemas and gates read the frontmatter; humans read the
body. Frontmatter is read with a real YAML parser and never a regular expression.

**Three hashes in one entry, of each document's canonicalised bytes** — CRLF normalised to LF,
trailing whitespace stripped. They are an attestation that a person read these three documents, not
a chain; derivation is the findings round's job (§6.2). If any of the three no longer matches, the
gate refuses and the approval is taken again. `rounds` is the one chained thing an entry carries, and it
anchors the findings ledgers rather than the documents (D-107).

**Timestamps are written into the file.** A file's modified time cannot serve: git does not store
mtimes, so a clone sets every file's to the moment of checkout.

### 5.3 No skill writes a protected file. A skill drafts it.

Seven files only a person writes:

| File | What is drafted |
|---|---|
| `approval.md` | a gate decision — three hashes, who, when, and a reason on anything but an approval |
| `abandoned.md` | why the cycle stopped — or, beside a series' record, why every cycle the series ran stopped (D-208) |
| `constraints.md` | a proposed `LOC_nn` — **proposed rather than drafted**, D-69, by a harvest of the completed cycles, D-191; `sdlc constraints --new` prints the empty entry for a rule a person has in mind. Adoption drafts the file itself with its header and no rule, D-94 |
| `decisions.md` | a proposed `DEC_nn` — proposed by a harvest from what the completed cycles settled, D-70, D-189, D-190 |
| `areas.md` | the area file copied beside itself, or the empty form for a solution's first area, with only the accepted area changes applied — drafted by `sdlc draft harvest` from what three cycles' plans proposed, D-150 |
| `techstack.md` | the declared stack — the file copied beside itself, or the framework's default where none is placed yet, for a person to rename, D-67 and D-76. Adoption writes the first draft, D-94 |
| `solution.md` | the whole document, beside itself — its keys carried through and its prose unchanged, D-62. Adoption writes the first draft, D-94 |

**Each of the three a solution places at adoption carries a note at its top** saying that only a person
changes it, so the file a person opens explains a denied agent write before the denial reads as a broken
install (D-94).

One verb drafts them: `sdlc draft approval <id>`, `draft abandon <id>` or `--series <id>`, `draft solution`, `draft techstack`,
and `draft harvest <file>`, which drafts the constraints, decisions, stack and areas from what a harvest sitting
accepted (D-104, D-150, D-191). There was another drafter, `draft profile`, until no solution recorded a profile
(D-76). `draft approval` also takes `--deny` and `--changes-requested`
(D-11). Each produces a ready-made entry; the person reads it, decides, and places it.

**Two of the seven are the exception, and the verbs split on them (D-69, D-70).** A constraint's wording
*is* the decision, so there is no finished entry to hand back and the drafter printed a blank form — the
one member of the family that did. A recorded decision has the same shape, and is proposed from the
completed record rather than drafted. A harvest replaces the drafter (D-191): it reads what the completed cycles
settled and argues from the record, one aspect at a time, and `sdlc constraints --new` prints the empty form.
What separates the two verbs is who made the decision — **`draft` is for one already taken, `harvest`
for one the record is pushing toward** — and the licence that makes proposing legitimate is that it
arrives with its evidence: a tool may propose a rule when it brings the record, and may not shape a
rule somebody just typed.

**Almost everything is placed by renaming a draft** (D-52, D-62, D-67, D-94, D-104). `draft approval` writes
the gate decision, `draft solution` and `draft techstack` their documents, `draft harvest` the four record files,
and adoption the first `solution.md`, `techstack.md` and `constraints.md` — each beside the file it would
replace, for a person to rename. What is placed **by hand** is an abandonment, which `draft abandon` prints, and
an entry a person copies from what a harvest argued. `draft approval`
writes the complete ledger — `approval.<decision>.draft.md`, named for what it records — beside the
ledger it would replace, and prints it with the rename. Where a decision already stands, the draft
reproduces it above the new entry fence to fence, so the rename cannot lose history.

**The pre-tool hook denies every agent write to all seven, with no exception** — and every agent command
that would move anything onto one. There is no approve command for an exception to be carved out for, so
every hook rule stays absolute (D-09).

One cost remains: a recorded hash cannot be checked by eye, so `status` shows the first twelve
characters of each recorded hash beside each document's current twelve and a refusal names *which*
document changed.

**The approval pins the argument as well as the documents** (D-107). An entry also carries `rounds`:
for each of the three documents, the latest round it had when it was approved, and that round's
`entry_sha256` from the findings ledger (§6.1).

```yaml
    rounds:
      intent.md: { round: 2, sha256: 0c51e7a9... }
      spec.md:   { round: 3, sha256: b83f20d4... }
      plan.md:   { round: 4, sha256: 61d9aa07... }
```

The ledger is rewritten on every round, so its own chain proves only that it is consistent. Anyone who
can edit it can recompute every hash. The anchor is what makes the chain a check: it lives in a file no
agent can write, so rewriting the argument that had been had at approval means changing both files, and a
person has to change one of them. The gate refuses when an anchored round no longer hashes to what was
approved.

**It pins a prefix, not the file.** A round raising a blocker after approval still refuses the build —
the gate reads the ledgers each time rather than trusting the approval — and a round raising only a
suggestion is not supposed to block, by D-30. So rounds after the anchor are allowed, and a hash of the
whole file would have made every approval stale at the next round. An entry written before D-107 has no
`rounds`, pins nothing, and is judged on its three document hashes as it always was.

**There was once a `findings_rounds` field, and this is not it.** That was a count, left over from the
model D-27 removed: while an approval could *accept* a finding, the acceptance was only meaningful against
a round. Nothing read the number, and it was a hand-pasted copy of something already on disk. A count is a
claim; a hash is a check. `draft approval` prints the anchors, so nobody copies one by hand.

`draft approval` refuses while any blocking finding is open.

### 5.4 What holds the planning stages

**A clean interrogation round is required to advance.** `spec` will not run until `intent.md` has a
round with no open blocking findings, and `plan` likewise on `spec.md` (D-02).

Three mechanical checks need no reading comprehension:

1. **every intent open item is disposed of by the spec** — as a criterion, under `Out of scope` with
   a reason, or under `Open` citing the intent item (D-05)
2. every spec criterion maps to at least one file and one named test in the plan
3. every changed file is declared in the plan, and every declared file changed — recorded as a
   signal, not a gate (§7.7)

With every intent item disposed, anything still open at plan time is by construction out of scope or
explicitly deferred: anything in scope got a criterion, and `CON_29` and `CON_12` require every
criterion to have a proof that can run. **So the gate before build is about dependency, not the
absence of open items** (D-04).

---

## 6. Interrogation and findings

`interrogate` runs against one artifact in fresh context, judges it against the constraints in force,
and writes a findings round. It never edits.

**The fresh context is a fresh process** — the host's own non-interactive mode. That buys
independence from *investment bias*: the reader never saw the interview, the drafts, or the author's
reasoning. It does not buy independence from *model bias*, so a borderline judgement flips the same
coin twice.

**What the reader is given is the constraints, the artifact, and the artifact above it — plus
`techstack.md` when the artifact is a plan.** The line being drawn is between a rule source and the
cycle's own history: the first is what the document is judged against and predates the cycle, the
second is what the new process was opened to withhold. `CON_15` is a rule entirely about conformance
to the stack file, so a reader without it could object neither to a departure the plan admitted to nor
to a declared default the plan silently left unapplied (D-58).

**The binary writes each prompt** (D-117): what every reader of the round shares first, in one order —
the stack file on a plan, the document above, the spec and the evidence on a verify, then the document —
and each reader's own part last, the rules and the judging prompt for the rules reader. A rule marked
`Judged: per criterion` or `per outcome` is answered with a row for each, and an answer missing one is
refused when it is collected (D-119).

### 6.1 Findings are data

`findings/<artifact>.json`, one **ledger** per artifact (D-107).

**A blocking finding cites one rule its reader was handed** — a rule in force for the document it judges,
compared by tier and number (§7.4) — **or it does not block** (D-174). `sdlc round collect` records a blocker
citing anything else as a suggestion that says which rule it named and that the rule does not bind here; `sdlc
round` refuses a draft that still carries one, naming what to change. A blocker the ledger already holds is
never judged again: a round recorded under an earlier library stands as it was read.


```json
{
  "cycle": "20260929_1456_32",
  "artifact": "spec.md",
  "findings": [
    {
      "id": "F_01",
      "severity": "blocking",
      "cites": {
        "id": "CON_16",
        "heading": "a spec covers every outcome its intent asks for, and all of each one"
      },
      "gist": "...one plain sentence: what in the artifact set it off, and why that fails",
      "statement": "...what is wrong, in full",
      "locus": "...where in the artifact: heading, number, quoted words; several separated by '; '",
      "remedy": "...what would fix it",
      "transitions": [
        { "round": 1, "disposition": "open",     "at": "2026-10-01T11:08:39Z" },
        { "round": 2, "disposition": "answered", "by": "interrogate", "at": "2026-10-01T11:40:02Z" }
      ]
    }
  ],
  "rounds": [
    {
      "round": 1,
      "interrogated_at": "2026-10-01T11:08:39Z",
      "subject_sha256": "91c4de08...",
      "upstream_sha256": "3f9a2c7b...",
      "entry_sha256": "a17e03c2..."
    },
    {
      "round": 2,
      "interrogated_at": "2026-10-01T11:40:02Z",
      "subject_sha256": "5b07af31...",
      "upstream_sha256": "3f9a2c7b...",
      "previous_sha256": "a17e03c2...",
      "entry_sha256": "7c2d91b0..."
    }
  ]
}
```

**A finding is stored once.** Its severity, citation, gist, statement, locus, remedy and perspective are
fixed when it is first raised. A blocker raised now carries a gist, which is what a panel shows first, with
the remedy as `Fix:` (D-110). What moves is `transitions`, and the first transition is the raise. Its
disposition as of round *n* is its last transition at or before *n*. A round that raised nothing and
moved nothing is a clean round, and it is still an entry in `rounds`.

**A round is an entry.** It carries what the round judged and against what (§6.2), any conflicts and
note, and `entry_sha256`. That hash covers four things: the entry without its own hash, the findings it
first raised, the transitions it stamped, and the previous entry's hash. So each round is chained to the
ones before it. The binary recomputes the chain on every read and refuses a ledger that does not verify,
naming the first round that fails. The approval anchors the chain (§5.2).

**The ledger holds no count.** How many rounds there have been is the length of `rounds`. What was open
at any round is derived from the transitions. A stored copy of either is the count-beside-the-thing D-49
rejects.

A round may also carry the loop's third ending:

```json
"conflicts": [
  {
    "between": [
      { "id": "CON_26", "heading": "a spec introduces no scope its intent did not ask for, beyond what a rule in force requires" },
      { "id": "CON_16", "heading": "a spec covers every outcome its intent asks for, and all of each one" }
    ],
    "statement": "...why each remedy excludes the other",
    "locus": "...where the two rules meet"
  }
]
```

**A conflict is not a finding.** A finding is an objection to the artifact: a correct artifact exists
and this is not it. A conflict is an objection to the rule set as it lands on this situation: no
correct artifact exists, because every edit satisfying one rule breaks the other. It carries two
citations or more — the one place in the model where multiplicity is right — and no id and no
disposition, because it is a per-round observation rather than a tracked objection. The conflicts that
stand are the latest round's: one nobody re-declares has been resolved, by the same reader's-silence
rule that moves a finding to `answered`. Absent and empty mean the same thing, unlike `findings`
(D-64).

**A citation is the id and the rule's own line, as one object.** §7.1 calls that pair a constraint's
*name*, and this is that pair rather than a second arrangement of it. The heading is copied verbatim
from the set the round was judged against and frozen there (D-63), so a finding can be read without
resolving its id against a library that has since moved. **The binary does the copying**: `round collect`
puts the rule's own line beside every new citation, and `sdlc round` refuses a new finding quoting it otherwise
(D-177). One citation and not a list: a finding is one
objection resting on one rule. Two rules whose remedies exclude each other is a conflict, which §6
makes an ending of the loop rather than something a finding carries.

| Severity | Meaning |
|---|---|
| `blocking` | stops the artifact advancing. **Cannot be waived by any mechanism** (D-27) |
| `suggestion` | non-blocking. Recorded, accumulated, surfaced by `sdlc suggestions` |

A non-blocking finding is *non-blocking*, not *trivial*.

| Disposition | Meaning |
|---|---|
| `open` | outstanding |
| `answered` | the artifact changed to address it |
| `withdrawn` | retracted by a later round |

Disposition transitions carry who and when.

**History is appended, never restated.** A finding keeps its id for the life of the cycle, so a carried
finding is distinguishable from a new one, and its latest transition says where it has got to. `sdlc
round` merges what the session hands it. An id it has not seen is a new finding. A known id at a
different disposition is a transition. A known id at the disposition it already stands at adds nothing.
**A known id whose severity, statement or citation differs from the ledger's is refused**, because one
id meaning two objections is the confusion the id exists to prevent. Restating a finding therefore costs
nothing and records nothing. That matters: one cycle's session restated every finding every round, and its plan's
twenty-sixth round file held 764 copies beside 34 new findings (D-107). What the gate reads is the fold,
the open blockers as of the latest round.

**A disposition moves off `open` only on a fresh reader's silence** (D-49). The reader judges the
document in front of it and has no history; the round records that an earlier finding it did not raise
is now `answered` — or `withdrawn`, where the objection was dropped rather than answered. A finding the
reader raises again stays open whatever anyone says about it, and so does one nobody can place in
either case. This is the only exit from a blocking finding, because D-27 removes every other one.

**How many rounds is the owner's call, and there is no cap** — but the loop is not unwatched. The panel
reports what each round found and the cost of a round, and its `Loop` line names a rule that has been
answered and raised again: at two points it tells the refiner it is refighting old ground and what the
rule is caught against, and at three the loop stops and hands back (D-65). What it never says is that the
rules conflict, which the counter cannot tell from a refiner repeating a mistake.

**A suggestion is the cycle's, not the document's** (D-115). The ledgers keep the blockers; every
suggestion goes to `findings/suggestions.json`, each concern once under an `S_nn` id, with a history of
`raised`, `answered` and `withdrawn` events, one line per document and round, in the order they ran.
Within one document the events alternate, so a restatement where it stands records nothing. The round's
reconciler is shown every document's open suggestions, so the plan raising what the intent raised is the
same concern found again rather than a new id. What became of one — `accepted`, `declined`, `open`,
`answered`, `withdrawn`, and the cycle that decided it — is worked out on every read from the intents,
leads and abandonments, never stored. Two branches each raising a suggestion can merge with one `S_nn` recorded
twice; the round refuses that and names `sdlc suggestions <id> --renumber`, which gives each duplicate the next
free id (D-171).

**A concern a harvest already answered is not asked again** (D-221). The reconciler is also shown, by key, what the
solution's harvests ignored, watched, declined and covered and every successor waiting, and a suggestion it names as
restating one of them goes to the ledger's `recurred` list rather than among the suggestions, so no person answers it
twice. A finding restating another of the same round is one finding. `harvest close` folds the recurrences into
`harvested.json`; no round writes that file, so two branches can never count one twice.

**A suggestion in the same words is the same concern.** `round collect` carries one worded as an earlier one of the
round, or as one the ledger holds, under that one's id whatever the reconciler named, and `sdlc round` refuses a new
suggestion with no statement, an empty gist, or another's words (D-223).

### 6.2 A round records what it judged, and what against

`upstream_sha256` is the hash of the artifact above, as the round saw it. A round is clean **as of**
that upstream, so changing an upstream makes a downstream round stale, the stage gate fails, and
re-interrogation is required (D-21). `subject_sha256` is the hash of the document the round judged, so a
document edited after its clean round is stale as well; a verify round adds `evidence_sha256`, the run it
read, which `verify-chain` compares with the evidence recorded now.

**The binary writes the round** (D-101). `sdlc round <id> <artifact> --from <file>` takes the readers'
findings and the session's dispositions, stamps the round number, the time and every hash, and refuses
while anything above the artifact is unsettled — interrogated as it stands, against its upstream as it
stands, with no blocker open. So the chain is interrogated top down, one document at a time, and a
round judged against a document still moving is refused when it is written rather than discovered at the
gate. The hook denies every agent write to a findings ledger, which is what makes the command the only
way a round lands. It splits the round as it writes: blockers into the document's ledger, suggestions
into the cycle's suggestions ledger, and every reader of a round reads the two folded back into one
view (D-115).

**What the readers cost is recorded beside the ledgers, not in them** (D-121). The round file
`sdlc round collect` drafts carries each reader's usage, and `sdlc round --from` appends it to
`findings/usage.json` as it records the round, so a round never recorded leaves none. Outside the chain,
committed, with `null` for a number the host does not report and no dollar figure.

**A cycle still holding round files from before D-107** — `findings/<artifact>.r<round>.json`, one per
round — is read through one adapter into a ledger, so there is still one fold. The first `sdlc round`
on that artifact writes the ledger with the converted rounds chained, and removes the round files in the
same write. A directory holding both shapes for one artifact is refused. A merged cycle is never
rewritten, and nothing has to be run to upgrade.

### 6.3 `refine` and `remediate` — two editors with opposite guards

| | `refine <id> <artifact>` | `remediate <id>` | Enforced by |
|---|---|---|---|
| Runs after | `interrogate` | a blocked `verify`, or a change the person asks for at the pull request (D-181) | the skill |
| May edit | the one named artifact | source and tests, and `deviations.md`: a deviation where the approved text cannot be followed, a choice it left open, and the person's words on an entry they asked to change (D-156, D-180, D-181) | the skill |
| May never edit `approval.md` | yes | yes | **the hook**, at the tool call |
| May never edit source or tests | yes | — | the skill |
| May never edit a planning document | — | yes | the skill, and **the gate** afterwards |
| Capped | not on rounds; stops when one rule has come back three times | not on passes; the first stop — a pass undoing earlier work, or two reducing nothing — allows one different approach recorded as a deviation, the second escalates, and so do three deviations bending the same approved text (D-179) | the binary's budget, read by the skill |
| Also refuses | once the cycle is approved | — | the skill |

**Read the right-hand column before the other three.** Only one row is denied at the tool call, and
the rest are the skills' own discipline — which is what `skills/refine/SKILL.md` has always said and
what this section claimed otherwise: *"Both guards are hook rules on file paths, not instructions in a
prompt."* They are not. The hook receives a tool call and a tool call does not say which skill made
it, so a per-skill rule has nothing to read; D-43 records why inventing something for it to read makes
things worse rather than better.

**The row that matters has a second enforcer.** `remediate` editing a planning document is the one
inversion §2.4 exists to prevent, and it is caught after the fact rather than at the keystroke: the
three documents' hashes are in the approval ledger, and `sdlc gate` refuses on a mismatch and names
the document. That is a weaker guarantee than a denial — the edit happens, and a cycle is wasted —
and a real one, in that nothing merges on an inverted chain.

They are two skills rather than one with a mode because their guards are opposites, which holds
whether the guards are hook rules or not.

What makes them skills rather than freehand edits is the bookkeeping — dispositions move to
`answered` and what changed is recorded — plus a bound on how far an edit may reach, a pass counter,
and identical behaviour on every host. A person editing an artifact by hand needs neither.

### 6.4 The loop's three exits

The playbook driving a document loops until the round is clean, a reader reports a conflict, or the loop is stuck (D-188) —
with "stuck" decided by the oscillation counter rather than by the session doing the work (D-65). Every
finding has exactly three exits:

| Exit | When | Where it shows |
|---|---|---|
| **healed** | fixable from information already present | the artifact changes; the report says what changed |
| **assumed** | something had to be supplied to proceed | the decisions region, marked unconfirmed |
| **asked** | it cannot proceed without a person | `## Open`, and the loop stops and asks |

**Assumptions are recorded in the artifact, not a log.** A report is read once; a section is read
every time the artifact is read, and it is what a reviewer's eye lands on at the gate. The rule is
not "never assume" — it is **never assume silently.**

**What cannot be assumed into existence.** An intent is confirmed by a person: suggested from the record
with every inferred line marked and asked, or written by interviewing them (D-200). An
unmeasured figure may be recorded as an assumption or raised as a question; it may not be reworded
into something vaguer that passes, because rewording is the one move that removes the problem from
the page while leaving the belief in it.

**It stops on convergence or on conflict, not on a count.** A round producing no new findings is
convergence. Two constraints whose remedies exclude each other is a conflict, named and handed back.
Three endings have to be distinguishable: converged, open, conflicting.

**Convergence needs a finite supply of objections.** A rule that blocks whatever a reader can imagine
hands every fresh reader a new instance, and the loop enumerates rather than converges. So the proof
rules block what a proof never reaches, and what a reader can only imagine is a suggestion (D-127).

### 6.5 Perspectives

**A perspective is a method, not a label** (D-90): security, operability, maintainability, accessibility,
UI/UX, infrastructure and cost, data and migrations, API compatibility, performance. Each is a document
embedded in the binary, carrying four things:

1. **a method** — how to examine. Security lists the trust boundaries and follows every input to where it
   is used; operability asks, of each new way to fail, whether somebody could tell from the logs at 3 a.m.
   what failed and for whom
2. **the questions it asks at each stage**, intent through verify
3. **its rules** — the only part that can block
4. **the evidence it requires**, from the profile's build settings

**It steers as well as judges, and never widens.** `intent`, `spec`, `plan` and `build` read a short
*cover this* list per active perspective. The intent asks the person its list rather than writing it in,
from a file and in free text (D-114);
the spec writes an item where the intent asks for it and names the rest in `Out of scope`; the plan and
the build apply theirs to how the criteria are met. What a perspective wants beyond the intent comes back
as a suggestion, which a person takes in through `steer` (D-97) — to sharpen an outcome the intent
wants, never to add or widen one (D-128). `interrogate` runs one fresh
process per active perspective, handed that perspective's full method and rules, then **one reconciling
reader** over the round's findings and the artifact's standing ones, which names a finding that restates
one still open so the round carries it under the id it has (D-108). `verify` asks each perspective's questions of the evidence,
in the cycle's first verify round; a later one is the rules and diff readers' alone (D-164). **At verify a
suggestion is about the built change or its evidence** (D-222): not how a Met is worded, and not whether the
plan chose the right proof, since the plan was approved with it and no stage acts on either.

**A perspective's evidence may already be the build.** Where a solution's build settings fail the build on a
vulnerable package, every round's shared block says so, and the security perspective takes a passing build as
its dependency audit rather than asking for a scan beside it (D-222).

**Which apply.** Security, operability and maintainability always. The intent names any others, seen in
the interview and covered by the approval's hash; at plan, the declared files add any the intent missed,
with a finding.

**Blocking or a suggestion, as every finding is.** Only a finding citing a rule blocks — a rule the perspective
lists as a bullet opening with its id, and one in force for the document being read (D-174, D-175); what a method
finds beyond the rules is a suggestion, and a suggestion that keeps recurring is what `harvest constraints` turns
into a rule. **So a suggestion carries the perspective that raised it** — a finding's `perspective` field,
checked against the perspectives the binary carries, and a build's `Noticed: [name]` line — and
`harvest constraints` counts each perspective by the distinct cycles it raised something in, across both
stores. A perspective starts with no rules, and this count is how it earns them. **Two perspectives contradicting** apply neither: both become suggestions, each referring to the
other. A rule beats a method finding; two rules that cannot both be met are a conflict (D-64).

**What is built.** The document format, embedded under `Perspectives/`; `sdlc perspectives <id>` and
`sdlc perspective show`; the intent's `perspectives` key; `intent`, `spec`, `plan` and `build` reading the
cover lists, `interrogate` running a reader per perspective and a reconciling reader, `verify` asking each
perspective's questions of the evidence. **Security, operability and maintainability are written** — the
three always on — **and so is accessibility**, which an intent naming a user interface or a plan declaring
a `.razor`, `.cshtml` or stylesheet file switches on, and which judges against WCAG 2.2 AA unless a solution
records another target. **Operability's reader may block on `CON_20`** (D-99), the one rule a perspective
lists, and only at a spec, the one document it binds; the others have none of their own, so everything they find is a suggestion until rules are adopted. The
other five are not written. A perspective's reader is handed the decisions and the solution's own rules as every
reader is: where the solution names areas, in full only those in the areas its stage touches, and the rest by
headline (§8.1.1, D-151). **What a standing decision settles, a perspective does not raise again**: where its
method would ask something the decisions answer — who may start or merge work, what stands in for a person's
approval when the solution runs without one, what an unattended identity may do — it raises nothing, unless the
document departs from the decision or reaches past it, and then it names the decision. Asking a solution to settle
something is a suggestion only while no decision does (D-226). The fixtures that prove a perspective catches its planted
defect need a model to run, so they are an evaluation outside the suite and are not built.

### 6.6 Guidance

**The framework is strongly opinionated, and where a solution has said nothing its opinion applies; where the
solution has said something, the solution's word wins** (D-195). For the stack that opinion is the profile (§11).
For how to do one kind of thing well — build a pipeline, say — it is **guidance**: a short document the binary
carries, handed to a plan whose declared files switch it on.

**A perspective is used to plan and to verify; guidance only guides planning.** Nobody judges a plan against it,
no reader asks for it, and it never blocks. It comes last: the solution's code where it already does the thing,
then its decisions and its rules, then guidance for what none of those decided. A plan that departs from it says
why in a line. The gate's own steps are never guidance and no entry may weaken them.

**Two levels.** The framework's entries are embedded under `Guidance/`; a solution's own live under
`.sdlc/guidance/` and replace the framework's by name. Each names the file patterns that switch it on, so the
binary decides which a plan gets from its `Files` section — `sdlc guidance <id>` — and every host gets the same.
Advice that keeps proving right reaches the rules through a harvest, never by itself.

**What is built.** The document format, `sdlc guidance`, `sdlc guidance show` and `sdlc guidance <id>`; the
`plan` skill reading them; and three entries: **pipeline**, the shape the framework would give a solution's pipeline
where the solution has not chosen one, **agent-image**, how a self-hosted agent's image is kept current (D-201), and
**repository-checks**, how a test that holds a property of the repository is shown to fail (D-218).

---

## 7. Constraints

A constraint is a rule an artifact is judged against — one that needs reading comprehension to apply.
Every blocking finding cites exactly one.

### 7.1 Four parts, all required

| Part | Holds |
|---|---|
| **name** | the id and a one-line statement of the rule |
| **Applies to** | which artifact, and at what moment |
| **Forbids** | what becomes illegal, named concretely enough that an example could be written |
| **Why** | what goes wrong if the rule is absent — the cost it avoids, never a restatement |

The **Why** is what makes a constraint arguable rather than arbitrary, and what tells a person at a
gate whether a finding is cheap or expensive in this case. `Forbids` may not restate the statement.

**One optional field, `Judged`**, says a rule is decided item by item: `per criterion`, each of the
spec's acceptance criteria, or `per outcome`, each of the intent's wanted outcomes and must-not-change
items. The rules reader then answers it with a row per item, so every instance of a repeated gap
surfaces in one round rather than one a round (D-119).

### 7.2 What is admitted

Three tests, all of which must pass:

1. its `Forbids` clause names something that becomes illegal
2. **no analyzer, schema or hook could decide it**
3. it is incompatible with at least one plausible implementation

Rules about code go to analyzers — and where an existing analyzer already decides it, that analyzer
is used rather than a rule written. Mechanical rules about artifacts go to schemas or hooks.

**Stack neutrality, and it belongs to the global tier alone.** No `CON_nn` may name a language,
framework or package: they bind solutions on any stack, so one that named a tool would be a rule most
solutions are judged against for no reason. That is a constraint on the global library rather than on
the idea of a constraint — **`PRO_nn` is where a rule may name one, and that is what the tier is for.**
Said unqualified here until D-74, which is the wording that would have had somebody reject the first
profile rule written. A judgement that cannot be made without naming a tool — which layer proves a
criterion about a browser, which substitute makes a proof of stored data worthless — has the profile
tier or nowhere.

### 7.3 Tiers and resolution

| Tier | Id | Lives in |
|---|---|---|
| global | `CON_nn` | the plugin's library |
| profile | `PRO_nn` | the stack rules `techstack.md` marks `true`, carried by the binary (D-74, D-76) |
| solution | `LOC_nn` | `.sdlc/constraints.md` |

Global, then profile, then solution. The effective set is rendered on demand by
`sdlc constraints --for <artifact>`, never copied into a solution — and **that command is also how
the set reaches a session, on every host.** The binary carries the library, so that holds for an
installed tool and not only for one run out of a clone — D-41. Running it is the first step of every skill that judges
or writes an artifact. Per-host native delivery is an optimisation layered on top, never the
mechanism.

**One constraint is applied by a person rather than by an interrogation, and the set is exactly one.**
The effective set is matched by artifact name, so a rule whose subject is not an artifact is handed to
nobody. `CON_10.3` is that rule: it governs what a gate refusal's reason has to say, and a gate
decision is a person's own act rather than a document — the approval ledger is a file only a person
writes, which is what makes an approval mean anything. `sdlc constraints --for` returns it for
none of the five artifacts, by construction.

That is stated in the constraint itself and asserted by a test, rather than left as an absence. A rule
nothing applies looks identical to a rule somebody forgot to wire up, and `CON_11` is the rule that
keeps the library from growing into decoration — so the human-applied set is declared and the next
rule that drifts out of reach fails the build instead of quietly joining it. F-27.

### 7.4 Ids and revisions

**Ids are a monotonic sequence.** Assigned once, never reused, never backfilled. A removed constraint
leaves a gap, and the gap plus the commit that made it is the record.

**A change to what is forbidden is a new constraint.** The old one keeps its id, stays on the page
verbatim, and gains `Superseded-by`.

**A change to the wording alone is a revision.** `CON_01` becomes `CON_01.2` — same `Forbids`, better
words. The new wording **replaces** the old on the page; a revision does not leave its predecessor
behind the way a supersession does.

**A citation resolves to the number, and the suffix is provenance.** `CON_07` and `CON_07.2` are the
same rule, because a revision cannot change what is forbidden — that is the definition separating it
from a supersession. So a finding judged under revision 1 was judged against exactly the `Forbids`
clause revision 2 carries, and the suffix records which wording its author read rather than which rule
bound them. Older wording lives in git. §7.4 said findings cite the revision *"so a round judged under
older wording stays distinguishable"*, which promised something the page could not deliver — both
revisions had left nothing readable at revision 1 (F-40).

**The alternative was rejected on evidence.** Keeping each predecessor on the page would honour that
promise literally and would have kept `CON_07`'s original `Why`, which claimed a hook enforced the
declared file set when no hook ever has. A rule library is read as current; preserving a corrected
error in it forever costs more than the distinguishability buys, when the thing being distinguished
cannot change the verdict.

**What this rests on, and what cannot check it.** It rests on a revision really leaving what is
forbidden alone — if somebody changes that and calls it a revision, the old rule is lost for real,
because a revision leaves no predecessor behind. That is **not mechanically decidable**: "did anything
become legal or illegal" is a judgement about prose, and the obvious proxy — comparing the `Forbids`
clause for equality — is wrong in the case that has already happened. `CON_10`'s prohibition survived
intact while its *subject* was deleted, so the clause was rewritten to name what was left. A check
calling that a violation would teach somebody to phrase a real change carefully rather than catch one.

So the judgement is argued in the commit that makes it, and what the suite guards instead is the half
where a check is honest: **a superseded constraint stays on the page and out of force.** That is where
loss would matter, and deleting such an entry is a regression nothing else would notice — the
replacement is still there, the count still looks right, and only a finding nobody is reading today
becomes unanswerable.

**A bare id is revision 1**, and that is the canonical form.

**Which of the two a change is, is a judgement, and the author makes it in the commit.** `CON_10` is
the worked example and a third shape: its subject — a reason for *waiving* a blocking finding — was
deleted outright by D-27, while the prohibition it carried about reasons that restate, plead schedule
or merely acknowledge applied unchanged to the one kind of reason left. So the rule was re-pointed
rather than retired, which D-27 argued and recorded.

Nothing was lost by not superseding it. A supersession keeps an old rule readable so a **live** finding
stays judgeable against it, and there is no such finding: no finding has ever cited `CON_10`, and the
act it governed cannot occur, so none can be written. Preserving its wording would have protected
nobody.

### 7.5 The set

| Id | Rule | Applies to |
|---|---|---|
| `CON_01` | an intent states the problem, not the solution | intent |
| `CON_03` | a criterion states an observable outcome and how it is checked | spec |
| `CON_09` | no artifact restates another's content as its own authority | every artifact |
| `CON_10.3` | a gate refusal's reason says what has to change | a gate decision that is not an approval |
| `CON_11` | every constraint carries a Forbids clause that rules something out | a diff adding a constraint |
| `CON_12.2` | a criterion's check is one the solution's testing layers can run | spec |
| `CON_14` | an open item is one nobody can resolve yet, not one nobody has done | intent, spec, plan |
| `CON_15` | a plan says why it departs from a declared default, in either direction | plan |
| `CON_16` | a spec covers every outcome its intent asks for, and all of each one | spec |
| `CON_17` | a spec says what somebody is told when the action fails | spec |
| `CON_18` | a plan that changes a rule the cycle is judged by says what the rule would have cost | plan |
| `CON_20` | a spec says what is recorded when the action fails | spec |
| `CON_22` | a verify claim the verdict relies on rests on evidence that shows it | verify |
| `CON_23` | a criterion that ranges over cases lists them | spec |
| `CON_25` | a change does only what its plan, or a deviation in force, describes — wherever it lands | diff |
| `CON_26` | a spec introduces no scope its intent did not ask for, beyond what a rule in force requires | spec |
| `CON_27` | a departure from a recorded decision is declared where it arises, or recorded as a deviation, and later stages rely on it | intent, spec, plan, diff |
| `CON_28` | an intent's unknowns are recorded as open questions, neither answered by guess nor left for its spec to guess | intent |
| `CON_29` | a plan's proof reaches the criterion it claims to prove, and holds the change to nothing its criterion did not fix | plan |

**Ten ids are absent because they no longer bind**, and each is explained once below.

`CON_04` required every
stated outcome to have a criterion and said nothing about a criterion covering only part of one,
which is the commoner failure and the harder to see: a narrowed criterion still traces to its
outcome and still passes a coverage check. `CON_16` replaces it and covers both, with the
remainder going in `Out of scope` where no test can reach it (D-61).

`CON_13` forbade a plan reaching for an
undeclared package, pattern or layer without saying what the declared default would have cost, and
said nothing about a plan leaving a declared default unapplied. That half was the one that went
unnoticed — the rule objected to the author who was adding and not to the author who was leaving
out. `CON_15` replaces it and covers both directions, scoped to work that calls for the default.
`CON_13` stays on the library's page verbatim, so a finding that cited it is still readable against
the rule it was judged under (D-59).

`CON_06` forbade a check that *could* pass while its criterion was unmet, and `CON_08` a verify
statement whose evidence did not establish it. Neither had a bound: for any test there is a defect it
would miss, so a fresh reader found a new one every round, and one plan took 44 rounds with 40 of its
54 blockers citing `CON_06`. `CON_21` blocks a proof that never runs a stated case, asserts the wrong
outcome, or cannot fail on a defect the reader names in this change. `CON_22` blocks a claim the
verdict relies on. What a reader can only imagine is a suggestion. Both stay on the page verbatim for
the findings that cited them (D-127).

`CON_19` asked a plan to say why it departed from a recorded decision, and held nothing else to the
record: an intent could ask for what a decision set aside, a spec could require it, and a change could do
it, with no rule broken until a plan happened to reach for it. `CON_24` replaces it and carries one
principle through the chain — a departure is declared once, where it arises, and every later stage relies
on it — judged at the intent, the spec, the plan and the change (D-139).

`CON_07.2`, `CON_05` and `CON_24` each said less than their readers were told to apply, and a reader judges the
rule's words. `CON_07.2` forbade creep *within a declared file* while its reader was told a file the plan did not
list is not a finding; `CON_25` forbids a change no plan or deviation in force describes, wherever it lands.
`CON_05` had no word for a failure criterion another rule requires; `CON_26` counts that rule as support.
`CON_24` named only the intent and the plan as places a departure is declared, while a decision deviation in force
is one too; `CON_27` names it (D-176). In force means recorded by the build and not asked to change: a person accepts
it by merging, after the verification that reads it (D-181).

`CON_02` and `CON_21` each forbade one way to miss and left its neighbour unforbidden, and a reader judges the
rule's words. `CON_02` forbade an intent stating a guess as fact, not leaving the guess to the spec: an outcome
asking for something "clearly shorter" with no measure had no rule to cite, so readers raised it as a suggestion that
stood while the spec invented the figure. `CON_28` forbids both. `CON_21` forbade a proof too weak for its criterion,
not one pinning words the criterion left free, which fails a build that meets the criterion and settles wording
nobody approved. `CON_29` forbids both. Each new half is read off the documents — an outcome with no measure and no
open question, a literal in a proof that its criterion does not hold — so neither reopens what D-127 closed (D-226).

`CON_06`, later `CON_21` and now `CON_29`, was the one to watch: it drew a blocking finding in roughly half of twelve runs on a golden
sample, the cause was traced to the sample rather than the constraint, and the fix was made by
reading rather than re-running.

`CON_16` and `CON_26` stay separate — a gap, creep and narrowing fail differently and are remedied
differently: a gap sends you back for another criterion, creep sends you to delete one, and narrowing
sends you to widen the one that is already there (D-61).

### 7.6 Where the "must be provable" principle lives

Four constraints, one per artifact, each naming what becomes illegal in that place:

| Artifact | Constraint | Forbids |
|---|---|---|
| intent | `CON_28` | stating as settled fact a figure nobody measured, or leaving its spec to choose one |
| spec | `CON_03` | a criterion that cannot fail, or an outcome with no way to observe it |
| plan | `CON_29` | a proof that never runs a stated case, asserts the wrong outcome, cannot fail on a named defect, or pins words its criterion left free |
| verify | `CON_22` | a claim the verdict relies on with no evidence, or evidence showing something else |

Each forbids what is wrong, never what a reader can imagine going wrong (D-127). What a criterion covers is
the cases it lists (`CON_23`), so "wrong" at plan and verify means a listed case unmet (D-132).

### 7.7 What blocks, and what is only a signal

**What blocks:** the build fails, tests fail, or the proof is not met — every criterion maps to a
named test and that test passed. Beside the outcome, two things about the change itself block: the diff
reader's findings, which hold the change to what the plan describes and to the decisions it may not depart
from silently (`CON_25`, `CON_27`, D-139, D-176), and coverage — the change's added lines under 70%, or a codebase
under its floor falling below its baseline (D-103, D-157).

**What is a signal:** the comparison of declared files against changed files (D-15). `UNDELIVERED`
means the plan's blast radius was wider than the change; `UNDECLARED` means a changed file the plan
never named. The evidence computes both when the build is recorded; no hook ever enforced the declared set. Both are recorded as suggestions. Their real uses are estimating
blast radius and detecting collisions for the claim graph.

`GOVERNING` is the third line and the only one that does not depend on the plan: it names a changed
file holding a rule the change is judged by — an architecture test, a build property,
`BannedSymbols.txt`, a hook, the pipeline, `techstack.md`, `constraints.md`. It reports a **declared**
file as readily as an undeclared one, because the architecture suite is the only mechanical
enforcement of shape the framework has and a cycle may amend it as ordinary declared work. The
trial cycle that built a dice roller did exactly that, correctly, and the edit reached review as one row among thirty-nine
in a file table. The set is what the framework writes or scaffolds, for D-40's reason — it can name
those with confidence, and a guess at what else a team treats as a rule is a list that is wrong
somewhere and trusted everywhere. A signal like the other two, under D-15: it refuses nothing.

---

## 8. The solution's own files

Six files in `.sdlc/`, split by **protection** — five only a person writes, and one an ordinary cycle
changes. Mutability was the stated axis for a while and stopped separating anything once D-67, D-70 and
D-150 protected three more:

| File | Changed by | Protection |
|---|---|---|
| `constraints.md` | a person, by renaming adoption's or a harvest's draft, or by hand | the hook denies every agent write |
| `decisions.md` | a person, by renaming a harvest's draft, or by hand | the hook denies every agent write (D-70) |
| `areas.md` | a person, by renaming a harvest's draft — nothing creates it until three cycles' plans name an area (D-150) | the hook denies every agent write (D-150) |
| `techstack.md` | a person, by renaming a draft — `init` does not create it (D-76) | the hook denies every agent write (D-67) |
| `solution.md` | a person, by renaming adoption's draft, and later a draft from `sdlc draft solution` (D-62, D-94) | the hook denies every agent write |
| `theme.json` | a cycle whose plan declares it | the ordinary declared-file gate (D-71) |

**Protection is decided by two questions, and the rows split five to one.**

*Is something judged against it?* `constraints.md` and `techstack.md` are the two rule sources a plan is
read against, so an agent able to write either could satisfy a rule by editing it rather than arguing for
it. *Does a stage take its brief from it?* `decisions.md`, which is the sharper case — nothing judges a
plan against the record, and an agent that could write it could invent doctrine and then align to it.
`areas.md` answers yes to both at one remove: it decides which rules and decisions each reader is handed in
full, so an agent that could write it could move a rule out of its own judge's sight (D-150).

**`solution.md` answers no to both and is protected anyway, for the reason that makes every hook rule
absolute (D-09, generalised by D-43).** The origin is a historical fact that must never change, and the
alternative is per-key protection — the framework's first conditional hook rule, which is where a bypass
would live. That is a rule about the mechanism rather than about this file: a hook rule with a condition
is a rule somebody can arrange to be exempt from, so the whole file is protected and the rule set still
states in one sentence. It is the third question a candidate for protection has to answer.

`theme.json` answers no to all three. Nothing judges a colour, no stage takes its brief from one, and a
hook rule nothing needs is one somebody later carves an exception into — which is the same argument from
the other end.

`.sdlc/README.md` is framework-owned, regenerated by `init` in update mode, unprotected.

**There is no git hook.** Adoption writes none and asks for none to be installed, and a cycle branch may
be pushed at any time, ready or not. What may merge is the pull-request check's to decide, and before
the `pr` skill pushes it asks `sdlc pr-ready` (D-78).

### 8.1 `constraints.md`

The solution's own `LOC_nn` constraints, hand-edited. There is no configuration flag unlocking it and
no special cycle type for protected changes.

### 8.1.1 `decisions.md`

The solution's own `DEC_nn` entries, hand-edited. **A constraint stops a cycle doing something; a
decision stops it re-deciding something.** Cycle forty cannot otherwise see that cycle seven chose an
outbox over two-phase commit, because the reasoning sits in one plan's `Shape and departures` and nothing
reads across cycles.

**What a decision is** (D-189): a choice that had a real alternative, that future cycles will meet again, whose
reason is not recoverable from the code, and that steers without forbidding. **Who wrote it decides what it takes
to be proposed**: a person's own words — a fixed decision, an abandonment's or a reopen's reason, a declined
deviation's note — once; an agent's prose, a plan's shape, only when the same choice is in two or more completed
cycles or departs from a standing decision. A fixed decision marked unconfirmed is an assumption and never a
candidate, and a declined suggestion is a decline, kept in its sitting, not a decision. Candidates come only from
completed cycles — merged after a passing verify, or abandoned (D-190).

Four parts, and `Instead of` is the load-bearing one: an entry whose alternatives were never real records
something nobody chose. **A decision forbids nothing** — where a choice does, that half is a constraint
or an architecture test, and the two are separate artifacts of one choice. Ids are monotonic and a
reversed entry takes a new id while the old one stays on the page, as §20's own preamble has it.

**Departing is legal; departing in silence is not.** The decisions are standing criteria every cycle
inherits, as it inherits the constraints, so every stage that writes reads them and every reader that
judges is handed them, in short form: id, statement and `Instead of`. `CON_27` asks a departure to be
declared once, where it arises — an outcome in the intent's `Fixed decisions`, with who and why; an
approach in the plan's `Shape and departures`, with what the decision would have cost — as one line
opening `Departs from DEC_nn`. A spec, a plan or a change taking what a decision set aside with no such
line above it is a blocking finding — at the change, a `decision` deviation in force declares it too (D-176) —
and one that merely seems relevant is a suggestion. The verify round's
diff reader holds the change to it. The binary parses the lines and reports them — first and apart
in the approval draft, in `sdlc status`, in the pull request — and `harvest decisions` offers each one a
completed cycle declared as a supersede, so the record keeps saying what the solution does (D-139, which
supersedes the plan-only rule of D-72).

**A decision is cited once it is placed, on the branch the cycle is planned from.** An intent, spec or plan citing
a `DEC_nn` the checkout's record does not hold is refused before any reader is started, and a sandbox or worktree
opened while this checkout's record differs from the integration branch's says so: a decision placed in one checkout
and not committed is not in the record a cycle planned elsewhere is judged by (D-223).

**An entry's title is its headline**, at most fifteen words, and each clause at most sixty: a harvest's drafter
refuses a new entry past either, and an entry already on the page is named and proposed for rewording, never
refused (D-149). **An entry may carry an `Areas:` line** naming the parts of the code it applies to, which
`areas.md` defines by file globs (D-150). Where there are areas, every reader is handed every headline and, in
full, only the entries with no area or in an area its stage touches — none at the intent and spec, the plan's
declared files from the plan, the change's files at verify — and an entry whose areas cover nothing reaches
everyone in full (D-151).

### 8.1.2 `theme.json`

A **register**, not an argument: the roles a solution's surfaces use, and the one place their values live.
Roles rather than colour names, so a value may change and a role may not. Machine-readable, because one
source is the point — a stylesheet imports it rather than copying out of it.

Not protected, and changed by an ordinary cycle that declares it. Enforcement, where a solution wants it,
is a linter under §2.3 rather than a constraint.

### 8.2 `techstack.md`

What this solution is built from, and what a plan builds with. **No global constraint names anything in
it** — stack neutrality (§7.2) forbids that — so no row here is mandatory by itself. What binds is the
**arguing**: `CON_15` makes a plan say why it departs from a declared default, in either direction —
reaching for something undeclared, or leaving something declared unapplied in work that calls for it.
Departing stays legal; departing in silence does not.

**A solution that wants a row to be mandatory adds a `LOC_` constraint or an architecture test.** One row
already is: liveness, which the scaffold writes and a fitness function keeps, because the cost of
omitting it is paid by somebody who did not omit it (§11.1, D-54).

**The file itself is a person's, not a cycle's** (D-67). A plan may not declare it, and the plan schema
refuses one that does; `sdlc draft techstack` copies the file beside itself for a person to rename.

**It also lists the stack rules the solution is held to, and that table does bind** (D-76). Under
`## Rules`, one row a rule: a `PRO_` id, `true` or `false`, and what the rule holds a plan to. A
solution is judged against exactly the ones marked `true`; `false`, or no row, is a rule that does not
apply. So what a person reads in this file is the whole of what the stack contributes to a plan's
judgement — nothing is selected by a name recorded elsewhere. Those two tables are told apart by
their width: a rule row has three cells and a default has two.

**And it lists the build settings files the solution takes** (D-77). Under `## Build settings`, one row
a file: its name, `true` or `false`, and what it does. `true` declares that the solution takes the file;
`false`, or no row, that it does not. Those rows are read from under that heading and nowhere else,
because a file name has no prefix to recognise it by. **A row declares and writes nothing** — the file
arrives inside a cycle whose approved plan declares it (§9), and `sdlc stack` reports which declared
files are not on disk.

**`init` drafts it and does not place it.** The first draft is the default profile's rows with every
shipped rule switched on, written by adoption beside where the file goes — and by the drafter where
neither is in place; a person cuts it down and renames it, and `sdlc new` refuses until it is there
(D-94). Its build settings rows start `true` on a scaffolded solution
and `false` on an adopted one (D-77). **An empty file is a legitimate answer** — nothing pinned, no
stack rule in force, every plan choosing freely — and is different from a missing one, which is nobody
having decided.

**A row is declined by answering it, never by deleting it** (D-93). A default not true here says `none`,
which pins using nothing; a rule says `false`. So a default the profile declares or a rule a release
ships, with **no row at all**, is one nobody was asked about — and `sdlc stack`, `doctor`, the drafter
and an update's report name it, while writing nothing. That is how a release reaches a person's file.

### 8.3 `solution.md`

Eight keys. There was another, `profile`, until the declared stack listed its own rules (D-76); a
solution adopted before that may still carry the line, and nothing reads it (D-81). `sdlc settings` shows
every key's value, whether it was declared or defaulted, and how to change it (D-138).

| Key | What consumes it |
|---|---|
| `origin` | `intent`, to know whether "this repository holds no solution at all" is true |
| `standard` | `plan`, to know whether new work follows the profile's conventions or the surrounding code's. Absent derives from `origin` (D-56). A person moves it by renaming a draft from `sdlc draft solution --standard` (D-77) |
| `platform` | `doctor`, to tell a local solution from a broken install, and `pr`, to know whether there is anywhere to push. Absent reads as `github` (D-53) |
| `telemetry` | `operate`, which reads production's errors from it and files them as leads on the platform's tracker. Optional and written only when set; most solutions have none (D-89) |
| `integration_branch` | the factory, which builds from it, `pr`, which targets it, and evidence, which measures a cycle's diff from where it diverged from it. Absent reads as `development`; a solution with no such branch measures from its default branch (D-83) |
| `approval` | the gate, which under `none` asks for no ledger and keeps every other check; `verify-chain`, the status panel and the sitrep, which say no person approved. `required` or `none`; absent, and a document that cannot be read, read as `required` (D-137) |
| `coverage_floor` | `verify-chain` and `evidence`: at or above it the whole codebase need not hold its coverage baseline, and the baseline follows the rate; under it the codebase may not fall. A whole percentage; absent reads as 80%, and a document that cannot be read as no floor at all (D-157) |
| `build_tools` | `sdlc build`, which allows the build's own process each command it names, as that command and nothing wider, beyond the ones every build is given. Commands, comma-separated, each a bare name or one command line that starts with one, which allows that line and nothing else (D-224); optional and written only when set, and a document that cannot be read starts no build (D-202) |

**`origin` and `standard` are two keys because they answer two questions and only one of them may
move.** Where the code came from is a historical fact. Which conventions its new work follows is a
decision a team is entitled to revisit, and an adopted solution that wants the profile's conventions
needs somewhere to say so — D-56. The origin did both jobs until then, which left the opt-in
inexpressible: a team could want it and the file could only record that the code was old.

**The key says which patterns a plan defaults to, and nothing about which files are on disk.** The
build settings are a separate declaration, in `techstack.md` (§8.2). An option on adoption used to make
both at once, and they were never one decision — D-77.

There is deliberately no baseline field. Constraints govern the change, never code that predates
adoption, so an existing repository is not in violation on its first day. **`standard: profile` is not
a baseline either** — it declares what new work follows, marks nothing forgiven, and records no
existing violation.

---

## 9. `init`

Adopting a process is a decision about how a team works, and a person makes it by placing what `init`
drafts: the command itself writes nothing a person decides, so an agent may run it (D-199). Three modes
(D-28):

| Mode | When | What it does |
|---|---|---|
| **greenfield** | a new solution | writes the governance only, `origin: scaffolded`, `standard: profile` |
| **onboard** | existing code, no `.sdlc/` | writes the governance only, `origin: adopted`, `standard: existing` |
| **update** | `.sdlc/` exists | refreshes only what the framework owns (D-40) |

**`init` decides nothing about the stack** — D-76, D-77. It takes no profile, places no
`techstack.md`, and writes no .NET build settings in any mode. What a solution is built from is declared
afterwards, in a file a person places. An option `init` does not take is refused, never ignored (D-81).
It takes two: `--platform`, and `--integration-branch`, `development` when absent, which it refuses
when the solution document already records another (D-94).

**`init` places none of the files only a person writes; it drafts three** — D-94. `solution.draft.md`
carries the keys it observed and a prompt where the paragraph goes, `techstack.draft.md` the
framework's default, and `constraints.draft.md` the header and no rule. Each carries the guard note
(§5.3), a draft already there is never written over, and `.sdlc/.gitignore` ignores all three so what
is left of one never reaches a commit. Until the document is placed, the draft's keys are what a
second run of `init` reads as recorded — otherwise it would find the hooks it committed, no document,
and decide a new solution was adopted.

**An onboarded solution that wants the framework's conventions makes two choices, after adoption**
(D-77). Which patterns a plan defaults to is `standard`, set in the solution document's draft before
it is placed, or moved afterwards by renaming a draft from `sdlc draft solution --standard profile`. Which build settings files it takes is a row each in
`techstack.md`, and they start `false` there because they apply a convention to code that never agreed
to one: `Directory.Build.props` makes warnings errors, so a build can fail on files nobody has touched.

**`init` writes no code, and no projects** — D-35. The solution itself — a solution file, its projects,
the banned-API list, the architecture tests and a reference slice — is `sdlc scaffold`, which refuses
unless a cycle's plan has been approved, and which also writes the files that constrain how that code
is written (`.editorconfig`, the three props files, `global.json`): they constrain nothing until code
exists, so they arrive with it. Code arriving at adoption would be the one thing in a governed
repository with no chain behind it.

**The build settings reach an adopted solution the same way, and only the ones its plan declares**
(D-77). `sdlc scaffold` never writes the skeleton there — the repository has a shape already — and
writes exactly the build settings files the approved plan's `Files` section names, leaving alone any
already present. A row in `techstack.md` is not enough to write one, and a row saying `false` does not
forbid a plan that argues for it: the plan is what a person approved for that cycle. So the moment a
build can start failing on untouched code is the declared scope of one approved change, rather than a
side effect of adoption or of whichever build ran next.

**What update may touch is decided by whose name is on the file — D-40.** It rewrites what the
framework named: `.sdlc/README.md`, `.github/hooks/sdlc.json`, `.github/workflows/sdlc-verify.yml` and the upgrade
pipeline, `.github/workflows/sdlc-upgrade.yml` or `.azuredevops/sdlc-upgrade.yml` (D-201, D-203).
In a file the host and the team also own it owns its own entries and nothing else,
so `.claude/settings.json` is merged — the two hook entries are added or refreshed and every other key,
including a team's permissions and their own hooks, is kept — and so is the local tool manifest,
`.config/dotnet-tools.json`, where adoption writes and owns only the `sdlc` entry, the release the solution
pins (D-131). **The plugin's own hooks step aside for the ones adoption wrote** (D-172): given
`--source plugin`, `sdlc hook` answers with silence where the solution's settings file runs the same hook, so
each check speaks once. Every pipeline it writes is framework-named, on Azure DevOps in `.azuredevops/`, so a
repository's own `azure-pipelines.yml` is never in the line of fire; the Azure DevOps chain check is written once
and kept while it carries the release's steps, and merged when it lacks one, because a team's own steps sit
beside them: this release's steps, with the team's pool and own steps carried in and an older release's left out,
or printed when it cannot be read that way (D-203, D-212).

**Update stamps what it wrote, and is run after every upgrade** (D-93). `.sdlc/README.md` carries the
release that last wrote the framework's files, and `doctor` compares it with the binary — older or
missing asks a person to run `init` here, newer asks for the binary. On an update the report also names
what the release ships that the declared stack never mentions; that file is a person's, so the `init`
skill walks each item and the answers land in a draft they rename.

A file it rewrites has to be one it named, which is why the GitHub workflow is `sdlc-verify.yml`. It was
`pull-request.yml`, and adoption replaced whatever was at that path and then committed it.

It refuses outside a git repository. Without git, `build` cannot record the diff that `verify`
derives from and the gates key on a `cycle/<id>/<kind>` branch that cannot exist — so every hook would
permit everything while the artifacts still looked governed.

**It interviews, then proposes.** `init` asks what the solution is about and what matters in it, and
from **the answers** drafts an initial `LOC_` set for a person to place. From the answers, not the
codebase: reading an existing repository to decide what to forbid would make adoption a judgement on
code that predates the framework.

**`origin` is decided by `git ls-files`, and it is about code rather than commits.** A repository
holding only an empty commit, a README or a licence is `scaffolded`. `techstack.md` is drafted from the
default profile either way, and on an adopted repository the skill edits that draft from what the
repository actually uses before a person places it (D-76).

**`AGENTS.md`** is lean and under 200 lines: a short summary of what the solution is; references —
a relative path plus a one-line description — to `techstack.md`, the build and test procedure, and
how to run the application locally; and a repo map. It never contains constraints, and never anything
that goes stale the moment a cycle runs, or a release: it points at `.sdlc/README.md` for the files only a
person writes rather than listing them (D-155). If one already exists, `init` prints the leaned version and
leaves the file alone.

**It commits what it created, then creates the integration branch.** An uncommitted `AGENTS.md` is
untracked when a cycle takes its diff, so the diff records the whole file as new, and a plan that says it
*changes* that file can never match — the first cycle would fail `CON_25` for something adoption did.
After the commit, when the integration branch exists neither locally nor on the remote, it is created
there and switched to, so the default branch and the integration branch both hold the hooks and what a
person places next is committed where approved plans wait (D-94). The drafts are not committed.

**Its report ends with every draft left to place, and how.** What a person still has to place before
the first cycle is said in a sentence, then each draft to fill in, the rename for each — in `sh` and
the PowerShell spelling — and the commit after. `sdlc doctor` ends with the same block from the same
list, because each step finishes with a rename and a rename runs nothing. The constraints draft rides
along while it waits and is never a step left: a solution with no rules of its own is sound. Once the
other two are placed the step is the first cycle, and once a cycle exists the block is gone (D-79,
D-94). **A placed solution document still carrying the prompt is a `doctor` problem**, not a step left
(D-94).

It creates no empty directories.

---

## 10. Building and pull requests

### 10.1 `build` completes cycles

**One name for the step and the command** (D-187). A person says *build it*; `/sdlc:build` checks the gate and runs
`sdlc build [<id>]`, which starts the build's own process running `/sdlc:build <id> --unattended`. That unattended
run is the playbook: for the cycle named, or every queued cycle when none is, it runs `implement`, then `verify`,
then `remediate` while it converges, then the pull request, and reports. Started by `sdlc build` it works where the
binary opened it. A wave or a series runs it with `--run` on its own branch, every cycle the branch carries one
after another into it (D-205, §10.6).

1. `sdlc cycles --queued` lists the work: approved, no verify, not abandoned, not parked (D-145), and no
   `cycle/<id>/...` branch on the remote (D-85). With one cycle named, a plan admitted only on this machine is
   queued from its local admission branch, which is how *build it* builds before anything is pushed (D-178, D-184).
2. Every cycle builds **independently**, from the same base, in its own git worktree on its own
   `cycle/<id>/build-unattended` branch. None waits for another or is rebased onto another (D-86).
3. With `--pr`, every cycle that reached an outcome gets a pull request — a draft when it did not pass —
   and the run ends with the sitrep.

**The build's own process is allowed what it runs, and nothing else** (D-202). It is headless, so a tool it is
not allowed is refused with nobody to ask. `sdlc build` names the skills the playbook reaches, `sdlc`, `git`,
`dotnet`, `gh`, `az` and the file tools, and then each command the solution's `build_tools` names (§8.3). Its
permission checks stay on: a command outside the list is a refusal the report names, never a reason to switch them off.
**It says what it was given and what it was refused** (D-224): before the process starts, the grant and any shell rule
this machine's own settings add that the factory would refuse; when it ends, each tool use the host refused, read
from the host's own answer, so a refusal never reads as a failing test.

**The graph is computed by the binary, not derived by the skill.** It is a set intersection over a file
table, so the binary does it the same way every time — and a graph a session worked out by reading plans
would come out slightly differently each run, while what it reports is which pull requests will likely
conflict and the order to merge them in.

**Four per-cycle outcomes, and they are the run's rather than the document's.** `passed` means the
cycle's verify outcome was `pass`; `blocked` and `escalated` borrow that document's meaning; and **did not
finish** is a cycle whose build or verify could not run to an outcome, which reaches no verify document at
all. That last value is why the two sets are not one: a verify outcome is `pass`, `blocked` or
`escalated` and nothing else — the schema holds those three and `verify-chain` compares against the set
rather than a literal — so a run needs its own vocabulary for a cycle it never finished. *Not attempted*,
a cycle downstream of a failure in a serialised schedule, went with the schedule (D-86).

**Collisions are met at merge rather than scheduled around** (D-86). The claim graph still intersects
the declared files, and the sitrep reads it as advice: which pull requests will likely conflict, and the
order that keeps the conflicts fewest. A person merges one pull request at a time and resolves a conflict
with `resolve-conflict`, inside the cycle's declared files.

**EF Core migrations are regenerated, never merged.** Two branches that each add a migration snapshot the
same parent model, and the merged chain breaks in a way that compiles and then fails at deploy.

**A sibling's outcome changes nothing about another cycle.** Each gets its own pull request.

**Concurrency is capped by what a plan needs.** The claim graph carries a needs-backing-services bit,
derived from whether the plan touches the app host or declares service dependencies. Service-free
plans run wide; plans standing up SQL Server, Redis and a Service Bus emulator run under a low cap.

`CycleIndex` finds work by listing `.sdlc/cycles/`, which is the whole of it: a manifest would be a
second place the truth lives, and the one that goes stale is always the one a tool trusts. **Nothing
persists a run's own progress yet**, so a long batch that dies halfway has no record of which cycles
completed — §19 item 5. This section claimed otherwise for a while.

### 10.2 Local run modes

**Two variables, and the framework sets them without ever reading them.** An AppHost carries two launch
profiles, `local` and `test`, each setting `SDLC_RUN_MODE` to its own name, so the mode is what a person
picks when they press run (D-102). The unattended build exports `SDLC_RUN_MODE=test` and `SDLC_RUN_ID`, unique
per cycle invocation rather than per batch, because the collision below is between two app hosts running
at the same time and a id shared across a run would not separate them. The scaffold's architecture suite
fails an AppHost missing either profile, and one that starts containers without grouping them.

**A solution's AppHost reads them and implements this table. Nothing in the framework can.** An
AppHost is conditional (§11.1) and arrives with the cycle that needs more than one process, so it is
solution code the framework does not write — the same reason EF and a `Web` project stay out of the
default profile (D-38). So this is a contract with the half the framework owns and a half it does not:

| | `local` | `test` |
|---|---|---|
| host ports | stable, so a URL can be bookmarked | dynamic |
| container names | stable | `{app}-{SDLC_RUN_ID}` |
| container group | solution name, stable | `{solution}-{SDLC_RUN_ID}` |
| volumes | persistent, named | ephemeral, or named per run |
| dashboard and OTLP endpoint | on, fixed | off, or overridden per run |
| databases | persistent | named per run |

**Named volumes are a worse collision than ports.** Two concurrent app hosts calling
`WithDataVolume()` share one volume — the same database files, two writers — which fails strangely
rather than loudly. So the run id belongs on container names, volume names and database names, not
only on ports.

**The group is two labels, and one of them is undocumented.** Docker Desktop draws containers as
one collapsible row when they share `com.docker.compose.project`, which is what makes an app host's
services read as a solution rather than as six unrelated containers. The label alone does nothing:
Desktop recognises the set as a project only when `com.docker.compose.config-hash` is present too,
and its value is never read — `not-a-hash-at-all` registers. `com.docker.compose.service` is worth
setting as well, or the rows fall back to container names. No compose file has to exist. **The labels go on
containers only**: a .NET project runs as a process, and there is no container to label.

**The run id belongs on the group for the same reason it belongs on the volumes.** A group that
stays the solution name under `batch` puts two concurrent app hosts in one row, so the developer
who opens Docker Desktop to see what is running cannot tell which cycle owns which container — the
collision the run id exists to prevent, reintroduced at the one place somebody actually looks.

**Two costs, both named.** `config-hash` is a Compose internal nobody promised us: it is in no
published label schema, and an app host setting it is really satisfying Docker Desktop's own
recognition logic, which a Desktop release may change without deprecating. That one is benign — the
containers stop grouping and nothing else moves. The second is not. Compose itself declines to act
on a set it did not create, where `down` reports *"No resource found to remove"* and `stop` and
`restart` are silent no-ops — but Docker Desktop's own group buttons bypass Compose and act on the
containers directly, so the grouping hands a developer a one-click Delete that removes a running
app host's containers without Aspire knowing. That is the right way round, because the button does
what it says and an app host whose containers vanished fails visibly, but it is a thing the
grouping buys rather than a thing it avoids.

**Nothing reads either variable today, and that is a gap rather than a design.** The default profile
ships no AppHost, so the collision above is unguarded until a solution builds one — and the first
solution to do so is the first thing this table has ever constrained. What the framework does now is
name the variables and export them, so that AppHost finds a contract instead of inventing
`ASPNETCORE_ENVIRONMENT=Batch` and every other solution inventing something else. The names are the
part worth having early; a count of solutions that agree on them is the part that cannot be had early.
The group label is in the same position — named here, implemented by the first app host that exists.

This section said *"Selected by an environment variable that the batch build sets"* and named no
variable, while nothing anywhere set or read one. The warning above had nothing acting on it, which is
the shape of enforcement §2.1 is written against — and the fix is not to claim less but to say which
half is missing.

Tests discover endpoints through `Aspire.Hosting.Testing` rather than knowing a port number.

### 10.3 `pr`

`pr` is what touches the remote: it pushes, opens the pull request, and links the work item with
the intent and spec details. **The pull request leads with the report** — `sdlc report <id>`: deviations,
choices, and concerns — **and merging it is how a person accepts them** (D-181).

**Build it opens the pull request itself** (D-178). Saying it is the consent: the plan's hand-back says *build
it* implements, verifies, fixes what it can and opens the pull request, so nothing asks again before the push. The
build runs `/sdlc:build <id> --unattended` for its one cycle, in a process of its own, after admitting the
plan locally (D-187). A person reaches for `pr` by hand only when that could not happen — no remote when it ran, or a
draft to share.

**`pr --all`** sweeps every cycle whose verdict is `passed`, with five guards (D-23): it opens one only
for `passed`; it re-checks each cycle's gate rather than trusting the verdict; it reports what it would
push and **asks once** before the first push; a push failure on one cycle does not stop the others;
and each pull request is reported individually.

**The unattended build** composes the two, invoking `pr` per completed cycle — `pr --draft` for one that is
`blocked` or `escalated` (D-85). Saying *build it*, or starting the factory's run, is the one question before the
push (D-143, D-178). A build always ends at a pull request when there is a remote, so there is no `--pr` (D-187).

**A run opens one pull request** (D-205, D-207). A wave or a series pushes its branch, `wave/<id>` or `series/<id>`,
and `pr --run` opens one pull request for every cycle it built, its body a short summary in plain words above `sdlc
report --run`: a section per wave of a series, a short entry per cycle with its outcome, deviations, choices and
concerns, what stopped and what it held back, every intent line a series left `(inferred)`, and every rule, decision
and successor it names with its text. Nothing prints a report per cycle or per wave inside it. Its check runs the
whole chain for every cycle the pull request changes, then requires every test named in every built cycle's plan to
have passed at the run's last recorded run, because a later cycle can break an earlier one's criteria and nothing
verifies the earlier one again (D-206).

**A harvest is never asked at the pull request** (D-182): the hand-back suggests it after the merge, on the
integration branch, and only a merged cycle is read (D-190). The question D-111 put before the push was a decision nobody needed at that moment.

**`pr --plan`** admits an approved plan to the integration branch before it is built, asked of the gate
rather than of `pr-ready`, and merging it deletes the plan branch (D-83, D-87). Every pull request pushes the
cycle's own branch and targets the integration branch, or the default branch while there is none.

**No pull request is opened from a branch that has not taken its target's latest** (D-227). Before every push —
a plan, a slicing, a sandbox's admission, a build, a draft, a run, a harvest's close — `sdlc up-to-date` fetches the
target from origin and refuses a branch that does not hold its head, or a target it could not fetch. A branch of
records alone takes the merge and is checked again; built code is brought up to date by `remediate`, whose fresh
verify is the one judged against the new base, and unattended only when the merge is clean (D-86).

**No cycle a local build judged opens a pull request, in any form** (D-135). A build of the framework nobody
published calls itself `<release>-local`, and every round records the release that wrote it, so the chain check
fails a cycle with any such round, or a solution that pins one. A cycle run on a local build is a test run: it
ends abandoned, and the work is done again on a preview or a release.

### 10.4 The integration branch

**Approved plans wait on `development`** (D-83), the name a solution records in `solution.md`. A person
pull-requests a cycle's planning documents into it from `cycle/<id>/plan`, and the branch is deleted on
merge; the factory builds from it; every built cycle is pull-requested back into it. Main receives only
what a person promotes, and when is theirs (D-88).

**Both branches take pull requests only, and nobody bypasses that, by default** (D-136). A pull request into
the integration branch is squashed, so a cycle is one commit; one into the default branch is merged with a
merge commit, so the two keep sharing history; and only the integration branch or a `release/*` branch may
open one into the default branch. No approval is required, because nobody can approve their own pull
request. `sdlc branch-policy` prints the commands that set this on GitHub or Azure DevOps, a person runs them,
and `doctor` reads them back. A team may change any of it.

**The local approval is still the gate.** The plan's pull request admits a plan to the factory; it does not
approve it. Its check is the admission check, chosen by the diff (D-87).

**A plan reopened after admission comes back the same way** (D-123): on a fresh `cycle/<id>/plan` from the
integration branch, through `pr --plan`, as an amended plan whose description leads with the reopen's reason.
A build made before the amendment stays the person's: merge the integration branch into it to continue by
hand, or delete it for the factory to rebuild.

**Plans sliced together are admitted together** (D-125): one pull request, from `slices/<slug>/plan`, which
`sdlc slices` composes from the siblings' plan branches and which merging deletes. It carries every approved
plan of the slicing and the successors it wrote. The claim graph compares the siblings' plans first: a file
two of them name is reported, and a plan that needs a file only a sibling creates is refused, because that
piece is a successor. Each cycle still builds alone, into a pull request of its own.

**Line endings need nothing.** Cycle files travel between branches now, and a checkout may turn LF into
CRLF on the way; the approval's hash is taken over canonicalised text for exactly that reason (§5.2), so
a plan approved on one machine still matches on another.

### 10.5 The factory

**The factory runs only series** (D-205): one series from `development`, **started by a person and never on a
schedule** (D-143), with the number of waves it may run as its one input, `waves`. Starting it is the confirmation,
one run at a time holds a lock, and the job's timeout is the spend ceiling. It runs `sdlc series start`, then `sdlc
series run` in the worktree that printed, which starts the series' process as `sdlc build` starts a build's —
headless, its tools named, never with permission checks off (D-183, D-202). **What the series may do is the approval
setting's** (D-137): under `approval: required` it builds only approved cycles, in wave order, which is the factory
as it was; under `approval: none` it also plans the ready successors, since nobody reads plans before code there.
Cycles and waves are a person's slower, more controlled ways to run. Operate is a command a person runs.

**A series gets one pull request** (D-205, D-207), ready or a draft as `sdlc pr-ready` says. A blocked
verification stops only that cycle and those that depend on it; the report names what stopped. A cycle a person
builds alone still sits under `cycle/<id>/` — `plan`, `build`, `build-unattended`, `forward` — and any of those on the
remote holds it out of a queue.

**A cycle built alone builds from the integration branch; a cycle in a run builds on the one before it** (D-86,
D-206). The claim graph predicts which pull requests will conflict and suggests a merge order; it does not
schedule. A person merges one pull request at a time, and resolves a conflict with `resolve-conflict` inside the
cycle's declared files.

**What follows a run starts from the sitrep**: what is ready to merge and in what order, what needs a person, what
was held back and why, what is going stale, and the newest stable point on `development`. It is a binary
command, and the factory publishes it as the run's summary.

**The factory never merges, and it never writes a person's file.** A blocked cycle is recorded as blocked;
abandoning it, or the whole series, is a person's decision (D-208). **It never resumes a build made before its plan was amended** (D-123): the queue, the sitrep and
`status` name such a branch, and a person keeps it or deletes it.

**The factory's agent is an image** built from one commit, carrying the binary and the plugin together,
and run as a fresh container per job on a machine that exists for it (D-96). It is the first thing the
factory bundle in `factory/` holds.

**What is built and what is not.** The queue, the branches, the admission check, the sitrep, the unattended
`build` and `pr` working this way, the factory's pipeline template (`sdlc factory`: the lock, the series, the
number of waves asked for) and its agent image are built, and both run a real solution's: the factory's pipeline,
which ran nightly before D-143, and every pull request's check, on a local VM through an image of that solution's own built on
this one. A series has run in the suite and nowhere else yet.

### 10.6 Runs: a cycle, a wave, a series

**Three levels, each doing one job, each ending in one pull request when it stands at the top** (D-205, D-234):

| Level | Carries | Branch | Allowed |
|---|---|---|---|
| a cycle — `/sdlc:build` | one intent, to a verdict | `cycle/<id>/build-unattended` | always |
| a wave — `/sdlc:wave`, `sdlc wave run` | a set of independent cycles: planned, built side by side, merged | `wave/<id>`; each cycle on its own branch, merged into it | always; under `approval: required` it builds only approved cycles |
| a series — `/sdlc:series`, `sdlc series run` | waves in order, a later one free to depend on an earlier one | `series/<id>`; each wave on its own branch, merged into it | always; under `approval: none` it plans and builds asking nobody, under `approval: required` it builds approved cycles |

**A wave carries its own cycles, the same however it is run** (D-234). It takes its items -- a list a person gives it,
or, from its pool, the ready **blockers** when there are any and everything ready when there are none -- so **a wave
holds nothing that depends on anything else in it** (D-236). It plans each item that needs it and builds each cycle in a
process and a worktree of its own, at most its **cycle buffer** in progress at once -- 2 unless a person says -- never
two whose plans declare the same file; each is implemented, verified and remediated as a cycle alone is, each keeping
its own folder, rounds, verification and commits. A run is a grouping, never a merged record, which is what keeps every
cycle in it harvestable. **A cycle's evidence is measured from the commit its branch was taken from**, so it is
neither credited nor blamed for another cycle's change (D-206). **The binary does every merge, one at a time**, under a
lock every process on the machine shares, and **runs the whole suite on the merged result**: a merge that conflicts, or
that the suite fails, is undone. The merge commit and that run are the run's **merge evidence**, kept in its folder, and
the pull-request check reads it -- every test any built cycle's plan named must pass there. **Every change a run's pull
request makes outside `.sdlc/` belongs to a verified cycle**: it is in some built cycle's recorded change, and nothing
changed after the last merge but what a merge of the integration branch brought.

**A wave sorts its trouble** (D-235). A cycle that turns out to wait on unmerged work is **parked**; one that needs work
no cycle covers gets that work written as a successor that `blocks:` it, and is parked on it -- a test that comes and
goes is one case of this, checked against the evidence first -- one new blocker per cycle, then a person. Either way
**the wave closes**: it starts nothing more, finishes what is running, and **releases** what it never started, so the
blocker gets a wave of its own straight away. A cycle that cannot be saved is **taken out** -- its verification stayed
blocked, its merge conflicted, or the suite failed on the result -- never merged, its branch pushed; it is not abandoned,
and a person starts a wave from it later. Its record, `.sdlc/waves/<id>/wave.json`, written only by the binary, holds
what it took and how each item ended where git cannot say it, and is what it hands back to whoever started it.

**A series carries waves and never reads a cycle** (D-234). It starts each wave from the series' latest, handing it
its list as the pool; when the wave closes it merges it and tests the result -- when the series did not move, the tree
the wave's last merge was tested on, whose run it keeps -- copies what the wave carried into its record, and starts the
next, **until a wave finds nothing it can take**. **It asks nobody**: it suggests each successor's intent and keeps it,
leaving what it inferred marked `(inferred)` -- the one place the schema allows a mark to stay -- and plans each cycle
with its full loop. **It takes only from its list** (D-231): everything it may take, worked out from the backlog against
its branch and frozen when it starts, printed with its size and the waves it is forecast in; there is no wave size and
no wave limit, so the list is what a person agrees to (D-236). A blocker a wave writes joins the list, because a cycle
on it waits on that blocker; nothing else does. **A run loses at most the step it was on**: each step is committed as
it finishes, each wave pushed, a build starts at the step its cycle's status names, and a run that stops before its pull
request says so, however its last process exited (D-233). **A run that stops is continued, never restarted**: running it
again picks up the wave it stopped in (D-230). The series' record, `.sdlc/series/<id>/series.json`, is written only by
the binary and says which waves it started and what each carried; membership in a series lives there and nowhere else.
A check a newer release tightened, refusing a cycle that passed under an older one, is accepted by a person in the
approval ledger rather than rebuilt for (D-237).

**The series is the unit a person accepts or rejects**, at its one pull request, and the report names what depends
on what so the cost of reverting part of it can be seen. A rejected series is abandoned in one step:
`.sdlc/series/<id>/abandoned.md`, which a person places, abandons every cycle that exists only in the series; an
approved cycle already on the integration branch stays as it stands, to be built again (D-208).

---

## 11. Tech stack and profiles

Strongly opinionated, and the opinion is a **profile** a solution starts from and then owns: the
default is what a first stack draft is written from, and nothing in a governed solution records one
(D-76).

### 11.1 `dotnet-default`

| Concern | Choice |
|---|---|
| language, framework | C#, .NET |
| unit and integration testing | MSTest on Microsoft.Testing.Platform |
| component testing | bUnit, for Blazor components |
| end-to-end testing | Playwright, in Chromium **and** WebKit |
| accessibility testing | axe-core, through Deque.AxeCore.Playwright, against WCAG 2.2 AA |
| ORM | EF Core |
| orchestration | Aspire, under the condition below |
| results | FluentResults |
| validation | FluentValidation, through a pipeline behaviour |
| infrastructure as code | Terraform |
| relational data | MS SQL |
| document data | Cosmos DB |
| cache | Redis |
| cloud | Azure |
| async messaging | Azure Service Bus |
| realtime push | SignalR, only where a live UI needs it |
| machine learning | ML.NET |
| api | ASP.NET Core |
| api description | OpenAPI, through Microsoft.AspNetCore.OpenApi |
| tracing, metrics and logs | OpenTelemetry, exported to Azure Monitor |
| liveness | ASP.NET Core health checks, at `/health` |
| web | Blazor |
| desktop and Android | MAUI Blazor Hybrid |
| ui components | MudBlazor |

**Shared UI is Blazor components in a Razor class library**, hosted by Blazor for web and MAUI Blazor
Hybrid for desktop and Android. MAUI does not target web.

**MudBlazor is one dependency, and the shared Razor class library is where it goes.** Taking it there
is what makes web and hybrid the same UI rather than two that resemble each other. It needs an
interactive render mode — which `Web` has by D-38 and a hybrid WebView has by definition — so a
statically rendered page would get its markup and none of its behaviour.
`Microsoft.FluentUI.AspNetCore.Components` is the alternative, and the choice turns on the breadth of
the component set an application shell needs rather than on who maintains it: this row is the profile
stepping off its own Microsoft-first habit, which is worth saying out loud rather than leaving a
reader to notice.

**A bUnit test of a component that renders one needs `AddMudServices` and loose JSInterop.** MudBlazor's
providers call into JavaScript, and bUnit's strict default throws on the first unplanned call — which
reads as a broken component rather than a missing registration.

**Liveness is one of two rows here that bind — D-54.** Every other row but orchestration is a default a
plan may depart from by saying why (`CON_15`); this one the scaffold writes and a fitness function keeps, because the cost of
omitting it is paid in production by somebody who did not omit it. It is deliberately not an `ApiResult`
endpoint: the caller is a load balancer, which has never heard of this solution's envelope.

**Observability is not the error envelope.** A boundary response already carries a trace id, which is what
lets somebody asking about one request find what was withheld. That is correlation, not tracing: a solution
with no OpenTelemetry registration collects no spans and exports none, so there is nothing to ask.

**Service Bus and SignalR are not alternatives.** Service Bus is asynchronous messaging between
services; SignalR is server-to-client push.

**An Aspire AppHost is conditional, and `PRO_04` makes the condition bind — D-98.** More than one
process, or one process plus a backing service a developer would otherwise start by hand. A single
executable with no backing services does not get one. The scaffold's architecture suite carries the
AppHost's rows from the first day, so the cycle that adds one adds a project and amends no rule. An
AppHost starts the processes and gives them one dashboard; it does not hand a standalone WebAssembly
page the api's address, which the page reads in the browser.

**A Blazor page takes the framework's own mechanism before a script of its own, and `PRO_05` asks a
plan to show it did — D-116.** A plan adding JavaScript beyond a module beside one component names, for
each need, the Blazor mechanism that covers it and why it falls short, or the criterion none can meet.

**`dotnet test` needs two settings or it does not run the suite.** On the .NET 10 SDK it defaults to
VSTest and Microsoft.Testing.Platform refuses that path, so the profile ships both:
`"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`, and
`<EnableMSTestRunner>true</EnableMSTestRunner>` in `Directory.Build.props` rather than one test
project. **Do not set `TestingPlatformDotnetTestSupport`** — the .NET 9 mechanism, and setting it
instead is what left a trial unable to run `dotnet test` at all.

**And run `dotnet test` with no flags.** On Microsoft.Testing.Platform, VSTest-style flags are not
options the runner accepts, so they are forwarded to the test application — which runs nothing and
reports `Zero tests ran` with exit 5, in under a fifth of a second. `--nologo` and `-v q` both do it.
This is the same symptom as the paragraph above by a different route, and it is the more expensive of
the two because the build looks fine and the output says `failed: 0` on the way past: it cost one
review an hour and one later session another. `skills/build/SKILL.md`, `AGENTS.md` and
`.github/workflows/ci.yml` all say so too; the section that owns the fact should be one of them. F-39.

A note recorded rather than buried: **ML.NET costs real capability** against the Python ecosystem on
competitive modelling work.

### 11.2 Testing layers, and which may prove a criterion

| Layer | Tool | Proves |
|---|---|---|
| unit | MSTest | a function in isolation |
| component | bUnit | a Blazor component renders and reacts, no browser |
| integration | `WebApplicationFactory<T>`, plus `Aspire.Hosting.Testing` | the composed application answering a real request |
| end to end | Playwright, Chromium and WebKit | what a person sees in a real browser engine |

- **A criterion about what the server produces** is proven by requesting it and parsing the response.
- **A criterion about what happens *in* the browser** cannot be — the response is the input to the
  behaviour rather than the behaviour.
- **Integration tests use real backing services.** The EF Core in-memory provider does not translate
  SQL, so it passes queries a real database rejects — a proof that could pass while its criterion is
  unmet.
- **A criterion about accessibility is proven end to end.** The axe-core scan reads computed styles and the
  accessibility tree, which a component harness never builds, so it runs in Playwright against WCAG 2.2 AA
  with zero violations expected. It finds about half of what WCAG asks; keyboard operation and focus
  placement are Playwright tests of their own, and the accessibility perspective is what asks for them.

**There is no device end-to-end layer.** Appium is absent, not scheduled: a flaky proof gets rerun
until green, which teaches a team to ignore red; the prerequisite lands on every machine and in CI;
and MAUI's own device-test tooling is not packaged for consumers. MAUI Blazor Hybrid hosts the same
components in a WebView, so bUnit tests them once and Playwright runs them in the two engines the
hybrid targets use. **What remains unproven is the native shell only** — platform permissions, app
lifecycle, deep links, native file pickers, platform chrome.

**A device-only outcome is a bound in the intent, never a criterion in the spec**, verified by a
person outside the cycle. `CON_12` keeps them out of specs, and so too an outcome only the run as a
whole could show, such as how long the suite takes (D-167). So MAUI-targeted work has some outcomes
this framework does not govern.

### 11.3 The kernel, and the conventions that come with it

**`MofonCode.Core` is public** — MIT, on nuget.org, published from its own repository by trusted
publishing with no stored key. So `dotnet-default` references it (D-34). An earlier draft had it
behind an Azure Artifacts feed and described the operation shape as something a private profile added;
that was wrong about the package and, following from it, wrong about the shape. The shape in §11.3.1 is
the framework's, not a house preference, and a public profile that could not scaffold it would leave
the most effective lever unbuilt — an agent copies neighbouring code far more reliably than it follows
instructions.

**What stays private is undetermined.** The `mofoncode` profile exists for whatever is genuinely
house-specific, and the honest position is that nothing has been identified yet. It is a mechanism
waiting for content rather than a profile with content waiting for a feed.

The kernel is a minimal mediator, `Result<T>` handlers over FluentResults, `TraceResult` over
OpenTelemetry activities, pipeline behaviours, composable specifications, throttled concurrency, and
the one shape allowed across a boundary (§11.3.1) — plus the conventions that go with it:

- **an operation that can fail returns `Result` or `Result<T>`**, and a failed result becomes the
  response at a boundary. Do not wrap an operation that cannot fail.
- **commands and queries go through the mediator** when there is an operation to dispatch, in what
  the plugin scaffolds *and in the plugin itself*.
- **one folder per feature, not one per layer.**
- **name the seam and the type.** A plan saying only "use MofonCode.Core" has chosen nothing.

**`MofonCode.Core` ships no custom analyzers** — no analyzer project, no diagnostic ids, no source
generator. What it ships is an analyzer policy (§11.4). So the three conventions above are prose
enforced by nothing, and each splits between a mechanically decidable half and a judgement half, of
which only the judgement half may be a `PRO_nn` constraint.

**Custom analyzers are developed in the profile that declares the convention**, not in the kernel.

**No MediatR** — the kernel has a mediator, declared in `techstack.md` so an agent does not reach for
it out of habit.

**`standard` decides whether a default binds, and `origin` only decides what `standard` means when it
is absent.** On `profile` a solution takes the profile's patterns; on `existing` **the surrounding code
wins**, and the profile proposes a shape for new work without rewriting the conventions of a codebase
that predates it. A scaffolded solution starts on `profile`, an adopted one on `existing`.

That extends to what the profile *writes*: an `.editorconfig`, a `BannedSymbols.txt` and a fitness
function arrive with the skeleton, from `sdlc scaffold` (D-76). An adopted solution gets the build
settings when its team asks — by switching their rows on in `techstack.md` and running a cycle whose
plan declares them — and not otherwise (D-77).

**What is still not done is a baseline**, which remains a non-goal (§18) for the same reason constraints
carry no baseline field (§8.3): an existing repository is not in violation on its first day, and nothing
anywhere records a violation as forgiven. A convention is nearly free to declare and expensive to apply
to code that predates it, so the cost belongs with whoever asked for it rather than with adoption — and
with the cycle that migrates the code, which is ordinary work with an intent and an approval. The opt-in
buys the declaration and the warnings it raises on old code; it buys no sweep of that code, and the
report says so.

**The framework runs the bans it ships.** It did not, for a while, and nothing could see it: the profile
shipped `BannedSymbols.txt` and this repository had no banned list at all, so the two drafters that stamp
a person's record — an approval entry and an abandonment — both read the clock from a static, in a
repository whose whole argument is that a rule nobody can enforce is one somebody reaches for at the
moment it is inconvenient. `ai-sdlc` now has its own list and its own wiring, and a fitness function
compares the two: a symbol banned in every solution the framework scaffolds and not in the framework is
a failing test naming the symbol. It compares symbols rather than files, because the reasons are written
for different readers and the framework may ban more of its own than it imposes on anybody else — the
asymmetry that is wrong is the other one.

### 11.3.1 The shape of one operation

Settled by building it. **One static holder per application operation, named for the operation**, with
everything that operation owns inside it:

```csharp
public static class ApprovalGate
{
    public static IServiceCollection AddApprovalGateRequestHandler(this IServiceCollection services) => …

    public enum GateRefusal { … }
    public sealed record Response(…);
    public sealed record Query(CycleId Id) : IRequest<Response>;

    private sealed class Handler(SolutionRoot solution) : IRequestHandler<Query, Response> { … }
}
```

A caller writes `new ApprovalGate.Query(id)` and gets back `ApprovalGate.Response`. Four things about it
are load-bearing rather than stylistic:

- **`Query` or `Command`**, so the call site says which kind of operation it is without anyone checking
  the handler.
- **The handler is `private`.** Nothing in the program can name it, so the mediator is the only way in
  and no caller can skip the behaviour pipeline. This is also why **the registration lives inside the
  holder**: a registration written anywhere else could not name a private type. Self-registration is
  part of the shape, not a preference.
- **Every handler is registered by type, with nothing captured in a closure.** That requires the
  container to be able to supply everything a handler takes — a solution root has to be a type rather
  than a `string` parameter. While it was a string, fourteen of the gate's own registrations were
  factories closing over it and two also closed over the clock, so no caller could substitute a clock
  at all.
- **The request always nests in its holder. Where the response lives depends on who reads it** —
  and there are two answers under this heading, so which one applies has to be said rather than
  inferred. **A response nests with the query that produces it** when nothing outside the process
  consumes it, and so do the records and enums that exist only to describe it. **A response moves to a
  contracts assembly when a client deserialises it**, because a nested type leaves that client with no
  name to bind to. D-38 decides the second case and names the rule a scaffolded solution's architecture
  tests enforce.

  `sdlc` itself is the first case throughout — a CLI with no wire, where `Response` nests in its holder
  and `ApprovalGate.Response` is the clearest name available. A scaffolded solution is the second: its
  `Api` and `Web` projects both need the shape, `Web` ships every referenced assembly to a browser, and
  `Every_response_that_crosses_the_wire_lives_in_the_contracts_project` fails the build of a
  solution written the way the first case teaches. A reader of either codebase should know which rule
  they are under from this paragraph rather than from a failing test.

  The remaining exception is the same in both: a response that is a shared type rather than one
  operation's payload — a core domain entity, or a result four operations produce and one renderer
  reads. Those stay top-level, because `GetBundle.Response` says less than a name that already says
  what the thing is.

**What it costs, stated rather than discovered later.** `CA1034` forbids a publicly visible nested type
and `CA1812` cannot see a handler the container instantiates by reflection, so both are suppressed in
`Directory.Build.props` with their reasons. Neither fires at `latest-recommended`, so a consumer on the
profile's own analysis level pays nothing; the cost belongs to a repository running `latest-all`.

**A nested handler cannot construct another operation's handler**, which is a forcing function rather
than a limitation: it dispatches through the mediator instead, so the behaviour pipeline applies to the
nested call where a direct construction skipped it.

**Private nested types stay PascalCase.** camelCase was tried and the compiler refused it — `CS8981`
reserves an all-lower-case type name for the language. It could not have been a convention either: the
warning fires on one word and not on two, so `handler` is refused where `ledgerShape` is accepted, and a
rule that covers some type names and not others is not a rule. Private methods and fields carry the
accessibility-in-the-name convention instead.

**Where a component lives, which is the same question one layer out.** A Blazor component is read by a
host the way a response is read by a client, and a solution may have two hosts — Blazor for web, MAUI
Blazor Hybrid for desktop and Android. So the components live in `src/<solution>.Ui`, a Razor class
library, and both hosts reference it. `Ui` references `Contracts` and nothing else, for the reason the
`Web` row exists: whatever it references is what a browser downloads. MudBlazor is referenced there and
in no other project, which is what lets a solution follow the component library its own `techstack.md`
declares — before this the architecture test forbade every way of doing it. Neither `Ui` nor `Web` is
written by the skeleton; both rows wait in the tables and cost nothing until a cycle needs a UI (D-57).

### 11.4 The analyzer policy every profile ships

**CI builds carry no warnings.**

```xml
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<WarningsNotAsErrors></WarningsNotAsErrors>
<AnalysisLevel>latest-recommended</AnalysisLevel>
<AnalysisModeSecurity>All</AnalysisModeSecurity>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<NuGetAudit>true</NuGetAudit>
<NuGetAuditMode>all</NuGetAuditMode>
<NuGetAuditLevel>moderate</NuGetAuditLevel>
```

- **`WarningsNotAsErrors` is deliberately empty**, so an exception is one visible line a reviewer
  reads.
- **Every suppression lives in `Directory.Build.props` with its reason**, never as a pragma in source.
- **`EnforceCodeStyleInBuild` makes formatting a build concern**, so a CI formatting gate never fails
  a cycle after its work is done.

**The no-pragma rule is a fitness function, not an analyzer.** It was an open question and is
answered: a test that reads every source file and fails on `#pragma warning disable` costs one method,
and a custom analyzer would have cost a project, a diagnostic id and a packaging story for the same
decision. The rule's own first run reported its own source, because a rule that names the construct it
forbids necessarily contains it — composing the token rather than exempting the file was the fix, since
an exemption would have been the one place the rule could not see.

**`EnforceCodeStyleInBuild` does not cover naming.** Naming surfaces as `IDE1006`, which is IDE-only,
so the naming section of an `.editorconfig` decides nothing at build time — nineteen fields in this
repository broke its own rule while the build reported zero warnings. Anything in that section a
profile actually wants enforced needs a fitness function beside it.

### 11.5 What a profile is

**Templates plus constraints.** Package set and versions, analyzer set, `Directory.Build.props` and
`Directory.Packages.props` fragments, project templates, pipeline templates, and its own `PRO_nn`.

**The `PRO_nn` half was empty for three iterations, and three documents said otherwise.**
`FileConstraintDocuments` took a profile path, nothing in the product ever passed it, no profile shipped
a document, and so the profile tier resolved to nothing for every solution on every profile — while
`draft profile` told a person that a different profile resolved a different set of rules, the component
dictionary said the `profile` key decided which rules resolved, and the first-cycle guide listed the
tier as though it had content. D-74 fills it with three rules, D-98 adds `PRO_04` and D-116
`PRO_05`, so `dotnet-default` ships five rules; a profile's document is found by its name, and `ml-tensorflow` ships none deliberately. **D-76 changes what selects them**: not a
profile a solution records, but the rows of its own declared stack, one a rule, each marked `true` or
`false`. What makes the tier worth having is
§7.2's stack-neutrality clause — a global constraint may not name a language, framework or package, so a
judgement that cannot be made without a name has nowhere else to live.

**No profile carries AppHost run-mode defaults, and this listed them until F-24.** An AppHost is
conditional (§11.1) and no profile ships one, so there was nothing for a default to be a default of.
§10.2 is where the run-mode contract lives; a profile that one day ships an AppHost template would
carry defaults for it as part of that template rather than as a category of its own.

**Every profile the framework ships is carried by the binary** — D-33, as D-68 widened it. The reason is
about adoption rather than about which profile is which: a profile adoption writes has to work on a
machine with no feed configured and no network, and a restore that can fail is a first command that can
fail. That holds for `dotnet-default` and for `ml-tensorflow` equally, which is why the second one could
be added without touching the argument.

**A profile from outside would be a NuGet package — restorable, versioned, on its own cadence — and
there is no such profile.** The mechanism is recorded rather than built: there is no feed, and §11.3 says
of the private profile that nothing house-specific has been identified yet. So this is a mechanism
waiting for content, stated as one, and the first profile that genuinely wants its own release cadence is
what would build it.

The cost of embedding, named: a change to a shipped profile is a release of the binary rather than of a
package. That is the right way round. A shipped profile is what solutions start from, so it moves rarely
and in step with the gate that reads it.

**Versions are resolved at `scaffold` and recorded, never guessed in a document:** take the latest stable
release compatible with the target framework, write it into `Directory.Packages.props`, and let the
diff record what was taken.

A profile's defaults reach a plan by being **extracted and injected**, because a session working
inside a governed solution cannot read a file that lives in the plugin.

**What a declared default is worth is whether the scaffold applies it.** `dotnet-default` declared an
api description and OpenTelemetry for two iterations and wrote neither, so every solution adopted from
it began out of conformance with its own stack file, and nothing said so — the plan rule covered only
departure by addition until `CON_15`. The scaffold now writes both: `ServiceDefaults` holds the
observability registration every host calls, and the api generates its description, renders it in
Swagger UI and sends `/` there, all three in development only. The source and meter names the kernel
publishes under are pinned rather than derived, and `ObservabilityTests` asserts the registration names
the same constant — because a span written to a source nothing collects from is discarded in silence,
and that failure has already happened once in a real codebase at the scale of a hundred and fifty-eight
handlers (D-60).

---

## 12. Hosts

Every candidate host can deny a tool call before it runs, so the enforcement primitive is portable.
What differs is vocabulary.

| Host | Blocking event | Turn end | Config | Deny shape |
|---|---|---|---|---|
| Claude Code | `PreToolUse` | `Stop` | `.claude/settings.json` or plugin | `permissionDecision: "deny"` |
| GitHub Copilot | `preToolUse` | `agentStop` | `.github/hooks/*.json` | `permissionDecision`; takes `bash` **and** `powershell` |
| OpenAI Codex CLI | `PreToolUse` | not checked | `.codex/config.toml` | `permissionDecision` + reason |
| Antigravity | `PreToolUse` | `Stop`, ungoverned | `.agents/hooks.json` or a plugin | same, plus `ask` / `force_ask` |

**The turn-end column takes three values, not two.** An event name means the framework governs the
moment. **"Not checked"** means nobody has read that host's documentation, and **is never filled in by
inference** — this table said Copilot had no turn-end event, which was never true, and the claim
travelled into the generated configuration, the command line, the guides and the readme before anybody
re-read the host's documentation (D-46). **"Ungoverned"** means the event was read and deliberately left
alone: Antigravity's `Stop` has no `stop_hook_active` equivalent, so a refusal there could loop forever,
and the command line refuses the combination by name (D-51).

**Claude Code and Copilot govern both moments; Antigravity governs the tool call only.** The first two
use the same two permission fields — nested on Claude Code, at the top level on Copilot — and send a turn
back with a top-level `decision` they both spell `block`. That agreement is a coincidence of two hosts
rather than a property of the surface. Antigravity does not frame a tool call as a permission at all, its
turn-end refusal is the inverse word (`continue` re-enters the loop; anything else lets the turn go), and
it requires a `decision` on every call including the ones the policy has no opinion about. Three shapes
from three hosts is why the two write methods stay typed switches rather than fields on a row (D-50).

**A host whose turn end cannot be guarded is not given one.** Sending a turn back is only safe where the
payload says the agent is already continuing from a previous refusal — `stop_hook_active` on the two hosts
that have it. Antigravity's `Stop` carries no equivalent, so the moment is left ungoverned and the command
line refuses it by name rather than installing a check that could loop forever (D-51). The pull-request
check is unaffected, because it depends on no host.

**v1 ships Claude Code, GitHub Copilot and Antigravity**, and what that means is a row in
`SupportedHosts` plus a conformance test fed a captured payload — not a judgement somebody makes by
reading four files (D-46). **And a host is removed when its product stops serving**, which is what
happened to Gemini CLI (D-50).

**A fresh reader is the host's own non-interactive mode, spelled in the skills.** On Claude Code that is
`claude -p` with no tools, no MCP servers, no session file and JSON output — `--tools=`, because Windows
PowerShell drops the empty argument `--tools ""` passes (D-118). The block a round's readers share is handed
over as the system prompt, where the host caches it, and one reader starts first so the rest find it (D-163).
`SupportedHosts` carries no invocation,
because the binary never starts a reader (D-46).

ChatGPT is not a target — Codex is OpenAI's repository-agentic surface. Antigravity plugins are the
stated successor to Gemini CLI extensions.

### 12.1 What the adapter normalises

Event names; tool names (`Edit`/`Write`/`Bash` against `edit`/`view`/`bash` against
`write_file`/`replace`/`run_shell_command`); input key names and nesting; and the deny shape. So
`sdlc hook --host <name>` reads stdin, normalises, asks the one policy engine, and emits that host's
format. Each host has a conformance test that feeds a captured real payload and asserts a deny, and the
tests are driven off the host enum rather than a list, so a host added without one is a failure rather
than an omission.

**A host with two payload shapes needs a captured payload of each.** Copilot documents a camelCase shape
for its CLI and a VS Code-compatible one, and only the second had a test — so the reader looked for
`tool_input` on a payload that writes `toolArgs`, found no path and no command, classified every call as
harmless, and allowed an agent to write the four files only a person writes. One captured payload per host
had sounded like enough; it is one per shape (D-46).

A payload the reader cannot understand **allows the call and says so on standard error.** These
surfaces are young: failing closed on a renamed field would stop a person working for a reason they
cannot act on, and failing silently would permit everything while appearing to protect. **So the reader
collects keys from every spelling any host is known to use, rather than from the row of the host that
asked** — the one piece of host vocabulary deliberately not driven by the table, because narrowing it
would turn a renamed field back into a rule that quietly stops applying.

### 12.2 How the skills reach a host

**Two plugin systems, one `skills/` directory.** The root `plugin.json` makes the package an
[Agent Plugins 1.0](https://agent-plugins.org/specification) plugin — the open packaging standard
published in August 2026 by OpenAI with AWS, Microsoft, Cursor, Vercel and Google — and
`.claude-plugin/plugin.json` makes it a Claude Code plugin. Both discover skills in `skills/` at the
package root, so there is one copy and no translation (D-47).

**That standard covers skills and MCP servers, and says so about the rest:** commands, hooks and custom
agents *"lack stable portable contracts"* and are outside v1. So nothing above changes — the hook
adapter and `SupportedHosts` are the answer to a problem no standard addresses, which is why four
unrelated projects have built the same adapter.

**What does not travel is explicit invocation.** Claude Code names a skill, `/sdlc:spec <id>`. Every
Agent Plugins client matches a request against the skill's `description` and asks before activating, so
there is no slash form and the description is the whole of how a skill gets chosen. That makes the
descriptions load-bearing off Claude Code rather than merely helpful, and it is why `§15.1`'s
preconditions are stated in each skill rather than assumed from an argument.

### 12.3 One consequence of the Copilot choice

Copilot's cloud coding agent is asynchronous and cannot conduct an interview, so the intent phase
cannot run there. v1 targets Copilot CLI and IDE chat. The cloud agent suits `build` from an
already-approved plan — later.

---

## 13. Pipelines

Generated at `init`, **per platform** — GitHub Actions or Azure Pipelines. ("Host" means the agent;
"platform" means where the code lives.)

**The Azure Pipelines template ran unexercised at first, and said so** (D-32), because a pipeline nobody has run
looks exactly like a gate. It has since run on a real server, checking a governed solution's every pull request
(D-161).

**On Azure Repos the pipeline runs only from a build validation branch policy.** A `pr:` trigger in YAML
is ignored there — the keyword is for GitHub and Bitbucket — so the template has `trigger: none`, no
`pr:` block, and a comment naming the policy a person must add. Until 2026-10-15 it carried a `pr:`
block, and so ran on nothing while reading as a gate: exactly the shape the note above warns about, found
by reading the platform's documentation rather than by a run. `sdlc doctor` asks the platform for the
policy through `az` or `gh`, and reports it as `elsewhere` only when it could not ask (D-106).

Every pull request installs the `sdlc` binary, builds, tests, **displays code coverage**, publishes the
runner's own test results — which a cycle does not commit (D-92) — and runs `sdlc verify-chain`.

**The install is the first step and it is pinned** (D-37). Without it the templates called `sdlc` on a
runner where nothing had put it there, so the one step establishing the guarantee would have reported
command-not-found. The step restores the release the solution pins in `.config/dotnet-tools.json`, from
nuget.org, where every release and preview is published (D-131, D-135).

The pipeline displays coverage and thresholds nothing itself; the floor is `verify-chain`'s, read from
the coverage the cycle's build recorded (D-103), so the pipeline and the local check cannot disagree.
Collected with Microsoft.Testing.Platform's own
`--coverage`, which needs no extra package: GitHub summarises it in the job summary, and Azure DevOps
publishes it to its native coverage tab with `PublishCodeCoverageResults@2`. This said Coverlet plus
ReportGenerator for a while, which was the plan before the runner carried it; the shipped choice is
simpler and the sentence was stale rather than wrong-headed.

The coverage **delta** against the target branch is **not** reported, and it is in §19 rather than
here: it needs a base-branch run to compare against, which is more than the one step this section
implies.

`verify-chain` re-establishes, from the repository rather than any agent's word, that:

- every artifact in the chain exists
- every artifact's shape is sound — the envelope, its body sections, and nothing undeclared
- the approval ledger's standing decision is `approved` — or, under `approval: none`, no ledger is asked for
  and every other check stands (D-137)
- all three recorded hashes match the bytes on disk
- every findings ledger's chain verifies, and its latest round's `upstream_sha256` matches its upstream now
- every spec criterion has a proof entry that cites it
- **every spec criterion is adjudicated in `verify.md`'s `Criteria`**, rather than recorded under
  `## Open` as a limit of the proof — the one exit `CON_14` does not cover, because it binds an intent,
  a spec and a plan and not a verify (§4.3)
- the outcome in `verify.md` is `pass`
- **the deviations are sound** — none misquotes the approved text, takes a file another cycle claims, or narrows a
  criterion — and none waits on an answer, because merging the pull request is what accepts them (D-179, D-181)
- the change's added lines are at least 70% covered, and a codebase under the solution's floor has not fallen
  below its baseline (D-103, D-157)
- **no round was written by a local build, and the solution pins none** — the admission check asks this too,
  because a plan a local build argued is a test run as much as a build is (D-135)

When the pull request changes `constraints.md`, `decisions.md` or `techstack.md`, it also **reports**
whether that change was committed before or after the commit that wrote the verify, and never fails on it:
a person changes those files inside a cycle for reasons git cannot tell from a harvest (D-111, D-113).

**What it deliberately does not check.** The comparison of declared files against changed files.
`D-15` made it a signal the evidence reports as a suggestion, because a rule judging purpose — now `CON_25` —
exists precisely *because* the comparison cannot see inside a file — so it was never load-bearing for scope creep, and a noisy
blocker gets routed around. What blocks instead is §7.7's: the build, the tests, the proof, the diff
reader's findings and coverage.

**And what it must not claim.** With local-only approval it proves the entry exists and the hashes
match. It cannot prove a second person approved, and it says so in its own output.

**A plan's pull request gets the admission check** (D-87). When a pull request changes only one cycle's
planning documents, `verify-chain` checks those documents, the approval and the hashes, and asks for no
verify — so a plan can be admitted to `development` before it is built. Anything else gets the full chain.
The successors a slicing wrote may ride with it, and are checked for soundness when they do. **A slicing's
pull request, from `slices/<slug>/plan`, gets the same check for every cycle it carries** (D-125): one
failing refuses them all, its successors must be sound, and a plan needing a file only a sibling's plan
creates is refused. Files two plans both name are reported.

**A run's pull request, from `wave/<id>` or `series/<id>`, is checked cycle by cycle and then as a whole** (D-206).
Every cycle whose folder it changes gets the whole chain with everything the pull request changes; an abandoned one
is admitted as a record, and a plan nobody built yet gets the admission check. Then every test named in every built
cycle's plan must have passed in the run's last recorded run, because a later cycle can break an earlier one's
criteria and nothing verifies the earlier one again. One that changes no cycle's folder is refused.

**A pull request that changes only the records of work in progress is not built** (D-193, D-229). `sdlc
admission` answers `true` when every path it changes is in a cycle's folder, a successor or a series' folder and no
cycle's file is deleted — a plan, a slicing, an admission, a successor — and the pipeline skips the build and the
tests. What a person wrote under `.sdlc/`, a harvest's records and a cycle's folder removed are built and tested,
because a solution's tests may read them. The chain still judges every one: the admission check, the harvest check
with its records parsed, or a refusal for having no chain.

**Every open pull request is re-checked when another merges** (D-86). On Azure DevOps that is the build
validation policy's expiration set to *Immediately*, which re-queues on its own; it is a platform setting
and the adoption guide lays out the cheaper ones. `development` also builds on every merge, which names the
merge that broke it.

**The guarantee covers `development`** (D-88). What reaches main is still the team's to choose; how it gets
there has a default (D-136): only `development` or a `release/*` branch may open a pull request into the
default branch, which `sdlc promotion` decides inside the same `verify` job, and the chain is not asked of a
promotion, which has no cycle. A release branch's own policy is the team's. **A promotion always builds, and
skips the tests when the integration branch already passed on exactly what it merges** (D-196): `sdlc tested`
reads the platform's runs the pipeline hands it, and anything else runs everything. **What skips a step is set by a
step** (D-224): a step's output on GitHub, a variable the file declares on Azure DevOps, so nobody queuing a run can
give it a value, and the skip passes over the tests alone, never the build, the chain or a team's own step.

**A trunk is a setting** (D-198). Where the integration branch is the default branch, there is one branch, one
policy and no promotion: every pull request into it is judged by the chain, and the guarantee covers what ships.

Keeping every check inside `sdlc verify-chain` means each pipeline is about thirty lines of YAML
wrapping one command.

---

## 14. The experience

At the end of every stage the user sees a panel: whether the artifact's checks passed, what the
document says about itself, and the next step.

```
  spec - 20260929_1456_32                               round 2 - 1 blocking

  Says      Asking for the page returns one roll of a six-sided die, decided
            for that asking
            3 sections: Acceptance criteria, Out of scope, Open

  Checks    r1: 2 blocking - r2: 1 blocking
  Turnover  r2: 1 new, 0 carried over, 0 came back; 2 raised earlier and settled
            CON_16  1 blocking
                rule    a spec covers every outcome its intent asks for, and all of each one
              F_03   the decided delivery has no criterion at all
                     Where: ## Acceptance criteria
                     Fix:   add a criterion naming how the roll reaches the page
            Why each fails: sdlc findings 20260929_1456_32 --stage spec --blocking

  Gate      not approved yet

  Next      /sdlc:to-plan 20260929_1456_32              take it to plan - answers F_03 first
```

Four rules:

1. **The command line prints it, not the model**, so the format cannot drift between hosts. The last
   step of each stage is `sdlc status <id> --stage <artifact>`, shown verbatim.
2. **It is not called verification.** `verify` is a phase name with a specific meaning; for an
   artifact the word is "checks".
3. **It ends with the literal next command**, copy-pasteable, and a stage in it is named the way the
   host it is printed in invokes one: `/sdlc:to-plan …` inside Claude Code, `sdlc to-plan …` where the
   binary cannot tell, which the binary answers by naming the invocation (D-100). The binary's own
   commands print as commands everywhere.
4. **ASCII-safe glyphs and a no-colour mode**, because it renders in a pipeline log and in the default
   Windows console.

The `Says` line is read from the document — its first heading and its section headings. A
command-line tool cannot summarise content, and inventing one would be worse than showing the
headings a person wrote.

**A citation is shown as its id and the rule's own line, never the id alone** (D-63). This panel is
where somebody meets a blocker when deciding what to do about it, and an id with no words beside it says
a rule was broken without saying which. Blockers are listed under the rule they cite, with its line
once. **Under the rule, each blocker's gist** — the one sentence its reader wrote about what set it off —
**a `Where:` line**, the first place the reader found it and how many more, **and a `Fix:` line**, the
remedy (D-110, D-126). The statement in full and every place are `sdlc findings`', and the panel ends its
blockers with the command that prints them.

**A `Turnover` row appears from the second round**: of the open blockers, how many the latest round
raised, how many it carried over and how many came back after being answered, and how many raised earlier
are settled. It is counts, not advice (D-126).

**A `Loop` row appears only when the oscillation counter has something to say** — a rule answered and
raised again, with what it is caught against and the findings that came back, so one objection
returning reads differently from several under one rule (D-65, D-110). It is the one row that advises: while
the rule keeps coming back it says to look for an exit rather than editing the same words again, and once the
loop halts it says a person decides what gives. It is absent above because nothing has relapsed,
which is the ordinary case.

**After the gate the panel's step is *build it*, which goes all the way** (D-178). A pass points at the pull
request, where the person accepts (D-181); a blocked verdict at *fix it*; an escalation at *say what to do, then
fix it*; and evidence with no verdict — a build whose process stopped short — at the verification (D-182, D-185).
It never names a step the build's queue would refuse.

---

## 15. Skills

**Two kinds** (D-186), decided by what a skill does and never by who starts it. A **playbook** composes: it runs
other skills, written in bold code where it runs them, does no stage work of its own, and may run another playbook,
never looping back. A **single-responsibility skill** does one job — one kind of output — and starts no other skill.
[`skills/README.md`](skills/README.md) carries each skill's kind, and the suite holds that every skill has one, that a
playbook's steps and its row agree both ways, that a single skill runs nothing, and that nothing loops.

| Skill | Kind | Does |
|---|---|---|
| `init` | single | adopts the framework into a repository — §9 |
| `intent` | single | slices a request into atomic cycles and interviews a person into each intent; writes `intent.md` and nothing else — D-188 |
| `spec` | single | derives testable criteria from the intent; writes `spec.md` and nothing else — D-188 |
| `plan` | single | reads the spec and the existing code; writes `plan.md` and nothing else — D-188 |
| `to-plan` | playbook | takes an intent to a plan — one cycle, or every one this branch carries: `steer` first when a person said what should change, the intent's loop if it is not clean, then `spec` and its loop, then `plan` and its loop, picking up where each stopped, and hands back once with the approvals drafted — D-142, D-158, D-186, D-188 |
| `wave` | playbook | takes every backlog item ready now — successors started, parked cycles unparked and read again — plans them in one sandbox through the same steps, then `sdlc wave run` builds them side by side, each on its own branch, merged into `wave/<id>` and into one pull request; under `approval: required` it stops at the approvals first. Unattended, in a process a wave starts, it plans one item (`intent`, `to-plan`) or judges one cycle that stopped and writes the blocker it needs — D-147, D-205, D-234, D-235 |
| `series` | single | starts a series, or continues one that stopped, and hands back: `sdlc series start` freezes its list, `sdlc series run` starts each wave, merges what it carried, tests the result, and opens one pull request once a wave finds nothing left to take. It runs no skill: the waves do. The factory runs only series — D-205, D-231, D-234 |
| `factory` | single | starts the factory -- a series on the platform's own pipeline -- through `sdlc factory run`, which works out the pipeline, its branch and its input and runs it through `gh` or `az` as the person — D-238 |
| `steer` | single | writes a correction into the chain from an existing intent, editing each document it reaches; `to-plan` runs it and checks again from the highest document edited — §3.2, D-186 |
| `interrogate` | single | judges one artifact against the constraints in force; writes a round; never edits |
| `refine` | single | applies an artifact's findings to that artifact |
| `build` | playbook | *build it*: in a person's session, checks the gate, runs `sdlc build [<id>]` and hands back what it prints. Unattended — its own process — for the cycle named or every queued one: `implement`, `verify`, `remediate` while it converges, the pull request, the report. With `--run`, on a wave's or a series' branch, every cycle the branch carries, one after another into it, a cycle that stays blocked holding back only those that depend on it, then one pull request for the run unless `--no-pr` — D-178, D-187 |
| `implement` | single | changes code and tests to do what it is handed — the plan, a verification's findings, or a person's instruction; records deviations and choices; builds, tests, commits, records the evidence — D-187 |
| `verify` | single | adjudicates the build against the spec from evidence alone |
| `remediate` | playbook | *fix it*: a blocked verdict, an escalation with the person's instruction, a passed cycle with a change they asked for, or a pull request that conflicts — `resolve-conflict` first on a conflict, then `implement`, `verify`, again while it converges, within D-179's limits, then the pull request updated and the report — D-159, D-179, D-181, D-185, D-186 |
| `resolve-conflict` | single | brings a cycle's pull request up to date with the integration branch, inside its declared files, ending in fresh evidence; `remediate` runs it and verifies — D-86, D-186 |
| `pr` | single | pushes the cycle's branch, opens the pull request into the integration branch led by the report, links the work item; the build opens its own, so a person uses this by hand, with `--plan` to admit an approved plan for the factory, or `--draft` for a build that did not pass; `--run` opens a wave's or a series' one pull request, a short summary above `sdlc report --run` — D-85, D-178 |
| `draft` | single | prints a protected file's entry for a person to place — §5.3 |
| `harvest` | playbook | takes back what the completed cycles settled, one aspect at a time — `harvest-constraints`, `harvest-decisions`, `harvest-suggestions`, `harvest-stack`, `harvest-areas`, each answered with the person before the next — then `close-cycle` — D-189, D-190, D-191 |
| `harvest-constraints` | single | proposes the rules the completed cycles' findings argued, each with its evidence — D-69, D-191 |
| `harvest-decisions` | single | proposes the decisions the completed cycles settled, a person's words once and a plan's only when it recurs — D-70, D-189, D-225 |
| `harvest-suggestions` | single | answers every open suggestion: taken further as a successor (held when wanted and not now), declined, covered by what already handles it, or ignored, grouped by theme — D-153, D-191, D-209, D-220, D-225 |
| `harvest-stack` | single | proposes the `techstack.md` rows the record asks for — D-191 |
| `harvest-areas` | single | proposes the areas the plans named, and their renames, merges, removals and tags — D-150, D-191 |
| `close-cycle` | single | closes the cycles every aspect has answered: `sdlc harvest close`, then the push and the pull request that removes their folders — D-192 |
| `theme` | single | shows the theme's roles and values, or the skeleton of roles for a person to fill — D-71, D-191 |
| `status` | single | prints the stage panel, and the state of a cycle or of all cycles |
| `constraints` | single | renders the effective constraint set, all tiers |
| `suggestions` | single | lists accumulated non-blocking findings |
| `upgrade` | single | moves this machine's binary and installed plugin to a release and checks they agree; changes no repository — D-201 |
| `doctor` | single | runs `sdlc doctor` and answers the one check it marks elsewhere: how many of the plugin's skills this session has. Never repairs — D-215 |

**Six of them keep a task list where the host has one.** `init`, `intent`, `spec` and `plan` each list their own
steps and nothing past the hand-back; `build` and `to-plan` list one line per cycle. `implement` keeps none: it
runs inside the build's own process, where nobody sees a list (D-80, D-187).

**A skill acting on one cycle takes its id as optional, and never more than one** (D-142). Without it,
`sdlc cycles --here` names the one cycle this working copy carries that is ready for the step, or lists them
for the person to choose from; nothing picks among several. `draft approval` keeps the id required, and so does every form of `pr` that is not a verified build's — `pr --plan` in a sandbox excepted, which names every cycle it takes (D-144). A verified build's `pr` resolves its cycle like the stages, and names it in the one question before the push (D-158).

**No hand-back names a new session** (D-178). The build reads the code, which is what made a session carried
past the planning chain expensive (D-122); it runs in a process of its own now, so the person's session stays
small without the person managing sessions. The plan's hand-back says what *build it* does — implements,
verifies, fixes what it can and opens the pull request — because saying it is the consent to push.

**Every hand-back closes with one plain offer** of the next step, in words a person can say back — *take it
to plan*, *build it*, and the pull request to review, or *fix it* when a build escalated — with the slash form
beside it. The panel names the step a person takes, never `interrogate` or `refine`, which each stage runs inside
the playbook's loop (D-182, D-188).

**Three documents list these, and the suite holds all three against disk.** This inventory,
[`skills/README.md`](skills/README.md) — which is the skills' own surface, with a row and a section
each — and the summary in [`docs/README.md`](docs/README.md). A skill added to one and not the others
reads as undocumented to the next session, which then works from recollection, so the agreement is
mechanical rather than promised.

### 15.1 Preconditions

| Skill | Requires | Refuses when | Writes |
|---|---|---|---|
| `init` | a git repository | not a repository | the scaffolding, per mode |
| `intent` | nothing; with `--reslice`, intents with no spec | an intent exists, or the id it was handed is already claimed; with `--reslice`, a named cycle with a spec, approved, abandoned or missing | `intent.md`, into the directory `sdlc new` opened; with `--reslice`, the edited intents, new cycles and successors |
| `spec` | a clean intent | intent missing or not clean; a spec exists | `spec.md` |
| `plan` | a clean spec | spec missing or not clean; a plan exists | `plan.md` |
| `to-plan` | a cycle this branch carries with an intent, a plan not yet clean, and no standing approval | nothing; a cycle that cannot go on stops alone, and the rest carry on | what `spec` and `plan` write, per cycle, and an approval draft for each planned one |
| `wave` | a backlog item ready now, or a sandbox holding an approved wave; unattended, the wave's id and one item or one stopped cycle | nothing; with nothing ready it shows the backlog and stops | what `intent`, `spec` and `plan` write, per item; removes a parked file; through `sdlc wave run`, the wave's build, its record and its one pull request; unattended, a blocker through `sdlc wave defer` |
| `series` | nothing, or a series that stopped | `sdlc series start` refuses a buffer below one; `sdlc series run` refuses off the series' branch | nothing itself: through `sdlc series run`, every wave and one pull request; the series' record |
| `factory` | nothing | `sdlc factory run` refuses on a local solution and with no pipeline written | nothing: the pipeline runs on the platform |
| `interrogate` | the artifact exists | it does not | a findings round |
| `refine` | a round with open blockers | no blockers; cycle approved | that artifact only |
| `steer` | an intent | a cut or a join, which is `intent --reslice`'s; approved without a reopen | intent, spec, plan — whichever exist |
| `draft approval` | three documents, each with a round | any missing, uninterrogated, holding an open blocker, or judged against an upstream that has changed | nothing; it prints |
| `build` | the gate satisfied, and the plan admitted — or only in a sandbox, which `sdlc build` admits itself (D-184); unattended, a queued cycle (§10.1) | the gate refuses; admission refuses; the build's process cannot start; unattended, a cycle held back by a branch on the remote is not built, and the sitrep says why | through `sdlc build`, in a process of its own: what `implement`, `verify` and `remediate` write, the pull request, and the report it hands back (D-178, D-187) |
| `implement` | an approved plan on the build's branch; or a verification's findings, or a person's instruction, handed by a playbook | the gate refuses; uncommitted work that is not its own | code, tests, `deviations.md`, evidence (D-187) |
| `verify` | evidence exists | no evidence | `verify.md` |
| `remediate` | verify blocked; or escalated, with the person's instruction; or passed, with a change the person asked for before the merge, or a pull request that conflicts (D-185, D-186) | nothing to fix and nothing asked; a second stop, or three deviations at one place, escalates it (D-179) | code, tests and `deviations.md`, in the build's worktree (`sdlc branch <id> remediate`) |
| `pr` | verify passed; with `--plan`, the gate satisfied; with `--draft`, verify blocked or escalated | not passed; escalated — except as `--draft`; the chain broken | push, pull request |
| `status` | nothing; a cycle id for the per-cycle form | the cycle does not exist | nothing; it prints |
| `constraints` | nothing | nothing | nothing; it prints |
| `suggestions` | nothing | nothing | nothing; it prints, and keeps a copy under `.sdlc/reports/` (D-69). With `--renumber`, the cycle's suggestions ledger: each id recorded twice takes the next free one (D-171) |
| `resolve-conflict` | a cycle whose pull request conflicts with the integration branch or went red after another merge | a resolution needing a file the plan never declared — a change of plan, handed back; or two settings carry one key with different values | the cycle's declared files and its evidence, with the old verify removed; the fresh verify is `remediate`'s (D-86, D-186) |
| `harvest` and its five aspect skills | a completed cycle not closed, still needing the aspect — merged after a passing verify, or abandoned, merged or not: one none of which merged is brought in from its own branch, untracked (D-190) | nothing; a cycle in flight or not merged is waiting, and the overview says so; recording refuses while the aspect's draft is beside its file | nothing that binds: the report, drafts for a person to rename, and with `record` the harvest ledger (D-191) |
| `close-cycle` | every aspect answered for a cycle, every draft placed or refused, the integration branch checked out | any of those missing — `sdlc harvest close` names what (D-192) | the harvest ledger, a `harvest/<date>` commit removing the closed folders, a push and a pull request |
| `theme` | nothing | nothing; an unreadable theme is reported | nothing; it prints |
| `upgrade` | nothing; a release, or the newest on nuget.org | `SDLC_DEV_BUILD` is set; asked to move a solution, which its upgrade pipeline does | this machine's global tool and installed plugin; nothing in any repository |
| `doctor` | nothing | nothing; what is wrong is its report | nothing; it prints |

**Where a skill requires nothing, the row says so rather than being left out.** An absent row and a row
saying `nothing` are not the same claim, and the first is what lets a skill quietly check the wrong
precondition — which is the whole of D-20. It is the same rule `## Open` follows when it is empty (§4.1),
that `Rejected` follows with "nothing" as a real answer (§20), and that D-64 settled for `conflicts`.

**The five aspect skills share one row.** Each reads its own corpus — findings for a rule, what was stated for a
decision, the suggestions, the stack, the plans' areas — and none refuses on an empty one: a sitting with nothing to
propose answers its items under `## Not proposed` and records the aspect answered, which is D-69's statelessness
rather than a precondition (D-191).

**A stage skill whose artifact already exists refuses and names what you probably meant** —
`interrogate` to judge it, or `steer` to change it (D-18).

### 15.2 What the binary does, and what a skill does

The command line is the mechanism (D-26), so the split matters: a **command** is deterministic and the
binary owns it; a **skill** needs language and an agent runs it. A skill calls commands and shows what
they print verbatim.

| Command | Does |
|---|---|
| `init` | adopts the framework — three modes, §9. An agent may run it; a person places what it drafts (D-199) |
| `new` | opens a cycle: allocates the id, creates its directory, and **claims** the id with a marker the filesystem refuses to create twice — the claim is the collision check, not the directory (D-10), in the directory every worktree of the repository shares (D-144) |
| `constraints [--for <artifact>] [--cycle <id>]` | renders the effective set, all tiers. How the rules reach a session. With `--cycle`, this solution's own rules outside the areas the stage touches are rendered by their headline, from the plan on; `constraints show <id>` prints one in full; `constraints --new` the empty entry at the next free `LOC_` id — D-151, D-191 |
| `status <id> [--stage] [--brief]` | the stage panel — §14. `--brief` is the between-stages form: the counts, what the artifact says, each open blocker's gist, and the next command (D-126) |
| `findings <id> [--stage] [--round] [--blocking] [--finding <fid>]` | what the interrogations said about one cycle, per artifact, each finding at the disposition that stands, with every place it was found; `--blocking` for the open blockers alone, `--finding` for one (D-126) |
| `deviations <id>` | where the build bent the approved documents, and the choices it made that they left open: each entry, whether it is in force or was changed at the person's request, and what is wrong with any — a quote the approved text does not hold, a file another cycle claims, a criterion narrowed (D-156, D-179, D-180). Exits 1 when anything is |
| `build [<id>]` | *build it*, the one stage the binary runs rather than names a skill for (D-187): commits the approval a person placed in the sandbox when it is uncommitted, admits the plan when it is only in a sandbox, opens the build's worktree beside the repository on `cycle/<id>/build-unattended`, starts the build's own process there — headless, its tools named, never with permission checks off, never marked as a reader — waits, and prints the report. With no id, every queued cycle in one process started from the checkout, each in a worktree of its own; a plan only in a sandbox is queued only when named. With `--run`, on a run's branch — `wave/<id>` or `series/<id>` — its process builds every cycle the branch carries into that branch, with no branch or worktree of a cycle's own, and opens the run's one pull request; refused anywhere else. Refuses when the build's process cannot start or ends without a report — D-178, D-183, D-184, D-187, D-205 |
| `report <id>` | the report a build ends on and the pull request leads with: deviations, choices, what was changed at the person's request, and the verification's open suggestions as concerns, in markdown. Merging the pull request accepts it (D-181) |
| `report --run` | on a run's branch, the one report the run ends on and its pull request leads with, never one per cycle: a section per wave of a series, a short entry per cycle the branch carries — its outcome and its own report's facts, and for a series every intent line marked `(inferred)` as confirmed by nobody — what stopped with the successors and parked cycles it held back, and every rule, decision and successor it names with its text. Keeps a copy under `.sdlc/reports/`; exits 1 when a cycle's deviations are unsound — D-207 |
| `series start [--buffer <n>]\|status [<id>]\|run [<id>]` | a series: waves in order into one branch, `series/<id>`, ending in one pull request. `start` opens its worktree beside the repository from the integration branch and commits its record, `.sdlc/series/<id>/series.json`, with the cycle buffer it hands each wave and its frozen list, printing the worktree; `status` its waves, each item and where it stands, and the backlog judged against the branch; `run` starts each wave, merges and tests it, until one takes nothing, then the pull request — D-205, D-234, D-236 |
| `wave run [--buffer <n>] [--no-pr]\|defer <cycle> --needs <slug> --what <line> --why <reason>\|status [<id>]` | a wave: independent cycles carried to `wave/<id>`. `run` takes its items -- blockers first, else everything ready -- plans, builds and merges each, sorts what does not pass, and records it in `.sdlc/waves/<id>/wave.json`, then its pull request unless `--no-pr`; `defer` writes a blocker a wave found as a successor that `blocks:` the cycle, and parks the cycle on it; `status` what it took and how each ended — D-234, D-235, D-236 |
| `factory run [--buffer <n>] [--pipeline <name>]` | starts the factory on the recorded platform through its own CLI, signed in as the person — D-238 |
| `round <id> <artifact> --from <file>` | appends the next round to the artifact's findings ledger: the readers' new findings and the session's dispositions merged in, with the round number, the time, and the hashes of what was judged, what it was judged against, each section, and on a verify the evidence, stamped by the binary and chained to the round before. Refuses while anything above it in the chain is unsettled, a known id restated with different words, a new blocker without a one-line gist (D-110), a new blocker citing a rule its reader was not handed (D-174), and a new finding quoting its rule in other words (D-177). `--changed` lists the sections moved since the last round instead — D-101, D-107 |
| `round prompt <id> <artifact> --dir <directory>` | writes every reader's prompt for a round: the block every reader shares first, in one order, and each reader's own part last. `--reader` writes one — the rules reader, the diff reader on a verify, a perspective, the reconciler once the others have answered, or the adjudicator on a verify; `--list` names them — D-117, D-139 |
| `round collect <id> <artifact> --dir <directory>` | reads every reader's answer, validates it, numbers new ids past the ledgers, applies the reconciler's restatements and pairs, and drafts the round file with each reader's usage; the session decides the dispositions of earlier findings (D-49), and `--answered`/`--withdrawn` copy the ones it settles in from the ledger word for word — D-117, D-121, D-162 |
| `round run <id> <artifact> --dir <directory> [--timeout <minutes>]` | starts every reader whose prompt `round prompt` wrote there and that has no answer yet — the rules reader first and alone, then the rest — each a fresh process from that directory with no tools and no MCP servers, marked as a reader, its answer written beside its prompt. The adjudicator the same way; run again for the reconciler, or for a reader that returned nothing. Refuses with no host to start a reader with. At most `SDLC_READERS` at once, each start and end logged to `run.log` in the directory — D-183, D-214 |
| `round verdict <id> --from <file>` | writes `verify.md` from the adjudicator's answer byte for byte, refusing one that is not a verify document — D-117 |
| `gate <id>` | whether a cycle's build may run. Exits 1 if not |
| `draft approval\|abandon\|solution\|techstack\|harvest` | prints or writes what belongs in a file only a person writes — §5.3. `abandon --series <id>` prints one abandonment for a whole series, placed beside its record, which every cycle that exists only in the series reads as its own (D-208) |
| `harvest` | the completed cycles not closed, the aspects each still needs, and the next step; a cycle passed and not merged is listed as waiting — D-190, D-191 |
| `harvest <aspect> [--cycles <id>,<id>]` | one aspect — constraints, decisions, suggestions, stack or areas — for the completed cycles that have not answered it, ending with the proposal file a person marks; the constraints aspect carries the rules cited and argued, findings that rested on no rule, each cycle's rounds, reopens and every verdict; the decisions aspect what was stated, reopens and declined deviations; the suggestions aspect the open suggestions and the concerns ignored before. With `--cycles` those alone, the rule counts the whole completed record's — D-104, D-112, D-153, D-166, D-189, D-190, D-191 |
| `draft harvest <file>` | drafts of the four record files from the proposals marked accepted — the rules, the decisions, the stack and the areas — each a copy of the file as it stands with only those lines applied, refused if an entry or a row would go missing, a new entry is past its word budget, or an entry names an area nobody defines; and the accepted successors, written to `.sdlc/successors/` — D-104, D-149, D-150, D-152 |
| `harvest record <aspect> <file>` | once the aspect's draft is placed, records in `.sdlc/harvested.json` that the sitting's cycles answered it, with the concerns watched and ignored tallied, each with its reason, the suggestions declined and covered kept, a concern a covered line names taken out of the tallies, and each note for the framework kept in `.sdlc/framework-harvest.json`. Closes nothing; refuses while the draft is still beside its file, a note names no surface or no kind, or a covered line names no rule, decision, successor or file that exists — D-152, D-153, D-191, D-194, D-204, D-209 |
| `harvest framework [--out <file>]` | what of the harvests may be handed to the framework: the notes without their evidence, and each closed cycle's releases, rounds, verdicts, reader yield and cost without its id, files or commits; `--out` writes it as JSON. Sends nothing — D-204 |
| `harvest close` | closes every completed cycle whose five aspects are answered: records what later harvests read, and on `harvest/<date>` commits the removal of their folders with the ledger and the records placed. Pushes nothing; refuses while a draft is beside its file, while nothing can close, or off the integration branch — D-192 |
| `harvest read --dir <directory> [--aspect <aspect>] [--cycles <id>,<id>]` | writes one prompt per completed cycle and document with findings in the aspect's sitting — that document's findings and the question that groups them — and starts one fresh reader for each, its answer beside its prompt, as `round run` starts them — D-183, D-214 |
| `harvest review <aspect> --dir <directory> [--proposals <file>]` | writes and starts the two readers that review an aspect's sitting: one handed the marked proposal file, the aspect's draft and the solution document, one handed the aspect's report and the proposal file — D-183 |
| `harvest --history` | the harvest ledger: every closed cycle, every sitting with its aspect and what it accepted, declined and found covered, the concerns watched below the bar, and the concerns ignored with the cycles they were ignored in, each with its reason, and every rule, decision and successor with its text — D-152, D-153, D-194, D-209 |
| `harvest summary <proposal file>` | what one proposal file asks of a person, in a few lines: the proposals to mark, each answer — declined, covered, ignored — counted by the themes the sitting grouped it under, and every rule, decision and successor it names with its text. Every harvest skill hands back through it. Reads; writes nothing — D-209 |
| `mine`, `propose` | retired, and answered with what replaced them: `harvest`, and for `propose constraints` also `constraints --new`, for `propose theme` `theme` — D-191 |
| `evidence <id>` | records the diff, its base commit, and the normalised test summary — §4.5. Retires a blocked verdict (D-161), and a passed one with `--retire-pass` when a person asked for a change (D-185) |
| `evidence check <id>` | lists what `verify.md` cites in backticks that none of the recorded evidence holds, and tests it claims passed that did not. Reports and never refuses — D-120 |
| `cycles [--stage\|--approved\|--verified]` | every cycle this solution holds, newest first, with what each is about and where it stands |
| `cycles --claims` | which open cycles name the same files, so whose pull requests will likely conflict and in what order to merge them — §10.1 |
| `cycles --pr-ready` | every cycle, saying which may open a pull request |
| `branch <id> <kind>` | the one git command that puts the working copy on the branch a kind of work happens on — `plan`, `build`, `build-unattended`, `forward` — from the right base (D-85). `plan --worktree` opens the cycle in a worktree of its own beside the repository instead (D-105). `sandbox` opens a worktree on `sandbox/<id>`, where every cycle the work turns into is planned beside it; `plan` without a worktree refuses uncommitted work, which the switch would carry (D-144). `build` also finds the plan on an admission branch carrying several cycles, and a plan only in a sandbox is refused until admitted, unless there is no integration branch to admit it to (D-162). `remediate` prints the path of a worktree on the cycle's build branch, opening it from the local or the remote branch when absent (D-185). `wave`, given a sandbox's first cycle, prints the command that opens `wave/<id>` from `sandbox/<id>` in a worktree beside the repository, where the wave is built |
| `factory` | writes the factory's pipeline for the recorded platform: one series from the integration branch — `series start` with the number of waves a person asks for, then `series run` in the worktree it printed — started by a person and never on a schedule, one run at a time, inside a time limit, proving the gate refuses before it builds (D-84, D-143, D-205) |
| `lead show <reference> [--onto <branch>]` | a lead — `azuredevops:`, `github:`, `suggestion:`, a ready `successor:` or a path — fetched and printed in one shape, its outside text fenced as untrusted, for `intent --from` (D-89). `--onto` judges a successor's readiness against the branch a run builds onto (D-206) |
| `successors` | every slice waiting on another's code as a file, and where each stands — `waiting`, `ready`, `stuck`, `unresolved`, or `held` by a person — worked out from the record and never stored (D-125, D-220) |
| `successor check` | refuses a successor that cannot be read, names nothing that exists, or loops through `succeeds:`; the admission check runs it (D-125) |
| `successor start <slug> <id> [--onto <branch>]` | in a cycle opened for a successor, on its plan branch: refuses unless it is ready, then deletes its file there (D-125). `--onto`, or a run's branch, judges readiness against that branch (D-206) |
| `slices <slug> <id> <id>...` | the one git command that composes `slices/<slug>/plan` from the siblings' plan branches onto the integration branch, so one pull request admits every plan sliced together. Refuses a sibling with no plan branch, plan or ledger, and a plan needing a file only a sibling creates (D-125) |
| `admit` | in a sandbox, the one git command that takes its approved cycles' folders, and the successors it wrote, onto `cycle/<id>/plan` for one or `slices/sandbox-<id>/plan` for several, from the integration branch, in a worktree beside the sandbox. What the gate does not let through stays behind (D-144). `build` runs it for *build it*, and `/sdlc:pr --plan` for the factory (D-184) |
| `park <id>` | the plan-time claim check: compares the cycle's plan with every plan not yet built; a file only another creates parks it, writing `parked.md` with what it waits on and the commit it was planned against, and a file two plans name is reported (D-145) |
| `unpark <id> [--onto <branch>]` | takes a parked cycle back once everything it waits on merged with a passing verify, and says to read its spec and plan again against what merged (D-145). `--onto` counts what passed on the branch a run builds onto (D-206) |
| `backlog [--onto <branch>]` | every successor and parked cycle, in the waves they come ready in, each with how to start it. A view; writes nothing (D-145). `--onto` judges against the branch a run builds onto: a predecessor is ready once its passing verify is committed there (D-206) |
| `discard` | in a sandbox, what throwing it away would lose: each cycle it carries is empty, can go, is worth recording — it fixed a decision or its readers raised something — or is recorded already. Prints the removal, for a person to run, only once nothing worth recording is unrecorded (D-146) |
| `tidy` | the worktrees and local branches the framework opened whose work has reached the integration branch — a plan branch once its plan is there, any other cycle branch once its verification passes there, a slicing or sandbox once every cycle it carries is, every branch of an abandoned cycle, and every branch of a cycle the harvest ledger there records closed — and the commands that remove them, for a person to run. Deletes nothing; leaves remote branches alone (D-162) |
| `upgrade [<release>]` | everything that moves to take a release, in the order it moves, with the release each piece is on now — this machine's tool, the plugin, the solution's pin and what adoption writes -- a run of its upgrade pipeline when it has one -- the factory, the open cycles still pinning an older release. Answered by this machine's release and never handed on. Runs nothing (D-170, D-201) |
| `upgrade apply [--push]` | moves the solution to this machine's release from its integration branch: adoption, the factory's merge, what an upgrade may carry committed on its own branch and held to the upgrade check; `--push` pushes it and opens the pull request only when the check holds. The upgrade pipeline runs it as the release it installs (D-213) |
| `operate [--since <hours>h] [--dry-run]` | Operate: production's errors from the declared telemetry store, grouped by signature, scrubbed of personal data, deduplicated against what is filed, and filed as bugs on the platform's tracker (D-89) |
| `guidance [show <name> \| <id>]` | the guidance a plan is handed: every entry in force, the framework's and the solution's own under `.sdlc/guidance/`, which win by name, with the files that switch each on; one entry in full; or the entries a cycle's plan switches on by its declared files, in full. Advises; never blocks (D-195) |
| `perspective show <name> --for <stage> [--cover]` | one perspective for one stage: its method and the questions a fresh reader asks, or with `--cover` the author's short list (D-90) |
| `perspectives <id>` | which perspectives a cycle gets and why — always on, named by the intent, or brought by the plan's declared files (D-90) |
| `sitrep` | the morning's page: what is ready to merge and in what order, what needs a person, what was held back, what is waiting and going stale (D-84, D-86) |
| `cycles --queued [<id>]` | what a build would take now, and every cycle held back with why — a `cycle/<id>/...` branch on the remote, or an approval the gate no longer accepts (D-85). With an id, that cycle alone, queued from a local admission branch when its plan is admitted only on this machine (D-178). `--onto` reads a parked cycle's predecessors against the branch a run builds onto (D-206) |
| `suggestions [<id>]` | the open non-blocking findings, across cycles |
| `decisions [--brief\|--all] [--for <stage> --cycle <id>] [--area <name>]` | the choices this solution has settled, so a cycle reads what was argued rather than arguing it again. With `--cycle`, an entry outside the areas the stage touches is rendered by its headline; `decisions show <id>` prints one in full — D-70, D-149, D-151 |
| `areas` | each area `areas.md` defines: the files it covers today, the entries carrying it, and an entry naming an area nobody defined. Exits 1 when an area covers nothing, which refuses a round until fixed — D-150 |
| `theme` | the roles this solution's surfaces use and the values that fill them, or the skeleton of roles when there is no theme — D-71, D-191 |
| `stack` | what the solution declares it is built from, and which build settings files it takes that are not on disk. Names the gap and closes none — D-77 |
| `settings` | how this solution is set to run: each `solution.md` key declared or defaulted and how to change it, what this machine overrides, and what this release fixes with the decision that fixes it. Points at `constraints`, `stack` and `decisions` rather than repeating them, writes nothing, and exits 1 when `solution.md` cannot be read — D-138 |
| `pr-ready <id>` | whether one cycle may open a pull request, without opening one |
| `up-to-date [--base <branch>]` | whether what is checked out has taken the latest of its pull request's target, fetched from origin first; refuses a branch behind it, saying how far, whether the merge is clean and how to bring it in, and a target it could not fetch. Every pull request asks it first (D-227) |
| `verify-chain <id> [--base <branch>]` | the whole chain, as the pull-request check runs it — §13. With the target branch, a pull request carrying only the cycle's planning documents gets the admission check (D-87). Given `slices/<slug>/plan`, every cycle the slicing carries gets it, with its successors and its sibling plans checked (D-125). Given `wave/<id>` or `series/<id>`, every cycle the pull request changes gets the whole chain, and every test named in every built cycle's plan must have passed at the run's last recorded run (D-206) |
| `tested <branch>` | `true` when a promotion merges exactly that branch's tip and the platform's runs, piped to standard input, list a green one of it, so a pipeline builds and skips the tests; `false` for anything else, including what it cannot read. Holds no token: the pipeline fetches the runs. Always exits 0 (D-196) |
| `admission <branch> --base <branch>` | `true` when everything a pull request changes is a record of work in progress — a cycle's folder, a successor, a series' record — and no cycle's file is deleted, so a pipeline skips the build and the tests; `false` otherwise. Always exits 0 (D-87, D-125, D-193, D-229) |
| `promotion <source> --base <target>` | `true` when a pull request promotes the integration branch or a `release/*` branch into another branch, so a pipeline skips the chain; `false` when it targets the integration branch or a release branch; exits 1 when anything else targets another branch (D-136) |
| `branch-policy` | prints the platform commands that set the default branch policy: pull requests only into the integration and default branches, nobody bypassing, the pipeline required on both, squash into one and merge commits into the other. Writes the GitHub rulesets under `.sdlc/reports/`, and applies nothing. `--approvals`, `--owner` and `--self-approve` set who must approve (D-136) |
| `scaffold <id>` | writes the solution skeleton into an approved cycle — D-35 — or, on an adopted solution, only the build settings files that cycle's plan declares — D-77 |
| `hook --host <name>` | judges one tool call — §12 |
| `version` | the two versions and which is which — the binary and the plugin — D-160 |
| `doctor` | checks this install and this repository, and says which half is missing. Exits 1 if anything is wrong — a missing integration branch, a placeholder paragraph and a retired command a file only a person writes still names included (D-224). Says which `build_tools` a build is granted and what this machine adds. Before the first cycle it ends with every draft left to place and its rename — §9 |

**One more verb is answered before this table is consulted.** `sdlc claude [args]` starts Claude Code with the
skills this release carries — in a solution that pins a release, that release's — passing every argument on
unchanged (D-131). It belongs to the hand-off to the pinned release rather than to the commands above, which is
why it has no row.

**`doctor` reports and never repairs**, and the third of its three outcomes is the point: what a binary
cannot see — whether a host loaded the skills, and whether a pipeline step is a *required* check when the
platform's CLI is not signed in (D-106) — is marked `elsewhere` and names who to ask, rather than being
counted as sound. A command that said an install worked when nobody had established it is the failure
this document opens by naming.

**Typing a stage name is answered rather than refused.** The panel ends with the literal next command,
and for a stage that is a skill — `sdlc spec <id>` — the binary cannot do the work. So it says what the
stage is and names the invocation. **`build` is the one exception** (D-187): `sdlc build` starts the build's own
process, so the step a person says and the command they type share one name. A tool must never send somebody somewhere it does not go: the
alternative is the most-read output in the plugin pointing at "Unknown command", and a person concluding
the install is broken.

**`pr-ready` and `pr` are deliberately two things.** The refusal has to be identical whether one cycle
opens one or eight, so the binary owns it; pushing and writing a pull-request body needs the platform's
own tool and a sentence somebody wrote, so the skill owns that.

`intent` opens the cycle as its first act by running `sdlc new`, rather than allocating an id itself.
That command creates the directory and then **claims** the id with a `.opened` marker opened so that the
filesystem refuses a second one — which is the collision check, and is atomic. Creating the directory is
not: it succeeds on one that is already there (D-10). The claim is made in the directory every worktree
shares, and by default the cycle is opened inside a sandbox, a worktree on `sandbox/<id>` beside the
repository, so the person's own checkout is never switched (D-144); a person runs neither command. **The
refusal of uncommitted work is `sdlc branch <id> plan`'s**, for a person who asked for one working copy rather
than a sandbox, because that switch is the only step that would carry it into the cycle as work no plan
declared (D-94, D-144). A sandbox starts from what the integration branch committed, so nothing uncommitted
rides into it — and `sdlc branch` says which of the files only a person writes differ here from there, so a decision
placed in this checkout and not yet committed is not cited by a cycle planned where it is missing (D-223).

---

## 16. Layout

```
.sdlc/
  solution.md               eight keys -- origin, standard, platform, integration_branch,
                            telemetry, approval, coverage_floor, build_tools -- and a paragraph. Drafted by
                            init, placed by a person
  .gitignore                the drafts beside the files a person places
  techstack.md              what this solution is built from
  constraints.md            this solution's own LOC_nn, placed by a person
  decisions.md              its own DEC_nn: the choices it has settled, placed by a person (D-70)
  areas.md                  names for sets of its files, carried by rules and decisions, so a
                            reader is handed in full only what its change reaches (D-150)
  harvested.json            the harvest ledger: which aspects each completed cycle has answered,
                            every sitting, every closed cycle, the concerns ignored, and each
                            time a closed cycle's reader raised an answered concern again
                            (D-152, D-192, D-221)
  framework-harvest.json    the notes for the framework every sitting wrote, with the evidence
                            that stays here (D-204)
  coverage.json             the codebase's coverage baseline, held under coverage_floor (D-157)
  theme.json              the roles its surfaces use and the values that fill them (D-71)
  README.md                 terminology, flow and commands
  series/                   one folder per series, <id>/, committed on series/<id> and reaching the
                            integration branch with its cycles; removed with the last of them (D-205, D-208)
    <id>/
      series.json           its record: the approval setting, its list, its cycle buffer, each wave it
                            started and what that wave carried.
                            Written only by the binary, by `sdlc series start` and `sdlc series run`
      merge/                the series' merge evidence: its last merge commit and the suite run on it (D-234)
      abandoned.md          why a person rejected the whole series; every cycle that exists only in the
                            series reads it as its own. A person's file (D-208)
  waves/                    one folder per wave, <id>/, committed on wave/<id> and reaching a series or the
                            integration branch with it (D-234)
    <id>/
      wave.json             its record: its kind, its cycle buffer, what it took, and what it took out,
                            released, could not plan and the blockers it wrote. Written only by the binary
      merge/                its merge evidence: its last merge commit and the suite run on it
  successors/               the pieces of a slicing that wait on another's code, one file each,
                            <slug>.md: succeeds: -- or, for a blocker a wave wrote, blocks: (D-235) --
                            sliced_from:, an optional mirror:, then the
                            outcome and its why. Not cycles. Each reaches the integration branch with
                            its slicing's plans and is deleted when a cycle starts from it (D-125)
  reports/                  what suggestions, a harvest, `report --run` and `draft techstack` printed last, kept
                            because a person works through one of these rather than reading it
                            once. Ignored by a .gitignore the directory carries itself, and read
                            back by nothing -- which is the whole difference between a report and a
                            record (D-69). The stack options menu is one of these: it outlives the
                            rename it was written for, so a copy anywhere else would reach a later
                            cycle's diff as a file no plan declared (D-75)
  cycles/
    .gitignore              ignores every cycle's .opened, evidence/*.trx and evidence/build.log,
                            and keeps itself tracked. Written by `sdlc new` when the first cycle
                            is opened, and any block an older one lacks is added on the next, so
                            an existing solution gets it without an adoption re-run (D-10, the
                            shape D-69 settled, D-92)
    20260929_1456_32/
      .opened               the marker that claims this id. Created so that the filesystem refuses
                            a second one, which **is** the collision check -- creating the
                            directory is not, because that succeeds on one already there. Nothing
                            reads its contents; its existence is the whole of the information, and
                            it is local state rather than history, so it is not committed (D-10)
      intent.md
      spec.md
      plan.md
      verify.md
      approval.md           append-only ledger of gate decisions
      abandoned.md          why this cycle stopped, if it did
      deviations.md         where the build bent the approved text, and the choices it left open; accepted at the pull request (D-156, D-180, D-181)
      parked.md             what a parked cycle waits on, and the commit it was planned against (D-145)
      findings/             one ledger per artifact, every round of it chained (D-107)
        intent.json
        spec.json
        plan.json
        verify.json
        suggestions.json    the cycle's non-blocking findings, each concern once
        usage.json          what each round's readers cost (D-121)
      evidence/
        diff.patch          not committed: rebuilt from base.sha and head.sha (D-124)
        build.log           not committed, like the trx below (D-92)
        tests.trx           the runner's own output, under a fixed name, and not committed. A run that wrote
                            several results files keeps them as tests.1.trx, tests.2.trx,
                            because one of several cannot be the one
        tests.json          the normalised summary verify reads, merged from every one of them
        coverage.json       the change's and the codebase's coverage (D-103)
        proof-sources.txt   the files a proof rests on that the change did not touch (D-168)
        timings.json        how long the run took, which no reader is handed (D-169)
        base.sha            where the change starts: the integration branch, or the default branch
                            where there is none; in a run, the head the cycle before it recorded (D-206)
        head.sha            the commit the build was recorded at (D-124)
        merged.sha          only when a run merged the integration branch after base.sha: that merge's
                            integration commit, so the patch is measured from the two merged (D-206)
```

A cycle is one governed change: an id, a directory, and its branches under `cycle/<id>/` — `plan`,
`build`, `build-unattended`, `forward` (D-85). Directories appear
when the skill that writes the first file into them runs; nothing is created speculatively, ahead of
the step that owns it.

**Cycle ids are `<date 8>_<time 4>_<seconds 2>`** — `20260929_1456_32`. Purely temporal, so they sort
chronologically and say when the cycle opened. Allocation needs no coordination and works offline.
The id is load-bearing in the branch name, the directory path, and every cross-reference, so it is
fixed at allocation and never rewritten.

Artifacts live on the cycle branch. The unattended `build` reads approved cycles locally and completes them
before anything is pushed, so the gate is passed before code exists.

Finding work **is** a directory listing: `CycleIndex` globs `.sdlc/cycles/`, deliberately, because
*"a manifest is a second place the truth lives, and the one that goes stale is always the one a tool
trusts."* Nothing records a branch or a work item — a branch is derived from the id, and no cycle has
needed a work item yet. Resumable state for a long unattended `build` run is genuinely absent and is in
§19.

### 16.1 Abandoning a cycle

An abandoned cycle **keeps its directory** and records why in `abandoned.md`. The reason is the only
thing the cycle produced, and a repository holding the intents that were tried and dropped — with the
objections that killed them — is readable history.

It follows the draft pattern: a skill prints the entry, a person places it, and the hook denies every
agent write. The reason is history rather than safety — an agent stuck on a blocking finding has an
obvious escape in abandoning and starting clean, and a hand-written reason is what keeps the
objections on the record.

**Abandonment is terminal.** A cycle with an `abandoned.md` never builds, even if it also holds an
approval.

**A series is abandoned in one step** (D-208). `abandoned.md` beside a series' record, placed by a person from
`sdlc draft abandon --series <id>`, abandons every cycle that exists only in the series, with one reason; an approved
cycle already on the integration branch stays as it stands, to be built again. A series rejected at its pull request
leaves its cycles on `series/<id>`; a harvest gathers them from there, so what was rejected is still read.

**An abandoned cycle accepts nothing** (D-115). The suggestions its intent took in, and the one it was
begun from, read `open` again once the file is placed. The draft lists each as a `declining <id>:` line,
and a person keeps a line, with its reason, only to decline that suggestion outright.

---

## 17. What real use has proved, and what it has not

**Where each capability stands today is the README's** — one row each under *Where it stands*, saying whether
real use or only the suite has met it. This section keeps what that table cannot: what real use has taught the
design.

- **The planning half holds end to end.** Real cycles have gone from adoption through the three documents,
  their rounds, a placed approval, recorded evidence and a verification to the pull-request decision.
- **An undefined *done* is what makes a cycle expensive.** One real cycle ran 88 rounds and six reopens, its
  readers raising one more imagined case each round. The closed definition of done — proof rules that block
  what a test never reaches, suggestions that may only sharpen an outcome, criteria that list their cases —
  came from it (D-127..D-132), and so did measuring what rounds cost (D-121, D-122).
- **Reading the record across cycles finds what no single cycle shows.** Mining — now a harvest — one solution's finished
  cycles found gaps in the plumbing, the hand work and the design, closed as D-161..D-173.
- **Each first real run found something the suite could not.** The factory's first unattended run built a
  cycle and opened its pull request, and found that a verify run unattended went uninterrogated without a
  credential. The first real upgrade was refused by a comparison that should have passed it (D-133). The
  first real sandbox crashed `sdlc admit` and was composed by hand.
- **Not yet proved by real use:** remediation escalating often enough to trust an unattended batch without
  watching it, a morning's sitrep of more than one cycle, any host but Claude Code, and any stack but .NET.

### 17.1 What iteration 3 proved, and what it did not

*A snapshot of iteration 3, kept as it was written then. The skills it names are that iteration's; what stands
now is §17 and the README.*

**Exercised by a real cycle:** `init`, `intent`, `interrogate` (six rounds across three artifacts),
`spec`, `plan`, `build`, `verify`, and the diff-to-plan comparison. `CON_07` raised two real findings
on a real diff.

**Never run by any cycle or test:** `remediate`, `run`, `suggestions`.

**Never reached, so never tested:** `escalated`. The bounded-remediation state machine existed
entirely on paper, and the check had never refused a cycle. Iteration 3 called this its largest
untested claim, and **`batch-build` depends on it completely** — unattended building is only safe
because a cycle that cannot be made to pass stops instead of opening a pull request.

**A check that tested nothing while appearing to run:** the nightly job asserting interrogation
verdicts needed an API key that was never set, so it warned and exited cleanly. §2.1's failure mode
inside the plugin's own CI.

**Unconfirmed:** the `CON_06` flake fix, made by reading rather than by re-running.

**The implication for sequencing.** Before `batch-build` is built on bounded remediation, drive one
cycle to `escalated` on purpose — the cheapest route is a deliberately inadequate proof, which should
block, then remediate, then exhaust the budget.

---

## 18. Non-goals

- ~~**Enforcing a coverage percentage.**~~ Reversed by D-103: a change's added lines are held to 70%
  and the codebase to its baseline under the solution's floor (D-157). A whole-codebase minimum that
  refuses a cycle for coverage it did not lower is still not a goal.

- **Making local approval unforgeable.** It cannot be; the pull request is where accountability lives.
- **Governing ai-sdlc with ai-sdlc** — §2.7.
- ~~**Resolving merge conflicts as the primary strategy.**~~ Reversed by D-86: collisions are resolved at
  merge, by a person, inside the cycle's declared files.
- **Remote plan approval** — the local rename is the gate. A plan's pull request into `development`
  admits it to the factory and approves nothing (D-83).
- ~~**A shared batch queue.**~~ Reversed by D-83: the integration branch is one.
- ~~**Tooling for splitting work** — D-25.~~ Reversed in part by D-125: `intent` proposes a slicing a person
  accepts. Splitting unattended, and ordering cycles with an `after` field, are still not goals.
- **A combined design skill** — D-16.
- **Waiving a blocking finding** — D-27.
- **Supporting ChatGPT as a host.**
- **Plans detailed to the line.**
- **A device end-to-end layer** — §11.2.
- **Baselining existing problems at adoption.** Taking the build settings into an existing codebase is
  not this: the cycle that brings them records nothing as forgiven, and what they break is that cycle's
  to fix or to narrow in the file (D-56, D-77).
- **Migrating existing code as part of adoption.** `standard` declares what new work follows; a cycle
  moves the code.

---

## 19. Open questions

**A candidate here never carries an id.** D-69 settled this for the rules `harvest constraints`
reports and the reasoning is the same wherever a rule is waiting: *"§7.4 makes a gap the record of a
constraint that was **removed**. A proposal nobody took would be indistinguishable from a rule somebody
retired."* An id on a candidate is worse than a gap, because it can also be issued to something else
while the candidate waits — which is what happened to item 2 below. So a held rule is described, the
next free id is looked up when somebody adopts it, and nothing here reserves a number.

1. **Which `PRO_nn` conventions become analyzers?** Narrowed from three to two, and the blocker is
   gone: the kernel has been read and it ships no analyzers (§11.3). **Mediator dispatch no longer
   needs one** — a handler is private inside its holder (§11.3.1), so nothing can reach past the
   mediator and encapsulation decides it for free. What remains is one-folder-per-feature, which is
   almost entirely mechanical, and results-not-exceptions, whose decidable half is a handler's return
   type and whose judgement half is whether an operation can fail at all. The question is now narrower
   than "analyzer or not": a fitness function over the assemblies decides the mechanical part of both
   with no analyzer project, no diagnostic ids and no packaging — which is what the no-pragma rule
   turned out to want when it was built (§11.4).
2. **A blast-radius constraint, held and unnumbered.** *A plan's blast radius matches what it
   changes* — held until `tier` is in use, so the constraint would describe the rule rather than its
   first example. **Deliberately carries no id**, by the rule above. It held `CON_15` for a while,
   which D-59 then issued to the declared-default rule — two rules under one number, which §7.4
   forbids outright and which no later edit can repair once a finding has cited the ambiguous id.

   **Before anybody adopts it, it has to be reconciled with D-15, which appears to foreclose it.**
   That entry demoted the declared-versus-changed comparison from a gate to a signal and said what
   replaces it: *"build fails, tests fail, or the proof is not met. Outcome-based rather than
   process-based."* A rule requiring a plan's blast radius to match what it changes is that
   comparison promoted back to a process-based blocker. There is a second problem with the wording:
   a constraint judges a plan **at approval**, when there is no change to compare the declared set
   against — and the comparison after the fact is `CON_25`, which already binds. So this is either
   a reversal of D-15, which §20 says needs a new id and an argument, or it is already covered. It is
   recorded here rather than dropped because deciding which is a person's call; what is not open is
   that it may not quietly become a rule.
3. **The cross-cycle learning loop, mostly closed.** v02 built `retro` and `absorb-retro` with a
   corpus, an importer that refuses to overwrite differing content, and signals computed read-only;
   v03 removed them and recorded the cost — *"nothing aggregates automatically."* `propose
   constraints` closes the half that pays for itself (D-69): the findings rounds are aggregated
   across cycles, and a rule cited in three distinct cycles is reported with its evidence. The
   completion-certificate trap is answered by being stateless — nothing records which cycles have
   been absorbed, so there is no artifact whose existence means `done`.

   **Two of the three carried-forward items are still open, and one is now narrower.** `caused-by` /
   `caused-at-stage` is how the process would learn **which stage leaks**, and nothing records it:
   this reports which *rule* recurs, which is a different question. The private/public boundary is
   untouched and stays untouched while nothing leaves the solution — a report is local and read by
   nothing, so no corpus exists to have a boundary. **A decision cannot be mined backward**: a colour, a layout
   convention or a code-style choice never collides with a constraint, so it produces no finding. It is
   captured forward instead, from what a completed cycle fixed and departed from (D-70, D-190), and `/sdlc:harvest`
   reads every completed cycle for rules, decisions, suggestions, stack rows and areas, one aspect at a time (D-191). What
   remains open is `caused-by`.
4. **The coverage delta against the target branch.** §13 described this as taken and nothing reported
   it. It is cheap only in the sense that it breaks no rule: a delta needs the target branch's own
   coverage to compare against, so it is a second run or a stored artifact rather than one more step
   in the pull-request workflow. Worth doing when somebody wants it; dishonest to describe as shipped.
5. **Resumable unattended `build` state.** §10.1 said a local cycle index persists state so a run can be
   resumed, and §16 said a cycle index exists so the batch build did not glob directories. Neither is
   built, and the second is the opposite of what `CycleIndex` does deliberately — it globs, because *"a
   manifest is a second place the truth lives, and the one that goes stale is always the one a tool
   trusts."* Finding work is a directory listing and should stay one. What is genuinely absent is
   resume: a long batch run that dies halfway has nothing recording which cycles completed. That wants
   a run journal rather than an index of cycles, which is a different thing in a different place.
6. **An intent's bounds are read by nothing.** A fixed decision like *"keep it very simple — nothing
   fancy"* is recorded with attribution, survives every gate, and no stage acts on it. That is half of
   what a trial cycle that built a dice roller got wrong: a project-reference rule produced roughly 3,100 lines across
   nine projects for one button, and `CON_18` now makes a plan argue about a rule it changes — but
   nothing asks whether a shape is proportionate to what was actually wanted. The hard part is that
   proportion has no bright line, so a constraint about it would fire inconsistently; the narrower
   version worth considering first is having the plan stage show the bound beside the shape it chose,
   and leave the judgement to the person at the gate. Open because the mechanism is undecided, not
   because the gap is in doubt.
7. ~~**A frozen citation heading can drift from the library, and nothing checks.**~~ Closed by D-177: `sdlc
   round collect` copies the rule's own line into every new finding, and `sdlc round` refuses a draft whose new
   finding quotes it otherwise. A line frozen in a recorded round stays as it was judged (D-63).
8. **Where an adopted codebase's first rules come from.** `harvest constraints` reads completed cycles
   (D-69), and a repository adopted with existing code has none — so on the day it most wants rules it
   gets the empty form. Three paths, none chosen. *The interview that already exists*: §9 has `init` ask
   what matters and propose a `LOC_` set from the answers, which is the only honest source on day one,
   and the cheap reconciliation is for the file to land empty **unless** the interview produced
   something. *The profile's rules as a menu*: an adopted solution runs `standard: existing`, so `PRO_`
   conventions do not apply to it, and "which of these do you want as `LOC_` for new work" beats a blank
   page and costs nothing — every item was already argued by somebody. *Evidence-sourced questions,
   never evidence-sourced rules*: §9 rightly refuses to read the repository to decide what to forbid,
   but reading it to ask a better question is a different act — *"there are forty suppressions of CA1062
   here; do you want a rule about null-checking at boundaries?"* leaves the person deciding, which is the
   line §9 actually draws. Open because the choice is between three defensible shapes rather than
   because the gap is in doubt.
9. **Whether a theme is per solution or shared across them.** D-71 ships it per solution, at
   `.sdlc/theme.json`. A design system shared by several solutions is the obvious case for the other
   answer, and it is a profile question rather than a solution one: a profile already carries the
   conventions new work follows, and a shared register would sit beside them. Nothing blocks it; no
   solution has wanted it yet.

10. **Nothing judges a verify document's open region — closed, as a chain check.** `CON_14` binds an
    intent, a spec and a plan, so a verify could record a criterion as a limit of the proof rather than
    adjudicate it unmet and still hold the chain. §7.2 refuses a constraint for a question a parser
    decides, so it became a `verify-chain` check: every spec criterion is adjudicated in `Criteria`
    (§13). Exercised against a real cycle's five-criterion spec in both directions. What remains open
    is narrower and belongs to `CON_14` rather than here: the region is still unjudged on a verify for
    anything that is **not** a criterion, and whether that wants a rule is undecided — nobody has seen
    it abused.

11. **Which readers run on which rounds, on which model, and with what evidence.** **Partly answered:** a perspective reads a cycle's first verify round and no later one (D-164), and the block every reader shares is cached (D-163); the model and the effort still wait for what `usage.json` records. Every reader runs on
    every round at the session's model and effort, and every verify reader gets the whole diff. In one
    solution the perspective readers cost two thirds of the readers' spend and raised two blockers in
    about 560 findings. Three narrowings are candidates: perspectives on the first and the
    clean-candidate round, and on any round where one holds an open blocker; a verify perspective given
    the hunks for its own files; and a cheaper model or effort for the perspectives and the reconciler.
    Each changes who reads what, so each waits for what `usage.json` records (D-121), and the last for a
    replay of past readers' prompts, which are still in the transcripts, rather than a trial on a live
    cycle.

---

## 20. Decisions

Ids are a monotonic sequence of their own, separate from `CON_nn`: a constraint judges an artifact, a
decision explains the framework. Assigned once, never reused. **A reversed decision is superseded by
a new id rather than edited**, so a commit citing `D-14` still means what it meant. **An entry whose
reasoning stands while a fact inside it has gone stale is corrected and dated instead** — a different
act, and D-73 says which is which and why confusing them puts a live decision out of force.

**This is reference material, not reading.** Most of this document, so the way in is a lookup rather
than the top. The count is deliberately not stated here — it drifts every time an entry is added, which
is why the readme does not state it either; D-44 carries the proportion and what it costs. `AGENTS.md` carries the two commands; in short, a section's
trailing `(D-nn)` marker answers "what constrains this", and an entry's `Governs` answers the reverse.
**Read `Rejected` first when proposing something** — it is where the alternative you are reaching for
has usually already been weighed, which is the whole reason the field exists.

**The record shape, which a test holds.** Every entry carries `Governs`, `Why` and `Rejected`. The
**heading is the decision** — `**Decision.**` is an optional elaboration for the entries whose heading
cannot carry it, and restating a heading under it would be a line of nothing. `Rejected` is half the
value: in six months the question is not "why this" but "why not that".

**`Rejected` is never omitted, and "nothing" is a real answer.** An absent field cannot be told apart
from an unwritten one, so an entry that genuinely foreclosed nothing says so and says why it is here
anyway. That makes the test below mechanical rather than a judgement, and it is how the two entries
that foreclose nothing — D-12 and D-20 — are visible as what they are instead of looking unfinished.

**Why `Governs` is required.** It went missing from every entry once, and the appendix became
something you could only enter from the front — which is most of what makes a long one feel
unmanageable, and why a reader who had a `D-nn` and a question had to read until they found it.

**What earns an id: foreclosing an alternative somebody would otherwise reach for.** An entry whose
`Rejected` is empty is not a decision, it is a section of §1–18 in the wrong place — the sections
state what is true, and this explains why the alternatives are not. The test is deliberately about
the alternative rather than the importance: a small choice that closes a road worth closing belongs
here, and a large truth nobody would argue with does not.

**And what does not earn one: the consequence of a decision already recorded.** Removing something a
previous entry had already made vestigial is that entry taking effect, not a new decision; it goes in
the commit message and in whichever section described the thing. An id restating another id's
reasoning is a second place the truth lives, and the one that goes stale is the one somebody trusts.

The full working-through — what the previous draft said, how each contradiction was found, and the
code each decision changes — is in commit `adf15cc`.

### D-01 — Side research and evaluation run in a new process

**Governs:** §2.5

**Why.** Research returns an answer and should not leave its search behind. An evaluation must not
have seen the thing it judges being made.

**Rejected.** Subagents for interrogation: better ergonomics on one host, two code paths for the most
important skill. In-process self-judgement in the healing loop: removes the only thing independence
buys.

### D-02 — Constraints bind an artifact's body; its open region is the compliant exit

**Governs:** §5.4

**Why.** `CON_02` forbids an intent *stating as settled fact* a figure nobody measured — so an item
recorded as an open question satisfies it rather than overriding it. `CON_04` forbids leaving an
intent's *stated outcomes* uncovered, and an open question is not a stated outcome. So clean-to-advance
**stays**: an unresolvable item moves to the open region, and that is the fix.

**Rejected.** Advancing on a round merely existing; a pre-gate acceptance record, which is a second
gate under another name; requiring a clean round only of the spec and plan.

### D-03 — An open item must be one nobody can resolve yet

**Governs:** §4.3, §7.5

**Why.** `D-02` makes the open region a legitimate exit, which makes it an exploitable one: an agent
can empty the body into it and satisfy every constraint by asserting nothing. `CON_14` is the only
control, and no hook can decide it.

**Rejected.** Capping the number of open items — a number nobody chose. Leaving it ungoverned — a
person reading a body with nothing in it has nothing to object to.

### D-04 — The plan gate is about dependency, not the absence of open items

**Governs:** §5.4

**Why.** A hard no-open-items rule would have blocked the trial cycle, whose plan carried limits
citing two open intent questions, was approved, built, and shipped working software. False positives
on a gate are what make a team route around it.

**Rejected.** "No blockers *or* open items at plan": blocks cycles that are fine, for a property the
existing constraints already deliver through `D-05`.

### D-05 — The spec disposes of every intent open item

**Governs:** §5.4

**Why.** The check it replaces — every intent statement maps to a criterion — cannot exist, because
`CON_04` is in the library only on the grounds that no hook can decide coverage. Disposal is a
different question: *presence*, which a parser decides.

**Rejected.** Keeping the coverage check and removing `CON_04`; keeping both, which `CON_11` exists to
prevent.

### D-06 — An artifact section earns its place by having a consumer

**Governs:** §4.2

**Why.** Decoration costs attention at every interrogation. Same test the library applies to itself,
pointed at structure.

**Applied.** `Who` dropped — no consumer of any kind, and `Problem` now carries who has it. `Order`
folded into `Files`, with the ordering *reasoning* preserved there rather than lost. `Risk` kept — the
person at the gate is a real consumer. `Done looks like` renamed `Wanted outcomes`, because it is
`CON_04`'s left-hand side and cannot move to the spec, but the old name read as a spec concern.

**Rejected.** Dropping `Risk` as unused. Giving `Risk` a constraint, which would be admissible and is
deferred until the practice settles.

### D-07, D-07a — An artifact is an envelope carrying a body

**Governs:** §4.1

**Why.** It makes the governance rule one sentence, gives a durable test for where a future field
goes, and puts the seam in the code where an envelope reader can be artifact-agnostic. It also
removes a duplication the schemas would carry: iteration 3 had four schemas each restating the common
frontmatter, which is `CON_09` pointed at schemas.

**The audit that corrected it.** The first version named "id, upstream reference, framework version"
— which described no artifact that existed. The trial's common part was a cycle id under two
different names. The upstream *reference* is dropped: not universal, since the intent has none, and
derivable, since the chain order is fixed.

**`type` and `tier` go in the body**, and that killed a proposed `metadata` bag — both candidates for
it turned out to be *claims* rather than bookkeeping, and a claim in the envelope escapes the
constraints. Three further reasons against a bag: it defeats the schema, which v03 set
`additionalProperties: false` on deliberately; it institutionalises what `D-06` removes; and "custom"
names no owner.

**Deferred, with its shape recorded:** a team will want to stamp a ticket number on every artifact,
and the answer is a **declared extension** — the solution declares which extra keys it carries and
the schema validates against the declaration. Same pattern as `LOC_nn`. Not built: a mechanism with
no user is how a bag gets built badly later.

**Rejected.** A `metadata` bag for per-solution fields: it defeats the schema's closed envelope,
institutionalises what D-06 removes, names no owner, and both candidates for it turned out to be
claims rather than bookkeeping — a claim in the envelope escapes the constraints. An upstream
reference in the envelope: not universal, since the intent has none, and derivable, since the chain
order is fixed. `type` and `tier` in the envelope rather than the body, for the same reason as the
bag. A declared extension is **deferred rather than rejected**: a solution declaring which extra keys
it carries, validated against the declaration, is the right shape for the ticket number a team will
eventually want, and a mechanism with no user is how a bag gets built badly later.

**The risk to watch.** Naming a pattern invites stretching it, into an envelope carrying fields that
are uniform only because somebody forced them. The test is the guard, not the pattern's gravity.

### D-08, D-08a — The open region is `## Open`, on every artifact

**Governs:** §4.3

**Why.** A three-name mapping is free for the gate and not free for the interrogation skill, which is
a model reading a prompt. Its failure has two directions: a finding raised about something correctly
recorded as open (annoying, self-correcting), or **a section in the body going unjudged** (silent, and
the exact failure the design prevents). And the three names bought less than they appeared to — the
information is in the entries, which already declare their own kind.

**Kept as `Open`** after exploring alternatives. `Cannot settle` and `Unsettled` resist backlog
content better, because they force the author to assert impossibility — the trick that made v03's
`Cannot prove` a good name. `Open` was kept for brevity, and the cost is accepted: `CON_14` does the
work the name does not.

**Rejected.** `Open questions` — two of three entry kinds are not questions. `Unresolved` — implies it
could have been resolved. `Deferred` — implies a later, which evidence limits do not have. `Limits` —
collides with `Must not change` and with "constraints".

### D-09 — `solution.md` is protected, and a profile change is drafted

**Governs:** §5.3

**Superseded in part by D-76.** No solution records a profile, so there is no profile change to draft
and `draft profile` is gone. What this entry is about — the file is protected whole, and a tool drafts
what belongs in it — stands, and `draft solution` (D-62) is the drafter.

**Why.** `origin` is a historical fact that must never change and `profile` is a choice revisited
rarely, so protecting both costs one manual line per migration. The alternatives either expose
`origin` or introduce the framework's **first conditional hook rule**, which is where a bypass would
live. Every hook rule staying absolute means the whole rule set states in one sentence.

**And it completes a pattern.** The protected files follow one rule — a tool never writes them, a tool
drafts what to put in them — so it is **one verb, not a command each**. **Corrected 2026-10-09:** this
said five files and four commands, which was the set when it was written; D-67 and D-70 made it six
files and five drafting commands, and two of the six are proposed rather than drafted (D-69, D-70).
§5.3 owns both counts. The pattern is what this entry is about and it is unchanged by the arithmetic.

**Rejected.** Per-key protection: the hook sees a path, never a before-and-after. Leaving it
unprotected: makes `origin` agent-rewritable. Splitting into two files.

### D-10 — Opening a cycle claims its id, and the filesystem decides the collision

**Governs:** §15.2, §16

**Why.** The claim that an existing directory catches a collision was false, because at allocation
there was no directory. Claiming the id as it is allocated **is** the check, and the filesystem makes
that atomic.

**Corrected 2026-10-09.** The decision stands and so does its reasoning; two facts in it did not.

*The mechanism.* This entry said *"Creating it **is** the check"*, and creating a directory cannot be:
`Directory.CreateDirectory` succeeds on a directory that is already there, so it has no failure to
collide on. The claim is a `.opened` marker opened with `FileMode.CreateNew`, which throws when the file
exists — one atomic operation the filesystem decides, which is what this decision always asked for. The
directory is created first and harmlessly; an existing one is not the collision, the claim is.

*The component.* The heading said the **intent skill** creates the directory. `sdlc new` does, and the
intent skill runs it (§15.2). The heading is corrected because §20 makes the heading the decision, and a
heading naming a mechanism that cannot work is the worst place in the entry for it to sit.

The `Rejected` list gained the option that was actually taken and had to be undone — see below. §16 owns
the marker and is now named in `Governs`.

**Rejected.** Deleting the claim, which leaves a collision to surface as a confusing merge. Checking
without creating, which leaves a race. **Creating the directory and treating that as the claim** —
which is what shipped for a while and is equally racy by a different route: it cannot fail on an
existing directory, so two cycles opened in the same second both proceed and write into one. That it
read as satisfying this entry is the reason the correction above exists.

### D-11 — A refusal is drafted too

**Governs:** §5.3

**Why.** Rejecting is what a person does when they are least inclined to look up a format. Giving help
to the easy case and withholding it from the hard one is the asymmetry people resent.

**Rejected.** Leaving refusals hand-written. Dropping `denied` and keeping two states, which loses the
difference between "fix this and come back" and "no, not this way".

### D-12 — `SolutionFileName` becomes `SolutionConstraintsFileName`

**Governs:** §11.3

**Why.** The constant meant *the solution's constraints file* and read as *the solution file*, and
`D-09` puts `solution.md` in the same code path — so the next person picks the wrong constant out of
autocomplete and the hook guards the wrong file.

**Rejected.** Nothing — a rename with one correct answer, recorded because the collision it avoids is
invisible once the name is right, and a future reader shortening it back would reintroduce it.

### D-13 — Evidence is normalised at the boundary

**Governs:** §4.5

**Superseded in part by D-92.** The original output is still kept beside the summary while a build runs;
it is no longer committed. The pipeline publishes it.

**Why.** **The gate must not know about test platforms.** Reading evidence natively would put a `.trx`
parser inside the gate, then a JUnit parser beside it, and the thing that owns *process* constraints
starts owning *file formats*. Normalising in the build step puts the stack-specific part where the
stack already is. Keeping the original alongside the summary means `CON_08` is satisfied by both.

**Rejected.** Roles with a per-profile reader in the gate. Narrowing §6.2's neutrality claim to the
constraint text only, which reduces "swappable" to "swappable within .NET". Deferring because both
profiles are .NET.

### D-14 — `verify-chain` checks the comparison in both directions

**Governs:** nothing — superseded by D-15.

**Why.** It made the declared-versus-changed comparison a gate in both directions: an undeclared file
in the diff and a declared file left untouched would each fail the chain.

**Superseded by D-15**, which makes the comparison a signal rather than a gate — the reasoning is
there. Kept because a decision is superseded, never edited, so a commit citing this id still means
what it meant.

**Rejected.** Recorded under D-15, which carries both this decision's alternatives and its own.

### D-15 — The declared-versus-changed comparison is a signal, not a gate

**Governs:** §7.7, §13

**Why.** `CON_07` already says the file set is not its job — *"the file set is mechanical and a hook
already enforces it. Creep **inside** an approved file passes that hook"* — so the constraint exists
*because* the comparison cannot see inside a file, and the comparison was never load-bearing for
scope creep.

**The quotation above is revision 1, and half of it was not true.** No hook ever enforced the declared
file set; the clause was corrected in `CON_07.2`, which says the set is reported as a signal at the
gate rather than enforced anywhere. It is left here as it was read, because this is the wording the
decision was taken against and replacing it would make the record describe a conversation nobody had.
The decision survives the correction and is strengthened by it: the half that was load-bearing — that
creep inside a declared file is invisible to the comparison — is the half that was always true, and
the false half was an argument for the comparison being *less* than a gate, which is what this decided. And the counterexample dissolves: a plan whose declared file went untouched while every
test passed is an **inadequate proof**, caught by `CON_06` at the plan gate before code existed.

**What blocks instead:** build fails, tests fail, or the proof is not met. Outcome-based rather than
process-based.

**Rejected.** `UNDECLARED` blocking while `UNDELIVERED` does not: a noisy blocker gets routed around,
and all three ways an undeclared file appears show in the pull request diff.

**What it gives up.** The claim *"no file reached this change without a reviewer"* moves from the
non-bypassable layer to the hook, so a human hand-editing an undeclared file lands it with a note.
And wide claims over-serialise cycles in `batch-build` that did not need ordering — a performance
cost, self-correcting.

### D-16 — There is no `design` skill

**Governs:** §18

**Why.** The separate commands are where a person decides to proceed, not code organisation. Even a
combined skill interviewing at every stage removes the moment you stop, read the intent, and *choose*
to go on. Human-in-the-loop is not only "was a person asked" but "did a person decide to continue".

**Rejected.** A chained orchestrator that interrogates between stages — which would preserve every
constraint, and was rejected on the decision points rather than the constraints.

### D-17 — `steer` re-runs the chain from an existing intent and spec

**Governs:** §2.6, §3.2

**Superseded in part by D-141.** An intent alone now takes a correction in words, which before the spec may
change *what* as well as *how*. What stands: once a spec exists, steering edits rather than regenerates and carries
the change down.

**Why.** The correct path by hand is expensive enough that people will not pay it, so steering ends up
in conversation where it is lost. **A path so costly that it pushes information out of the system is
worse than no path.** `steer` keeps the correct path and makes it affordable — compliance gets
cheaper and no constraint loosens.

**Rejected.** A `steering.md` input file, which this makes unnecessary and which would need six
answers of its own. An `advice` finding alone: it needs an artifact to attach to, and the scenario is
steering arriving before a plan exists. A proposed implementation in the spec: its criteria must
derive from the intent, so a proposal appearing there derives from nothing, which `CON_05` forbids.

**Since D-97**, steering also takes in or declines suggestions a reader raised, by id. It is still not a
way to add a new outcome nobody raised.

### D-18 — A stage skill refuses when its artifact exists, and names what you meant

**Governs:** §15.1

**Why.** Typing `intent <id>` must never silently overwrite an intent. A refusal that teaches the
right command adds nothing and removes a destructive mode.

**Rejected.** A `--force` or `--rerun` flag on the stage skill: a second way to do what `interrogate`
already does, and the one people type is the one that drifts. Overwriting silently, which is the
behaviour a flag would eventually be added to restore.

### D-19 — `reopen` is a fourth decision, and it is how a wrong plan is recovered

**Governs:** §5.2

**Why.** Without it a wrong plan has no legal move: `remediate` may not edit a planning document,
`refine` refuses once approved, and the plan is hash-locked — so `remediate` could only keep trying to
make wrong code satisfy a wrong plan until it escalates. It also gives the design its symmetry: code
failures are capped because an unbounded fix-verify loop burns tokens unwatched; artifact failures are
not.

**Rejected.** Abandoning and starting over, which throws away an intent and spec that are probably
fine. Letting `remediate` edit the plan — the inversion §2.4 exists to prevent. Hand-editing and
relying on the hash mismatch, which leaves no record of why.

### D-20 — Each skill's preconditions are stated in one table

**Governs:** §15.1

**Why.** Its absence is what lets a skill quietly check the wrong precondition. Drafting it surfaced
two rules nobody had written: `spec` and `plan` refuse on an existing artifact, and `refine` refuses
on an approved cycle.

**Rejected.** Nothing — no alternative was weighed, because the table is the statement of a rule
rather than a choice between two. §15.1 is where that rule now lives, and this entry records only
that writing it down was what found the two missing preconditions.

### D-21 — A findings round records the upstream hash it judged against

**Governs:** §6.2

**Why.** The approval proves *these three documents were approved*, not *the spec was derived from
this intent*. So an intent edited after a clean spec leaves a spec derived from an intent that no
longer exists, with every hash matching on disk. And it is not hypothetical — `D-17` is the mechanism
that creates it.

**Why on the round rather than in the frontmatter**, which was the original proposal: a hash in the
spec's frontmatter would be written by the spec skill and not updated by a person hand-editing, so it
could be stale *and wrong*; the round is written by the interrogation, which just read both. It also
describes the thing that goes stale — the judgement — and makes `D-02` compute staleness for nothing.

**Rejected.** The upstream hash in the downstream artifact's frontmatter, for the reason above: it is
written by the skill that cannot see a later hand-edit, so it can be stale and wrong at once, which is
worse than absent. Recomputing staleness at the gate from the documents alone: it cannot say what a
round *judged*, only what the files are now.

### D-22 — `batch-build` completes cycles; `pr` pushes

**Governs:** §10.1

**Superseded in part by D-187.** `batch-build` is gone: completing cycles is the unattended `/sdlc:build`'s. What stands: building means verifying, and `pr` is what pushes.

**Why.** One word carried two meanings. And "successes" implies success is determined, so
`batch-build` must **verify** as well as build — a batch that cannot say which cycles succeeded cannot
open pull requests for the ones that did.

**Rejected.** `batch-build` pushing, which makes an unattended run reach the remote. Building without
verifying, which leaves "success" undefined.

### D-23 — `pr --all` sweeps every completed cycle, with one confirmation

**Governs:** §10.3

**Superseded in part by D-85.** The factory opens a **draft** pull request for a `blocked` or
`escalated` cycle, which the last rejected option below foreclosed. `pr --all` by hand still opens one
only for `passed`, and the check still refuses any chain that did not pass.

**Why.** A batch of eight that completes and then needs eight manual invocations is a batch whose
value evaporates at the last step. One confirmation before the first push, because a pull request is
reversible but **outward-facing** — and printing the list also covers the surprise that every
`passed` cycle is eligible, including one from last week.

**Rejected.** Per-cycle confirmation. No confirmation. Opening one for a `blocked` cycle with a warning
— the verdict is the only thing between unattended building and unreviewed work reaching a pull request.

### D-24 — `batch-build --pr` composes the two; plain `batch-build` stops at completion

**Governs:** §10.3

**Superseded in part by D-187.** There is no `batch-build` and no `--pr`: a build always ends at a pull request when there is a remote.

**Amended by D-178.** For one cycle, saying *build it* is the confirmation: the hand-back before it says the build
opens the pull request.

**Why.** A pull request is not a new decision: the approval already said *this plan is agreed, build it*,
and a pull request **requests** review rather than committing anything. So the confirmation is about
**volume** rather than permission. A flag rather than the default, because the composed form touches
the remote and the plain one does not.

**Rejected.** Opening one by default. A confirmation per cycle inside an unattended run. No confirmation
at all — defensible, and rejected because volume is a real cost somebody should have chosen.

### D-25 — There is no `split` skill, and no `after` ordering

**Governs:** §3.1, §18

**Superseded in part by D-125.** The read-only advisor deferred below has returned, as `intent`'s slicing,
with the definition of a piece this entry did not have. What stands: there is no `split` skill, nothing is
cut unattended, and no cycle carries an `after` field — what waits is a successor, which is not a cycle.

**Why.** v03 reached the same conclusion: splitting is a scoping decision that belongs to a person,
and *"auto-splitting without dependency ordering produces cycles that cannot be built in isolation,
which is worse than one large cycle that at least builds."* `after` was introduced **specifically to
supply that missing concept** — machinery built to enable a feature whose value was never
established, which is `D-06`'s test pointed at a skill.

**The risk this leaves open.** Nothing pushes back on a sixty-file plan, and v03's argument still
holds: *"a plan touching sixty files across five features cannot be meaningfully read, so approval
degrades into signing."* Partially mitigated by `tier`, which signposts reversibility.

**Rejected.** A `split` skill that cuts an intent into cycles: splitting is a scoping decision that
belongs to a person, and auto-splitting without dependency ordering produces cycles that cannot be
built in isolation — worse than one large cycle that at least builds. An `after` field ordering
cycles: machinery built to supply the concept auto-splitting was missing, which is D-06's test
pointed at a skill rather than at an artifact section.

**What could return without the costs.** A **read-only advisor** that proposes how to cut an intent and
writes nothing. It creates no cycles, so it cannot create cycles that will not build. Deferred rather
than rejected.

### D-26 — The command line is the mechanism; MCP is a later surface

**Governs:** §2.2, §15.2

**Why.** Two reasons, the second of which decides it. A pipeline and a git hook **cannot speak MCP**,
so the command line must exist regardless. And **MCP cannot deliver `D-01`'s independence for
interrogation**: a tool runs in its own process, but the model calling it is the same session, so
either the tool judges — needing its own model calls, credentials and bill — or the calling model
judges, which is the session that wrote the artifact grading its own homework. **A tool call hands
data to the reader you already have; a new process creates a new reader.**

This is specific to interrogation. Everything else the gate does is deterministic, and MCP would serve
it fine — which makes it a convenience over commands that must exist anyway.

**Rejected.** MCP as the mechanism. Both with no precedence, which was the contradiction. Dropping MCP
entirely, which loses a real future benefit for a sentence's cost.

### D-27 — A blocking finding cannot be waived, by any mechanism

**Governs:** §5.3, §6.1, §18

**Why.** `D-02` had already made the waiver vestigial: acceptance existed because some blockers
appeared to have no legal exit, and once every blocker has one, no legitimate case for waiving remains.
**And the exit does not launder bad work** — a criterion whose proof cannot reach it is recorded under
`Open`, so `CON_06` is satisfied, and then **verify still blocks** because every criterion must map to
a passing test. The exit moves *where* a problem is caught, never *whether*. Some blockers have no
open-region exit and must simply be fixed.

**`CON_10` rebinds rather than retiring.** Its forbids clause applies exactly to a gate refusal's
reason, which the ledger already requires.

**Rejected.** An `accepted_findings` field on the approval, which is what this removes: it made a
blocking finding waivable by the one act the chain exists to constrain. A severity between blocking
and suggestion to hold "blocking but allowed" — the same waiver with a different name, and D-30
removes the third severity for its own reasons. Retiring `CON_10` along with acceptance: its rule
about a refusal's reason survives the subject it was written for.

### D-28 — `init` has three modes, and the protected set defines what update may touch

**Governs:** §9

**Why.** `init` refusing when `.sdlc/` exists was correct while nothing needed refreshing, and it
leaves a solution's scaffolding to rot across framework versions with nothing to fix it. **Update
needs no list of exclusions: it updates what it owns.**

**Rejected.** `init` refusing outright when `.sdlc/` exists, which is what it did: correct while
nothing needed refreshing, and it leaves a solution's scaffolding to rot across framework versions
with nothing able to fix it. A list of what update may touch: a list is a second place the truth
lives, and the protected set already answers the question from the other side.

**Superseded in part by D-40.** This entry defined what update owns as everything not protected, which
is a file-level rule and was true only while every unprotected file was one the framework had named.
Two were not — `.claude/settings.json` is the host's and the team's, and `pull-request.yml` is a name a
repository plausibly already uses — so adoption destroyed both. D-40 is the ownership rule; the three
modes and the reasoning for them are unchanged.

It also closes part of the maintenance gap — when the framework version moves, something now updates
a solution's scaffolding. The judgement half, proposing changes to constraints and the tech stack,
remains open.

### D-29 — The interrogate-refine loop is a mode of each stage skill

**Governs:** §3

**Reversed by D-188.** The loop is the playbook's that drives a stage; the stage writes its document and nothing else.

**Why.** `D-02` requires a clean round to advance, so the stage that must reach one is the stage that
should run the loop. And `D-16` is satisfied, because the loop stops on convergence and **hands back
rather than claiming to be done** — so the decision to keep interrogating stays the person's.

**Rejected.** A named skill of its own: an eighteenth entry and a second way to invoke one loop.

### D-30 — There are two severities, not three

**Governs:** §5.3

**Decision.** A finding is `blocking` or a `suggestion`. The third value, for an improvement that
violates nothing and cites nothing, is removed. A citation is required on a blocking finding and
optional on a suggestion, so an uncited non-blocking finding is already a suggestion.

**Why.** It had no behaviour of its own — nothing read the distinction, and nothing could, because the
only rule about citation already draws the line at blocking. Its other purpose was a home for human
steering, which `D-17` reassigned to the intent's `Fixed decisions`, where a reviewer meets it at the
gate rather than in a findings file.

**Rejected.** Requiring a citation on suggestions, which would have earned the third tier its place
back. It makes the cheap finding expensive, and the trial's two suggestions — that `dotnet test` did
not run the suite, and that a criterion's proof rested on a substituted source — were both
substantive without a constraint to hang on.

### D-31 — The envelope is an allowlist, and an undeclared key or section is a violation

**Governs:** §4.1

**Decision.** Two frontmatter keys — `framework_version` and `cycle` — plus one section, `## Open`. **Corrected
2026-11-13:** one key, `cycle`; `framework_version` is retired (D-160).
Everything else in the file is body. A key or section the artifact does not declare is a schema
violation, not a tolerated extra. `verify`'s body is one section, `Criteria`, plus an `outcome` key;
its findings are data in `findings/verify.rN.json` like every other artifact's. **Corrected 2026-10-25:**
that file is now `findings/verify.json`, one ledger for every round (D-107).

**Why.** Writing it as an allowlist rather than as "the envelope holds these, the body holds the rest"
is what makes `D-07a` enforceable instead of merely intended. `D-07a` rejected a `metadata` bag
because a claim in the envelope escapes the constraints — and that only holds if the envelope cannot
grow. Naming the body parts and leaving the envelope open would let the next universal-looking field
in through the side the constraints do not reach.

Rejecting an undeclared key is the same argument as `D-06` pointed at the schema: a field nothing
declared is a field nothing reads, and v03 set `additionalProperties: false` deliberately. `D-07a`
already recorded the escape hatch this needs — a **declared extension**, where the solution says which
extra keys it carries and the schema validates against the declaration — and until that exists, extra
is wrong rather than ignored.

**Rejected.** Warning on an undeclared key instead of failing: the warning is read once and the key
stays forever. Allowing unknown sections while policing keys, which splits one rule into two with no
reason a reader could reconstruct.

### D-32 — The Azure DevOps adapter ships unexercised, and says so

**Governs:** §13

**Amended by D-161:** the `az repos pr create` path has since run, on a real solution, and the pr skill says what it
needed rather than that it is untried.

**Decision.** The Azure Pipelines template and the `az repos pr create` path ship without ever having
run against a real Azure DevOps server. The template itself carries a note saying so, and §13 and the
README say it too. No second trial repository is created and the trial repository gets no Azure DevOps remote.

**Why.** It is one pipeline file and one command invocation, the failure is loud and immediate, and
nothing else in the framework depends on either. Against that, a second trial repository is a thing to
keep alive, keep credentialed and keep in step with the first — and the cost of one person hitting a
broken pipeline once is smaller than the cost of maintaining a repository nobody uses for anything else.

**What makes this honest rather than a shortcut.** The note is in the generated file, not only in the
concept. §2.1's rule is that a thing which appears enforced and is not is worse than one that never
pretended, and a pipeline nobody has run is exactly that shape: it looks like a gate. So the first
person to adopt on Azure DevOps reads, in their own repository, that this path is untried.

**Rejected.** Giving the trial repository an Azure DevOps remote as well as its GitHub one — declined once
already, and it makes the trial repository answer to two platforms when its job is exercising the
cycle. A throwaway Azure DevOps project — the same maintenance in a form nobody owns. Dropping the
Azure DevOps template until it can be tested, which would make the private half of the stack, where
the work actually lives, the half with no pipeline.

### D-33 — The default profile is carried by the binary; every other profile is a package

**Governs:** §11.5

**Decision.** `dotnet-default` ships inside the gate binary, as the pipeline templates already do, and
`init` writes its files directly. The NuGet mechanism in §11.5 stands for every other profile — a
private house profile, a profile for another stack — and those are restorable and versioned on their
own cadence.

**Superseded in part by D-68.** This entry drew the line at the *default* profile, which was the whole
of the embedded set when it was written. D-68 ships a second embedded profile, `ml-tensorflow`, so
"every other profile is a package" is no longer true as stated — what survives is the reasoning, which
is about a restore that can fail rather than about which profile is which: a profile adoption depends on
cannot need a feed. The package mechanism stays open and has no user yet. §11.5 carries the current
rule.

**Why.** The two halves of a profile reach a solution differently and only one of them can be a
package today. Prose defaults are *extracted and injected* into a plan, because a session inside a
governed solution cannot read a file that lives in the plugin. But `.editorconfig`,
`Directory.Build.props`, `Directory.Packages.props`, `global.json` and a `BannedSymbols.txt` have to
physically land in the repository — the first four at adoption, the ban list with the skeleton — and
there is no published feed, as the README says.
A default profile that needed a restore would make `sdlc init` a first command that can fail on a
machine with no feed configured, for the one profile every solution starts from.

**What it costs.** A change to `dotnet-default` is a release of the binary rather than of a package,
so the default cannot move independently of the gate. That is the right way round: the default is what
every solution starts from, so it should move rarely and in step with the thing that reads it. A
profile wanting its own cadence is precisely the case the package mechanism exists for, and it keeps
that case open rather than closing it.

**Rejected.** *Profiles are packages, including the default* — §11.5 as written, and it cannot be
built today: no feed exists, and adoption would acquire a failure mode in its first command. *Templates
in the binary, full stop* — simpler, and it closes the door on a private profile with its own release
cycle, which is the whole reason the private half exists. *A profile as a git submodule or a cloned
directory* — no versioning, and it puts a network dependency in the same place while being harder to
reason about than a package.

**The honest part.** §11.5 claimed something untrue, and the claim was load-bearing: it is what made
the profile package look like the next thing to build. Writing the files from the binary is what
actually unblocks `init` scaffolding a solution, which is what every stated convention — sealed types,
an internal data context, validation through the pipeline, one way out of an error boundary — needs in
order to be enforced by anything.

### D-34 — `dotnet-default` references the kernel

**Governs:** §11.3

**Decision.** The public profile takes `MofonCode.Core`, so a scaffolded solution gets the operation
shape of §11.3.1 and a reference slice written in it.

**Why.** The package is MIT and on nuget.org, published by trusted publishing from its own repository,
so nothing about taking it needs credentials or a private feed — which is what an earlier draft assumed
and got wrong. And the shape it enables is the framework's own settled convention rather than a house
preference: a public profile that shipped the analyzer policy and the fitness functions but not the
shape would leave the most effective lever unbuilt, because an agent copies the code beside it far more
reliably than it follows an instruction.

**What it costs, and it is a real cost.** Someone adopting the public plugin acquires a dependency on a
pre-1.0 package that this team controls and versions, and inherits its breaking changes. Three things
make that acceptable rather than merely convenient: the package is pinned at adoption rather than
floated, its public surface is now listed and a change to it fails that package's own suite, and it
depends on nothing but FluentResults and the `Microsoft.Extensions.*.Abstractions` — so it decides no
data story and no hosting story on a consumer's behalf.

**Rejected.** *A kernel-free public profile*, whose reference slice would return `Result` without a
mediator — honest, and it demotes §11.3.1 from the framework's shape to one house's, which is not what
it is. *Vendoring the mediator into each scaffolded solution as source* — no versioning, no fixes, and
four files every consumer then owns and must maintain. *Publishing a second, differently-named kernel
for public use* — the same code under two names, which is the kind of duplication that diverges.

**What this makes honest.** §11.3 claimed the kernel was private and the shape was house-specific. Both
were false, and the first caused the second — the belief that the shape could not be public is what
made a kernel-free scaffold look necessary.

### D-35 — `init` writes no code; the solution comes from an approved plan

**Governs:** §9, §15.2

**Superseded in part by D-76.** The table below puts the build settings at adoption. They are written
by `sdlc scaffold` now, with the skeleton, because adoption is no longer told what a solution is built
from. The line this entry draws — adoption writes no code — is unchanged.

**Decision.** Adoption writes the governance and the files that constrain how code is written, and
stops there. The solution file, the projects, the architecture test project and the reference slice
are written by `sdlc scaffold <id>`, which refuses unless `gate` would let that cycle build — so the
first code in a repository arrives behind an intent, a spec, a plan and an approval, like every line
after it.

**Why.** Adoption had briefly written the whole solution, which made the scaffold the only code in a
governed repository with no chain behind it. The headline promise is *a person approves a plan before
code exists*; an adoption that writes a project and commits it exempts itself from the one thing the
design exists to guarantee, and `verify-chain` can re-establish every other line from an approved
plan but not those.

It was also deciding too early. The scaffold fixes project names, a layout and a mediator-based core
before any intent has been written, so a first intent that wants a different shape inherits one
somebody then deletes — and the reference slice's own "delete it once there is real work here" was
admitting that rather than solving it.

**Where the line falls.** Between constraining how code is written and writing it.

| Written at adoption | Written by an approved cycle |
|---|---|
| `.editorconfig`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `tests/Directory.Build.props` | the solution file, the projects, `BannedSymbols.txt`, the architecture tests, the reference slice |

Everything on the left constrains nothing until there is code to constrain, so it carries no decision
a cycle should have taken. Everything on the right *is* the solution.

**`BannedSymbols.txt` is on the right, and this entry said otherwise for as long as it existed.** The
code has always written it with the skeleton; the table above claimed adoption did, and nothing could
fail on the disagreement. The skeleton is where it belongs, by D-36's rule that a ban ships with the
surface it governs: the list carries the bans on `Results` and `TypedResults`, which are a decision
about an Api project that does not exist until the skeleton writes one. The clock bans in the same
file would sit happily on the left, and splitting the list across both moments would mean two writes
to one path where the second only writes what is absent — so the file ships whole, with the surface
that needs most of it.

**Why a command rather than the plan carrying the templates.** A profile's prose defaults reach a plan
by being extracted and injected (§11.5), because a session inside a governed solution cannot read a
file that lives in the plugin. Files are different: transcribing five hundred lines through a plan
invites corruption and proves nothing. So the binary writes them, and the approval is what permits it
— `sdlc scaffold` dispatches the same `ApprovalGate` query the build stage does, which means a plan
declaring those files has already been approved, and the declared-against-changed comparison then
holds the build to it.

**What it costs.** The architecture tests cannot exist at adoption, because their own guard throws
when a scan finds nothing to inspect. They now arrive in the first cycle with the project they police,
which is where an invariant belongs anyway — v03's rule was that an adopted invariant ships with its
architecture test in the same change.

**Rejected.** *Keeping it, with a recorded exemption* — defensible, and it turns the headline promise
into a qualified one that would then have to be qualified in the README too. *An opt-in flag* — the
default would still be a choice nobody made deliberately, and a flag is where the exemption would
quietly live. *A skill that writes the files during the build stage* — the templates live in the
plugin, so the skill would be transcribing them, which is the corruption risk with none of the
benefit.

**What this makes honest.** Nothing in the concept forbade adoption writing code; the contradiction
was with §2's promise rather than with a rule, which is why it survived being built, committed and
verified end to end before anybody noticed. Stated here so the next thing that writes a file at
adoption has a rule to fail against rather than a principle to be weighed against.

### D-36 — a ban ships with the surface it governs, and never alone

**Governs:** §11.4

**Decision.** The profile scaffolds an Api project with exactly one conversion from a `Result` to a
response, bans `Microsoft.AspNetCore.Http.Results` and `TypedResults` outright, and ships two
architecture tests beside them: every endpoint returns `ApiResult<T>`, and the solution declares no
second `IResult`. The four are one change. A profile that bans a response factory without scaffolding
a boundary is shipping a rule that cannot fire.

**Why, measured rather than reasoned.** A banned-API entry naming a symbol the compilation cannot
resolve is reported by **nothing** — no warning, no diagnostic, no hint. A library banning
`T:Totally.Made.Up.Type` builds clean. So the scaffold had no HTTP project, and banning
`Results.Problem` in it would have produced a file that looks enforced and enforces nothing, which is
worse than no file at all.

Three more things came out of testing it rather than reading about it:

- **A bare method name bans nothing, silently.** `M:…Http.Results.Problem` with no signature matches
  no overload. Only the full documentation-comment id does.
- **`Problem` has three overloads in .NET 10**, and a hand-written ban carrying two of them was inert,
  because the one omitted was the one every call site binds to. The framework's own XML docs in the
  reference pack are the only reliable source for the ids.
- **Banning `Results` alone leaves `TypedResults.Problem` compiling**, doing exactly what the ban was
  written to prevent. A ban on one spelling is not a ban on the behaviour.

So the ban is on the **types**, not the methods: it cannot be defeated by an overload nobody listed,
and it also catches `Results.Ok`, which sends a bare payload with no notices for a front end to read.

**Why a fitness function as well.** The ban cannot see an endpoint that returns a domain type
directly — that compiles, calls nothing banned, and sends a payload with no notices and no trace id.
`Every_endpoint_returns_the_envelope` reads the return types, so it holds for spellings nobody has
thought of yet: a hand-set status code, a plain string, a factory a later framework version adds.
Proven by writing such an endpoint, watching the build go green, and watching the rule name it.

**Why the conversion writes its own JSON.** It implements `IResult` and calls `WriteAsJsonAsync`
rather than a framework factory, so the ban needs no exemption for the one place allowed to build a
response. An exemption is where the next leak goes, and a boundary that needed one would not be a
boundary.

**And the ban is itself guarded.** `The_frameworks_response_factories_are_still_banned` reads
`BannedSymbols.txt` and fails when either line is gone, because two lines in a text file can be
deleted in the same commit as the call somebody wanted to make.

**Rejected.** Banning the response factories without scaffolding the Api project: a banned-API entry
naming a symbol the compilation cannot resolve is reported by nothing, so it is a rule that looks
enforced and cannot fire — measured, not reasoned. Shipping the boundary without the ban: the one
conversion becomes a convention, and a second `IResult` arrives the first time somebody is in a hurry.
Shipping either without the two architecture tests: two lines in a text file can be deleted in the
same commit as the call somebody wanted to make. The framework taking the bans itself: `sdlc` is a
command-line binary with no HTTP surface, so the parity rule carries that exemption explicitly.

**What this costs.** The scaffold is four files larger and the profile now takes a position on HTTP,
which an adopted solution with a different boundary will not want — it does not get one: `origin`
decides, as it does for everything else the profile writes. And the framework itself does not take
these two bans, because `sdlc` is a command-line binary with no such surface; the parity rule carries
that exemption explicitly, on the single ground that the surface does not exist here.

### D-37 — The pipeline installs the gate it calls, pinned, and says the feed is not there yet

**Governs:** §13

**Decision.** Both generated pipelines gain one step: `dotnet tool install --global
MofonCode.Sdlc.Cli --version <release>`, placed immediately after the SDK step and before the build.
The version is stamped from `Sdlc.Core.Release.Version`, which is the same `VersionPrefix` the plugin
carries. The step says in the generated file that the package is not on a public feed yet. No tool
manifest is written into an adopted solution.

**Why.** The templates called `sdlc verify-chain` on a runner where nothing had put `sdlc` on the
path. The guarantee is that nothing merges unless the chain holds, and the only thing establishing it
would have reported command-not-found — from the single step a reader trusts most, in a file that
otherwise looks complete. That is §2.1's failure mode reached by omission rather than by design.

**Why pinned.** An unpinned governance tool can change what a repository is judged by between two
runs, with nobody having chosen the new rules. `latest` on an ordinary build tool is a convenience; on
the thing that decides whether a change may merge it is a silent policy change.

**Why before the build.** A gate that cannot be fetched should fail in seconds rather than after a
full build and test run. The pull request stops either way, and the cheaper failure says the same
thing.

**Why it says the feed is not there yet.** It is D-32's rule applied one step earlier. The package is
unpublished, so this install does not resolve, and the person whose first pull request fails on it
reads the generated file rather than this document. Writing no step at all was the quiet version of
the same gap — and the quiet version is the one the whole design is written against.

**Superseded in part by D-131.** The pin moved from the pipeline into a local tool manifest. The global tool
hands each command on to the release that manifest names, which answers the two-spellings objection below.
The package is published to nuget.org. The step this entry added still runs first, and still fails loudly:
it now restores the pinned release instead of installing a version written into the pipeline.

**Rejected.** A tool manifest and `dotnet tool restore`, which is the more idiomatic .NET shape and
pins per solution for developers as well as CI. It changes the local invocation to `dotnet sdlc`,
while every skill, the status panel's next line and every guide say `sdlc` — so
adopting it means one command with two spellings depending on where it is read, or rewriting all of
them. It also adds a file to what adoption writes, which is a larger decision than the one this
closes. Worth revisiting when the package is published, because the pinning argument above is an
argument for a manifest.

Also rejected: leaving the step out and documenting the gap, which is what the guides did before this.
A documented gap in a generated file is still a generated file that looks like a gate.

### D-38 — `Application` is the solutioning layer, and its data access is internal to it

**Governs:** §11.3.1

**Decision.** A scaffolded solution's `src/` holds four projects, each prefixed with the solution's own
name, and exactly one of them can reach data or a third party.

| Project | Holds | Public surface |
|---|---|---|
| `Contracts` | the wire shapes — a response record per operation, a request record for each command that needs a body, and the enums they carry | all of it; that is the whole point of it |
| `Application` | commands, queries, handlers, validators, the `DbContext`, every third-party SDK wrapper | the requests and the registration extension |
| `Api` | endpoints, and the one conversion from a `Result` to a response | nothing; `Program` is internal |
| `Web` | Blazor WebAssembly — shapes queried data, sends commands | nothing |

```
Contracts   -> nothing, and no package reference either
Application -> Contracts
Api         -> Application
Web         -> Contracts
```

**The `DbContext` is `internal` to `Application`, and so is every SDK wrapper.** No other assembly can
query, and none can acquire the ability without a change a rule refuses.

**Why one project rather than an application layer over an infrastructure layer.** The split insures
against swapping the ORM, and that is not the event that happens. Changing the *provider* happens, and
EF already abstracts it, so the layer earns nothing against the real case while charging a project and
an interface per capability against the imaginary one. Worse, it relocates the failure it claims to
prevent: with a port per capability, the uncontrolled surface is the set of ports, and ten developers
under a deadline produce ten ports rather than ten queries.

**Why `internal` rather than a port.** A port is a convention — nothing stops a fortieth method on an
`IOrderStore`, or a second interface reading the same table a different way, which is exactly what a
timeline produces. `internal` is decided by the compiler: no other assembly can query, full stop. The
framework's own rule is that a constraint belongs in the lowest layer that can hold it, and an access
modifier is lower than any test. It is also the reason the operation shape keeps its handler
`private` — the boundary is enforced by what can be named, not by what was agreed.

**Why no repository.** `DbContext` is already a unit of work and `DbSet<T>` is already a repository. A
wrapper over them is a hand-maintained surface strictly worse than the one it hides, and it buys the
swappability that the paragraph above establishes nobody uses.

**Why the front end is WebAssembly, and why that is a decision rather than a solution's choice.** A
same-process front end can inject the mediator and dispatch a command directly, which makes "the UI
holds no business logic" a convention. WebAssembly cannot reference the application project even by
accident, and the reason is concrete rather than architectural: **WASM ships every referenced assembly
to the browser**, so a reference from `Web` to `Application` would download EF Core, the database
provider and every vendor SDK to each client. The access modifiers stop the UI *calling* the data
layer; they do not stop the bytes shipping. That is what `Contracts` exists to prevent.

**What the rules are.** Three, and none of them is a convention. All live in the architecture test
project:

- **the direction rule** — the adjacency above, read from `.csproj` files. It is what stops `Web`
  reaching past the wire into `Application`.
- **the package rule** — only `Application` may reference `Microsoft.EntityFrameworkCore*`, a database
  provider, or a vendor SDK; `Contracts` may reference nothing at all. `internal` stops another project
  *using* the context; this is what stops it declaring a second one. Both are needed, and the second is
  the one somebody reaches for when the first is in the way.
- **the response rule** — every `IRequest<T>` that something outside `Application` can dispatch has
  its `T` declared in `Contracts`, unless `T` belongs to an assembly the solution does not own.
  Without it, the first operation written from muscle memory nests its response in its holder and the
  client cannot see it. The suite already enumerates `IRequest<>` implementations to check that each
  has a registered handler, so this is a few lines on machinery that exists.

  **The two exemptions are the rule, not holes in it, and F-16 is why they exist.** It read "every
  `IRequest<T>`" with no exception, which fails `IRequest<int>` — the assembly is `CoreLib`, and a
  primitive cannot be moved into contracts — and fails the first internal dispatch, which §11.3.1
  makes a nested handler reach for deliberately. A rule that fires on legitimate work is one somebody
  deletes in the cycle it gets in the way of, and deleting this one reopens the gap it exists to close.
  So it asks the two questions that actually decide whether a response crosses a wire: can anything
  outside dispatch the request, and is the type this solution's to place. An `internal` request is the
  declaration that an operation has no wire — the access modifier again, decided by the compiler
  rather than agreed.

None passes vacuously: each enumerates the projects or requests it knows about and asserts a negative
of each, so a repository with no EF reference anywhere still has something to inspect.

**Where a shape lives, and the one existing pattern this changes.**

A response record *is* the wire shape, so it lives in `Contracts`. The query or command stays nested in
its holder, because it is internal to the operation and nothing outside dispatches it. The folders
mirror, so finding a response is mechanical rather than a search:

```
src/<solution>.Contracts/Greetings/GreetResponse.cs
src/<solution>.Application/Greetings/Greet.cs      Query, Validator, Handler, registration
```

**The response is named flatly — `GreetResponse`, not nested in a second `Greet` holder in
`Contracts`.** Nesting it would put two static classes called `Greet` in two namespaces, and the one
file that must name both is the holder, where the ambiguity would land. The asymmetry is deliberate and
the template says so, or somebody tidies it into a collision.

This is a departure from the shape the reference slice teaches — *"the response nests with the query
that produces it"* — and its remarks have to state the new rule rather than leave the old sentence
standing.

**Inbound shapes are asymmetric, for a reason.** A response always has to be shared, because the client
deserialises it. A request often does not: for a query the endpoint binds from route and query string
and constructs the request itself, so no inbound type exists at all. A request record goes in
`Contracts` only when a command carries a body the client has to serialise, and the endpoint maps it to
the command in one line. That mapping can drift like any other, but it exists on a minority of
operations rather than all of them, and a field missed there surfaces as a validation failure rather
than as silence.

**What it costs, stated plainly.**

- **`internal` buys "only this project", not "only one way".** Two hundred handlers touching
  `DbContext` directly is the same failure at a smaller radius, with one team and one review surface
  instead of several. No layer fixes that; a convention about where queries are composed might, and it
  is not decided here.
- **The wire shape and the handler's response are one type.** Renaming a field is a breaking change to
  the client, and there is no seam at which to version one without the other. This is the cost of
  rejecting a mapping layer, and the condition that would reverse it is named under `Rejected`.
- **An operation is two files rather than one.** Every decision, rule and line of logic stays in the
  holder; what leaves is a flat record's field list. Reading one file still says what the operation
  does.
- **The registration extension takes an options delegate.** `Program` cannot name an internal
  `DbContext`, so registration moves inside the project that owns the schema — which is also what keeps
  the connection string there. The services file must distinguish this from the factory-closure it
  already forbids, which is about handlers rather than configuration.
- **Migrations need a design-time factory inside `Application`.** EF's tooling reflects over the
  assembly and finds an internal one; the `--startup-project` form is the fallback if it ever does not.

**Testing, and what is deferred.** Containers against the real provider are the eventual answer and are
**not** adopted now: the resources are not there, and a deferral is honest where a weaker substitute is
not. Until then the suite dispatches through the test gate as it already does, and state is seeded
directly through the context — which the existing `InternalsVisibleTo` to the test project already
permits.

Two rules survive the deferral. **The in-memory EF provider is not used**, now or later: it enforces no
relational constraint, has no transactions, and translates differently, so it is a provider that lets a
test pass where production fails — the vacuous success this framework's own suite is written against,
arriving through the data layer. SQLite in-memory is the defensible fast option; whatever gates in CI
runs against the real provider.

And **a test that cannot find its key fails rather than skips.** §17 records the nightly job that
needed an API key nobody had set, warned, and exited cleanly — a check that tested nothing while
appearing to run. The rule is cheapest to adopt before the first such test exists.

**The deferral has a deadline rather than a date.** The default profile ships no EF, so there is nothing
to integration-test on the first day. The first cycle that adds EF is the one that must answer what it
tests against, and this entry is what it answers to.

**What the skeleton writes, and what waits for a cycle.** The contracts, application and api projects
and the two test projects, with the reference slice spanning them. **The web project is written by
neither adoption nor the skeleton** — the same reasoning as EF: a UI in the default profile commits
every scaffolded solution to having one. The direction rule covering `Web` ships anyway and costs
nothing while no such project exists, because it asserts a negative over the projects it finds.

**No `Core` until it has two occupants in two projects.** Cross-cutting helpers are a real category and
an empty project is not; a project created before it has an inhabitant gets filled with whatever
arrives, and the reference slice states the mechanism — shape beats instruction. `Contracts` passes that
test on the first day, with the response record that `Api` and `Web` both need. A helpers project does
not, and the bar for creating one is two things, used by two projects, that exist.

**Rejected.**

- *A separate infrastructure project* — the layered shape. Rejected for the reason above: it insures
  against the swap that does not occur, is no help with the one that does, and converts a query surface
  into a port surface rather than closing it.
- *A repository abstraction over `DbContext`* — rejected as a worse copy of what EF already provides.
- *A `Core` project on the first day* — rejected as a project without an occupant. Not rejected as an
  idea.
- *EF in the default profile* — rejected because it decides a data story for every solution this
  scaffolds, and the kernel is deliberately chosen so that adopting it decides none.
- *Blazor Server* — rejected for the reason given above: it makes the dumb front end a convention,
  where WebAssembly makes it structural.
- *`Web` referencing `Application` directly, with no contracts project* — rejected because WASM would
  ship the data layer and every vendor SDK to the browser. It is the option that looks free.
- *The in-memory EF provider* — rejected above.
- *Mapping a handler's response to a separate wire record, with the response staying nested* — rejected
  because the mapping **drifts silently**: a field added to a response and missed in the mapping
  produces no build error and no test failure, only a client that never sees it, and the test that would
  catch it is machinery written to defend machinery. **What would reverse this:** deployed clients
  running against a newer Api. A cached WASM bundle plus rolling deploys means an internal rename breaks
  yesterday's client, and then the mapping is the seam that absorbs it. Client and Api deploying
  together is the assumption this rests on, and it is the thing to re-read when that stops being true.
- *Generating the client from the OpenAPI document* — Kiota or NSwag, with the response staying nested
  and no hand-written contracts at all. It satisfies both instincts and was rejected for its cost: a
  generation step in the build and in CI, and generated code that fails quietly when the generator
  no-ops. Worth revisiting if `Contracts` ever becomes large enough to be its own maintenance burden.
- *Containers now* — deferred, not rejected.

**What this makes honest.** Nothing recorded the scaffolded layout before this. It existed as the
contents of `Solution.slnx.template` and two project files, which made it a convention that read as a
decision — the category this framework exists to eliminate, sitting inside the framework. It also gives
two helpers in the scaffolded `RepoFiles` a job: `ProjectReferences` and `PackageReferences` were both
written and never called, which is the previous pass having intended roughly this and stopping short.

### D-39 — The pre-tool hook refuses or says nothing; it never grants a permission

**Governs:** §12.1

**Decision.** `sdlc hook` writes a decision only when the policy refuses. On an allow it writes an
empty object, for every host.

**What was there before.** `HookProtocol.WriteDecision` had no allow branch — anything that was not a
deny was spelled `allow` — so every tool call the policy had no opinion about came back as an explicit
`permissionDecision: "allow"`. `HookPolicy.Decide` refuses six protected paths and the shell commands
that touch them and permits everything else, so that was nearly every call.

**Why that was wrong.** On these surfaces an explicit allow is not silence. Claude Code documents it as
*bypassing the permission system*, and the hook is configured against
`Edit|Write|MultiEdit|NotebookEdit|Bash` — exactly the tools a person wants to be asked about. So
adopting the framework stopped the host prompting on file writes and shell commands, and overrode
whatever allow and deny rules the team had written for them. §2.1's standing rule is that a directory
which appears enforced and is not is worse than one that never pretended; a governance tool that
removes the host's own gate as a side effect is the same failure with the sign flipped, and it arrived
through the layer whose whole purpose is enforcement.

The turn-end path already had this right and said why: *"An allow writes an empty object rather than an
explicit permission. There is nothing to say, and a host that gains a field for saying it will not
break on silence."* The same reasoning applies one event over, and the asymmetry between the two paths
was an oversight rather than a distinction.

**Why not `ask`.** It is the available third value on Claude Code and it is an override in the other
direction: it forces a prompt on calls a person's own settings auto-approve, so the hook would decide
the permission question for them restrictively instead of permissively. The gate's job is to refuse
protected files, not to re-answer a question the host has already been configured to answer.

**Why silence on Copilot too, where the spec was not checked.** Copilot's `preToolUse` output shape
could not be verified when this was decided, and the failure directions are not symmetric. A host that
ignores an empty object falls back to asking a person, which is safe and visible. A host that honours an
explicit allow the way Claude Code does gets the bypass shipped to it. One behaviour for both also keeps
the allow path out of the host conditional, where only vocabulary belongs.

**What it costs.** The hook can no longer say "I looked, and I am content". Nothing wanted that, and the
only reader was the host's permission engine, which is the thing being handed back its own decision.

**What this does not change.** A payload the reader cannot understand still allows the call and says so
on standard error (§12.1), and still exits zero. What changes is that allowing it now means declining to
answer rather than granting a permission — so the fail-open path no longer widens anything while it
fails open.

**Rejected.**

- *An explicit allow, with the hook matcher narrowed to the protected paths instead* — a matcher is a
  tool-name pattern, not a path filter, so it cannot express the rule. Narrowing it to `Write|Edit`
  would also drop the shell rule, which is the one `ProtectedPaths.CommandTouchesProtected` exists for.
- *`ask` on anything the policy permits* — rejected above.
- *An explicit allow for Copilot only* — rejected for the asymmetry above, and because it would put a
  decision rather than a vocabulary difference inside the host switch.

### D-40 — The framework owns files it named, and entries inside files it shares

**Governs:** §9

**Amended by D-172.** The plugin's hooks step aside where the settings file adoption wrote runs the same one.

**Amended by D-203.** Azure DevOps has the escape after all: its pipelines are framework-named in `.azuredevops/`,
and a team's own `azure-pipelines.yml` is left alone.

**Superseded in part by D-81.** Adoption no longer names a `pull-request.yml` an earlier adoption left
behind. Everything else stands.

**Decision.** Adoption rewrites a file only where the framework's own name is in the path. Where the
path belongs to the host or the platform, it owns its entries and merges them in, or it writes nothing
and prints them.

| | Adoption's claim | How |
|---|---|---|
| `.sdlc/**`, `.github/hooks/sdlc.json`, `.github/workflows/sdlc-verify.yml`, the upgrade pipeline | the whole file | rewritten on every run |
| `.azuredevops/sdlc-verify.yml` | the whole file | written once, kept while it carries the release's steps, otherwise merged with the team's own, or printed when it cannot be (D-203, D-212) |
| `.claude/settings.json` | two hook entries | merged; every other key and sibling hook kept |
| `AGENTS.md` | nothing, once one exists | printed for a person to place |
| `.gitattributes` | nothing, once one exists | kept if it normalises line endings, otherwise the one line printed |
| `.sdlc/solution.md`, the stack files | nothing, once one exists | created, then never touched |

**Corrected 2026-10-13:** the last row named the stack files as something adoption creates, which was
true when written. Adoption writes none of them now; a cycle brings them, from `sdlc scaffold` (D-76,
D-77), and §9 owns where they come from. The rule this entry states is unchanged, and they are still
created once and never rewritten.

**What this replaces.** D-28 said update *"needs no list of exclusions: it updates what it owns, and
what it owns is everything not protected"*, and §9 repeated it. That defines ownership as the
file-level complement of the protected set, which holds only while every unprotected file is one the
framework named. Two were not.

`.claude/settings.json` is the host's shared project settings — permissions, environment, the team's
own hooks. Adoption wrote the whole file from a template, in every mode and on every run, so a team
that added a `deny` rule or a hook of their own lost it at the next upgrade. **Losing a hook is §2.1's
own failure mode, caused by the thing installed to prevent it.**

`pull-request.yml` is a name a repository plausibly already uses, and adoption rewrote whatever was
there. Because §9 also says *"It commits what it created"* and the commit stages everything written,
a team's existing pull-request workflow was replaced **and committed** — and both were announced as
`updated`, in the same list as six genuine creations.

**Why renaming rather than merging, for the pipeline.** YAML has no entry the framework can own: a
workflow is one document, and a merge would mean understanding somebody's job graph. So the collision
is removed instead of handled — `sdlc-verify.yml` is framework-named, which makes `Owned` truthful,
and a team's own `pull-request.yml` is never in the line of fire. Azure DevOps gets no such escape,
because `azure-pipelines.yml` is the path that platform looks for, so an existing one is printed and
`init` says the guarantee is not installed until somebody places it. A pipeline nobody wired up looks
exactly like a gate (D-32), so saying it is the whole of the remedy there.

**Why a merge rather than printing, for the settings file.** Printing is safer and it is the wrong
trade here: the pre-tool hook is the fast local layer a person meets on their first edit, and an
adoption that silently did not install it would be the directory that appears enforced and is not.
JSON also has an entry to own, which YAML does not. The merge works on the inner hook objects rather
than the matcher groups, because a team can legitimately put their hook and this one under one
matcher; every hook whose command starts with `sdlc hook` is taken out and the framework's entries are
appended. Prefix-matched, so a release that changes a flag replaces its entry rather than appending a
second that also runs.

**What it costs, stated plainly.**

- **The first merge reformats the file.** Property order survives and whitespace does not, so a team
  sees a larger diff than the two entries they expected. The alternative is a hand-rolled JSON editor
  that preserves formatting, which is a great deal of machinery for one file.
- **A settings file that is not valid JSON is not merged at all.** Relaxed parsing would accept a
  comment or a trailing comma and then drop it silently on the way back out, so the rule is
  strict-parse-or-print: nothing is written, the entries are printed, and the file keeps every byte.
  The cost is that a team who hand-edited their settings has to place two entries themselves.
- **A framework hook somebody moved into their own matcher group moves back out.** The entry is the
  framework's; where it sits is not negotiated.
- **Renaming the GitHub workflow orphans the old one.** An existing `pull-request.yml` written by an
  earlier adoption is left behind, still running, and nothing deletes it — deleting a workflow is not
  a thing adoption should do. `init` names it, and a person removes it.
- **One more concept to hold.** "What it owns is everything not protected" was one sentence. This is
  a table.

**Rejected.**

- *Printing the settings file on every collision* — rejected above: the local layer would silently not
  be installed, which is the shape of enforcement this framework is written against.
- *Writing no settings file at all, since the plugin ships `hooks/hooks.json`* — the redundancy is
  real, and for a plugin user every matched tool call pays two process launches. Rejected because
  adoption cannot reliably tell a plugin install from a global one, and guessing wrong leaves the hook
  uninstalled. After D-39 both launches answer with silence, so the cost is start-up time rather than
  behaviour. Worth revisiting if a marker appears. *(D-172: the turn-end hook was not silent when it objected,
  so its message came twice; the plugin's copy now carries a marker and steps aside.)*
- *Merging the pipeline YAML* — rejected above. There is no entry to own.
- *Keeping `pull-request.yml` and printing on a collision* — rejected as the worse half of both
  options: it leaves a conventional name claimed by the framework, and the first collision is a
  pipeline nobody installed.
- *Naming the Azure DevOps file `sdlc-verify.yml` too, for symmetry* — not rejected, deferred. It
  would need the pipeline pointed at a non-default path in the portal, which is a step a person takes
  there anyway, and D-32 says that adapter has never run against a real server. The first team to use
  it is the one who should decide.

### D-41 — The binary carries the constraint library

**Governs:** §7.3

**Decision.** `CONSTRAINTS.md` is an embedded resource in `Sdlc.Core`. A file found through
`SDLC_CONSTRAINTS`, beside the gate, or above it still wins; the embedded copy is what everything
falls through to. The library can no longer be missing.

**What was there before.** `Locate.Library` looked at `SDLC_CONSTRAINTS`, then beside the running
assembly, then up the tree, and `Workspace.Run` refused to open the container when all three came up
empty. Nothing packed the file, and a global tool install satisfies none of the three.

So the installed tool answered `version` and `help` and nothing else. `constraints`, `init`, `status`,
`gate`, `draft`, `evidence`, `claims`, `pr-ready` and `verify-chain` all exited 3 with the same message
about a missing file, the pinned `dotnet tool install` D-37 put in both generated pipelines installed a
gate whose one non-bypassable check could never pass — **so nothing could ever merge, for a reason
unrelated to the chain** — and the turn-end gate printed the error and let the turn through. §7.3's
claim that `sdlc constraints` "is also how the set reaches a session, on every host" held only for a
binary run out of a clone.

**Why a resource rather than packing the file.** `Sdlc.Core.csproj` already makes this argument for the
scaffold templates: *"a template read from a path beside the binary is a template that is missing in
exactly that case; a resource is inside the assembly."* Packing the file repairs the global tool and
leaves the shape — a binary needing a file it does not control, three places it might be, and a failure
when it is in none of them. There is no arrangement of a copied file in which "the library is missing"
cannot happen. With a resource the only route to that state is pointing `SDLC_CONSTRAINTS` at nothing,
which is a person's own instruction and refuses by name.

**Why the file still wins.** Editing `CONSTRAINTS.md` at the root of this repository and running the
build output takes effect with no rebuild, because the output directory is inside the tree and the
up-the-tree search finds the live file. That is the framework's own development loop and constraints are
what it edits most. Keeping the search ahead of the resource preserves it exactly. The cost is a stray
`CONSTRAINTS.md` somewhere above an installed tool would be preferred over the embedded one — accepted,
because the search ends at the filesystem root and the alternative was making every contributor set an
environment variable or rebuild to see a rule change.

**Why a bad override refuses rather than falling back.** `SDLC_CONSTRAINTS` is a person saying which
rules bind. Falling back to the embedded copy would judge their work against rules they did not choose,
and say nothing about it. One wrong path is a configuration error with a one-line fix; a silent
substitution of the rule set is the kind of thing nobody finds.

**What it costs, stated plainly.**

- **A person cannot read the rules as a file on their machine.** Nothing depends on it — no skill reads
  the global library, every one of them runs `sdlc constraints`, and §7.3 already says rendering is how
  the set reaches a session. What is lost is informal: `grep` over the raw text, and diffing two
  installed versions to see what a revision changed. That sharpens F-40's point that git is where older
  wording lives.
- **`sdlc constraints` names a release rather than a path for the global tier.** `ConstraintDocument.Path`
  became `Source` for that reason: a member named Path holding `embedded in sdlc 0.9.0` is one a caller
  eventually hands to `File.Exists`.
- **A parse failure in the global tier has no file to open.** Near-zero: that is a framework bug rather
  than a person's, and `ShippedLibraryTests` makes it a build failure here before it can ship.
- **The library is fixed at build time.** True of a packed file too, and the thing a release is for.

**Rejected.** Packing `CONSTRAINTS.md` into the `.nupkg` beside the binary, which was the obvious fix
and repairs only the instance: it leaves a binary needing a file it does not control, three places it
might be, and a failure when it is in none of them. There is no arrangement of a copied file in which
the library cannot be missing. Dropping the up-the-tree search in favour of the resource alone: it
would end this repository's own loop, where editing the library and running the build output takes
effect with no rebuild. Falling back to the embedded copy when `SDLC_CONSTRAINTS` names a file that is
not there: it would judge somebody's work against rules they did not choose, silently.

**How it is kept honest.** Three tests assert the embedded copy is the file in this repository, that it
parses to the same set, and that a file still wins over it. None of those would have caught the original
fault, because all of them run inside the tree — so CI now packs the tool, installs it to a temporary
tool path and runs `sdlc constraints` from a directory that is not this repository. That is the only
check in the suite that exercises the artifact a person actually installs.

### D-42 — The framework runs CI on itself, and does not govern itself with itself

**Governs:** §13, §16

**Decision.** `.github/workflows/ci.yml` builds this repository, runs its suite, generates a
scaffolded solution and builds and tests that, and packs the tool and runs the packed tool from
outside the tree. It deliberately does **not** run `sdlc verify-chain` on this repository.

**Why it does not govern itself.** There is no `.sdlc/` directory here and no cycle branch, so the
chain check has nothing to read — `verify-chain` reads hashes, file existence and an approval ledger.
Pointing it at itself would mean adopting the framework into the framework, which sounds principled
and buys nothing: the thing being tested is the gate's own code, and the gate's own tests are what
test that. §2.7 is the related rule.

**Why the repository has ordinary CI at all.** The framework is a product, and a product with no
pipeline is one whose build state is whatever the last person's machine said. Three of the four jobs
exist because the suite cannot see what they see:

- **the scaffolded solution** — every scaffold test asserts strings, so a template generating code
  that does not compile passes the whole suite. It has happened three times now: a `--` inside an XML
  comment (twice), and a `CA1859` that warnings-as-errors turns into an error. F-31.
- **the packed tool, installed and run from outside the tree** — every other check runs the binary
  from a build output inside this repository, where the constraint library is always found by walking
  up. That is how a release shipped a package with no library in it at all. D-41, F-03.
- **`tools/`** — a top-level directory holding build-time tools rather than product code, so that the
  harness is not a test project pretending to be one and not a source project shipping to anybody.

**What this replaces.** All of this lived in `AGENTS.md` and in a YAML header comment, and
`AGENTS.md:45` says `CONCEPT.md` is the current authority on every design question. Whether the
framework governs itself is a design question with real reasoning behind it, and it was recorded in
the one file that says it is not the authority. F-34.

**Rejected.**

- *Adopting ai-sdlc into ai-sdlc* — rejected above. It tests the framework's conclusions against
  themselves rather than testing the framework.
- *No CI, on the grounds that the gate is the enforcement* — rejected: the gate governs a solution's
  changes, and nothing was watching this repository's own build.
- *Putting the harness in `tests/`* — rejected. It is not a test: it writes files and exits, and the
  suite's own rules about test projects would have had to grow an exception for it.

### D-43 — A hook rule is absolute or it is not a rule

**Governs:** §2.4, §6.3

**Decision.** Every rule in the pre-tool hook applies to every agent write, with no mode, no flag and
no check on which skill is running. Guards that need to know the stage live in the skills, and the
documents say so rather than claiming a hook.

**What this settles.** §2.4 said the no-planning-document-edits-from-a-failing-test rule was *"enforced
by the hook rather than by instruction"*, and §6.3 said *"Both guards are hook rules on file paths, not
instructions in a prompt."* Neither was true. `HookPolicy.Decide` has two rules — the protected
files in a file write, and the same four named in a shell command — and no skill-awareness anywhere.
The inversion §2.4 exists to prevent was enforced by nothing, and the concept asserted otherwise twice.
F-08.

**Why the hook cannot do it, which is not the same as nobody having built it.** A hook fires on a tool
call, and a tool call carries no skill identity. There is no field to read. The guards are opposites —
`refine` may edit the spec and not the source, `remediate` may edit the source and not the spec — so a
rule distinguishing them needs to know which stage is running, and nothing in the payload says.

**Why inventing a channel makes it worse.** Every mechanism for telling the hook which stage is running
is forgeable by the thing it constrains, because the agent runs the shell, writes the files and invokes
the commands:

| Mechanism | Why it is not enforcement |
|---|---|
| An environment variable the skill sets | The agent runs the shell, so it can set it. |
| A lock or marker file in the cycle directory | The agent writes files, so it can write that one. |
| A `sdlc stage begin` / `end` pair | The agent invokes commands, so it can invoke the one that lies. |

A conditional rule with a forgeable condition is §2.1's own failure mode — a check that appears to
enforce and does not — and it is worse than the prose it would replace, because prose at least reads as
prose. D-09 rejected the framework's first conditional hook rule for this reason and said where a
bypass would live; this generalises that from one file to the mechanism.

**What the guarantee actually is, stated so nobody has to rediscover it.** Three layers, and the first
is the only one at the keystroke:

- `approval.md`, `abandoned.md`, `constraints.md`, `decisions.md`, `techstack.md` and `solution.md` —
  denied absolutely, in file writes and in shell commands alike. These work *because* they have no
  exception: there is no approve command for one to be carved out for. **Corrected 2026-10-09:** this
  list named four, which was the protected set when it was written; D-67 added the declared stack and
  D-70 the decision record. §5.3 owns the set, and a reader who took this list at its word — which the
  heading above invites — learned a guarantee a third short.
- Everything else in §6.3's table — the skills' own discipline, stated in each skill as a rule rather
  than a railing.
- A planning document edited after approval — caught by the gate, because the ledger records the three
  hashes and `ApprovalGate` refuses on a mismatch and names the document. Slower, certain, and it is
  what stops the inversion reaching a merge.

**What it costs.** The framework claims less than it did. A reader of §6.3 now learns that four of its
rows are discipline, which is the honest position and a weaker one. The alternative was leaving two
sections asserting a mechanism that does not exist, which §2.1's own rule forbids more strongly than it
forbids a weak guarantee.

**Rejected.**

- *A per-skill hook rule, by any of the three mechanisms above* — rejected as forgeable by the
  constrained party. Not rejected as an idea: a host that one day tells a hook which skill invoked the
  tool call, unforgeably, would reopen this.
- *Dropping the guards from the documents altogether* — rejected. They are real rules that the skills
  follow and a person should know; what was wrong was the claim about who enforces them.
- *Making the hook deny every write to a planning document outright* — rejected, and this is the near
  miss. It would enforce `remediate`'s guard absolutely, and it would also stop `refine`, `steer` and
  the three stage skills doing their jobs, since writing those documents is the whole of the process.

### D-44 — The decisions are an appendix to this document, not a file of their own

**Governs:** §20

**Decision.** Every `D-nn` lives at the end of `CONCEPT.md`, sorted by id, with §1–18 carrying
trailing `(D-nn)` markers and each entry carrying `Governs` back. There is no `DECISIONS.md`.

**Why.** Reading order. §1–18 state what is true and should read front to back for somebody new,
which they cannot do if the reasoning is interleaved; and the appendix is reference material you
reach for when challenged, which is a different mode of reading rather than a different document. One
file also means one authority: `AGENTS.md` says this file is the authority on every design question,
and two files would need that sentence to name both and a reader to guess which.

**Why this is recorded late, which is the interesting part.** It was settled on 2026-10-02, in the
session that designed this appendix's own format — before there was an appendix to record it in. A
format decision cannot be written in the format it is establishing, so it went into the conversation
and into the structure and nowhere else. Then on 2026-10-03 somebody reasoned from the same premise
that makes it right — a newcomer should be able to read the design cleanly — and proposed splitting
the decisions into their own file, with §20 at 43% of the document as the evidence. The argument was
sound and the conclusion was already settled, which is exactly the relitigation the `Rejected` field
exists to prevent.

**That is also the argument for the entry.** The test above is whether a competent reader would reach
for the alternative, and this one is not hypothetical: it was reached for, with the whole repository
available, because the record was missing. The cost of the omission was nearly a 1093-line
restructure of the document the framework is specified in.

**What it costs, stated plainly.** §20 is most of `CONCEPT.md` and the longest entry (D-38) is longer
than most sections it governs. A reader scrolling past it to reach §19 pays for the choice, and the file
will keep growing in the half nobody reads front to back. `Governs` is what makes that bearable rather
than solved — if it stops being bearable, the thing to re-examine is whether entries whose rule §1–18
now states can be reduced to a statement, a pointer and their `Rejected` list, which is leaning without
moving anything.

**Corrected 2026-10-09: the threshold fired, the remedy was measured, and it does not work.** This said
43% when it was decided and the appendix reached 61%, so the condition above was met. The lean it names
was then measured: the seven entries whose rule §1–18 now states in full — D-02, D-05, D-06, D-07, D-08,
D-20 and D-31 — come to 131 lines of §20's 3,138. Reducing all seven to a statement and a `Rejected`
list recovers about 4%, taking 61% to roughly 59%.

So the trigger was designed against a cause that turned out not to be the cause. The size is not in old
absorbed entries; it is in the recent long ones, and those are long because they carry arguments worth
keeping — D-38 is the scaffolded layout entire. **The proportion is therefore not the thing to watch,
and this entry no longer states one**: a ratio that cannot be acted on is a number somebody will argue
about instead of the thing that matters, which is the same objection D-66 makes to a ceiling nobody
reaches. What keeps the appendix navigable is `Governs` and the one-fact-one-owner rule, both of which
hold at any size. A length cap on an entry was the other candidate and is refused under `Rejected`.

**Rejected.**

- *`DECISIONS.md` beside `CONCEPT.md`* — rejected for reading order and for the one-authority point
  above. Nothing technical stands in the way: all 36 files that cite a `D-nn` cite it by id and not by
  path, so the move would break no reference. The reason is editorial, which is why it needs writing
  down — a reader can see that nothing would break and conclude, wrongly, that nothing was decided.
- *Interleaving each decision with the section it governs* — rejected: a newcomer would meet the
  reasoning before the rule, and §1–18 would stop being a statement of what is true.
- *Deleting absorbed entries to shorten the appendix* — rejected. Ids are permanent, and the
  `Rejected` lists are the half that exists nowhere else.
- *Renumbering or merging ids* — rejected for the same reason, more strongly.
- *A cap on how long one entry may be* — the candidate that targets the real cause, and refused. The
  length of an entry is the length of its argument: D-38 is 191 lines because it decides the whole
  scaffolded layout, and the `Rejected` lists are the half that exists nowhere else. A cap would be met
  by splitting one argument across two ids, which costs a reader the thing `Governs` exists to give them
  and buys nothing — the same shape as the ceiling D-66 removed, where the number gets argued about
  instead of the rule that actually decides.

### D-45 — A pull request with no governed cycle is refused, and exempting one is branch policy

**Governs:** §3.1, §13

**Decision.** `sdlc verify-chain` on a branch that is not `cycle/<id>` reports that there is no chain
and exits `Refused`. A team that wants such a branch to merge removes the check's *required* status
for it in branch policy, rather than removing the step.

**Why this needed deciding at all.** §3.1 says every class of change runs the full chain and that
intent, spec and plan are always required. It never said what the gate does when a change turns up
without them — and the generated pipeline triggers on every pull request, so it meets those changes on
the first day of adoption. Dependabot, a revert, a hotfix: none of them is named `cycle/<id>`.

**What it did before.** It exited `Usage` — "the command line could not be understood" — because the
branch name failed to parse as a cycle id, on the shared path every typed cycle command uses. So a
bot's pull request showed a complaint about argument syntax.

**Why the exit code mattered more than the message.** Reported as a usage error, a red check on a
dependabot pull request looks like a misconfigured tool, and the reasonable response to a misconfigured
tool is to delete the step that is complaining. That step is the one layer nobody can bypass (§2.1), so
the worst consequence of the wrong exit code was never the red check — it was the step being removed to
stop it, which turns the guarantee off everywhere and leaves nothing recording that anybody chose to.

**Why `Refused` and not `Ok`.** `Refused` is defined as "a rule refused what was asked, the gate
working as intended", which is exactly what happened. Exiting `Ok` would have been frictionless and
would have made the branch name the bypass: anything merges unverified if you do not call it
`cycle/<id>`, and §2.1's promise would hold only for the people who opted in.

**Why branch policy is the right place for an exemption.** §2.1 already names the non-bypassable layer
as two things — this check **plus branch policy**. So the tool states what is true and the team decides
what to require of which branches. An exemption recorded there is visible, reviewable and scoped to a
branch pattern; the same exemption made by deleting a YAML step is invisible and total.

**What it costs, stated plainly.** (A version move alone no longer is: D-134.) Every dependency bump is red from the day a team adopts, until they
either open cycles for bumps or exempt the pattern. That is friction arriving at the worst moment —
first impressions — and it is the price of the promise being the product. Two softer things make it
bearable rather than solved: the refusal explains both ways on, and the generated pipeline carries a
comment saying that excluding the check is a decision and deleting it is a different one.

**Rejected.**

- *Exiting `Ok` on a non-cycle branch* — rejected above: it makes the branch name a bypass, and it
  would require §3.1 to be rewritten to say changes may go ungoverned, which is a different framework.
- *Keeping `Usage` and improving only the message* — rejected. Exit 2 means the gate was misused, so CI
  and anybody reading it still sees a broken tool, and the step stays the thing most likely to be
  deleted. The message was the smaller half of the defect.
- *A branch filter in the generated workflow, skipping bot branches* — rejected: it hard-codes one
  team's exemption into every adopted repository, puts the policy in a file the framework owns and
  rewrites on update (D-40), and makes the quiet default "ungoverned changes merge".
- *Teaching the framework which branch patterns are ordinarily ungoverned* — rejected as the same
  thing with more machinery. The list would be a guess about other people's conventions, and a wrong
  guess is an exemption nobody asked for.

### D-46 — A host is a row in a table, and what it supports is asserted rather than claimed

**Governs:** §12, §12.1

**Decision.** Everything the framework needs to know about an agent host is one row in
`SupportedHosts`: the names it answers to, where its hook configuration goes, whether the framework owns
that file or only its entries, what it calls the pre-tool event, what it calls the turn end **or that it
has none**, and what it calls the per-hook timeout. The configuration is assembled from the row,
adoption loops the table, and the command line reads the row rather than naming a host. Adding a host is
that row, a branch in each of `HookProtocol`'s two write methods, and a captured payload per documented
payload shape in the conformance test.

**Why this needed deciding at all.** Those facts were spread over four mechanisms that each hardcoded
hosts separately — the spellings in `HookProtocol`, the configuration's content in a string-keyed switch
in `Templates`, its path and its ownership written out twice in `Initialise`, and the turn end's
availability as a refusal naming Copilot in the command line. Nothing joined them, so "do we support host
X" was a judgement somebody made by reading four files, and a host half-added looked exactly like a host
supported.

**What it got wrong, which is the actual argument.** Two defects, both of the shape this framework exists
to refuse — a directory that appears enforced and is not.

- **The turn end was claimed to be Claude-only.** Copilot has had `agentStop` throughout, with the same
  `{"decision": "block", "reason": ...}` shape Claude Code's `Stop` uses. `WriteTurnEndDecision` had even
  been written against the day the event appeared. Meanwhile the command line refused
  `--event turn-end --host copilot` by name, the generated configuration wrote no block, and six
  documents asserted the absence. Every one of those was downstream of one unverified sentence.
- **The pre-tool hook read one of Copilot's two payload shapes.** The CLI writes `toolArgs`; the reader
  looked for `tool_input` and `toolInput`. So on Copilot CLI it found no path and no command, classified
  every call as harmless, and allowed an agent to write an approval ledger. The conformance test passed,
  because the captured payload was the VS Code one.

Neither was a coding mistake in a hard place. Both were a fact about a host living somewhere nothing
checked it.

**Why a table rather than better discipline.** The table makes the support claim mechanical: the suite
enumerates the host enum, asserts every member has a complete row, asserts each host's generated
configuration declares exactly the events its row names and no others, and asserts each host denies a
write to a protected file when fed a payload in its own shape. A row that lies now fails a test. The
previous arrangement had no place for such a test to stand, which is why five releases of documentation
agreed with each other and not with the host.

**Why the payload reader is deliberately left out of it.** `ReadCall` collects keys from every spelling
any host is known to use, not from the asking host's row. That is the opposite of normalising, and on
purpose: these surfaces are young, and a reader narrowed to one host's documented set turns a renamed
field into a rule that silently stops applying. The fix for the `toolArgs` defect was a third spelling in
the shared list, not a per-host key set.

**Why the decision shapes stay as code.** The two write methods remain typed switches on `HookHost`
rather than data on the row. Nesting, key names and the refusal word are JSON structure, and Gemini
already breaks the pattern by spelling its turn-end refusal `deny` where both current hosts spell it
`block`. Modelling that as fields would produce a shape language nobody can read, and a switch has the
better failure mode anyway: a row added without a branch throws from `SupportedHosts.Of` or falls through
the switch, and a test catches it, where a missing data field would quietly write an empty object — which
is how an allow is spelled.

**What the row deliberately does not carry yet.** Where a host reads skills from, and its non-interactive
invocation for the fresh reader `interrogate` needs. Both are real facts about a host and neither has a
consumer in the binary, so adding them now would be adding fields nothing reads — the thing this change
was paired with removing elsewhere. They go in with the work that consumes them.

**Rejected.**

- *A branch per supported host, with a shared core branch* — rejected, and it is worth recording why
  because it is the reach somebody has already had. Branches model divergence intended to converge, and a
  host branch never converges, so it is permanent merge debt across the whole repository to separate
  about one percent of it. Worse, it removes the place the assertions stand: `PluginTests` and the
  conformance suite hold cross-cutting claims about every host at once, and on separate branches those
  either live on the core branch where they cannot see the hosts, or are duplicated per branch with N
  chances to drift. There is one binary by design (§12), so either the host branches hold no code — in
  which case they wanted to be directories — or there are N packages of one tool and `sdlc version` stops
  having an answer. And a gap would stop being visible: today a missing Copilot line sits next to the
  Claude line in a file somebody reads, where on a branch it is an absence in a tree nobody checked out.
- *A separate holder per host — `ClaudeHost`, `CopilotHost`, each with its own methods* — rejected. It
  reads better at one host and worse at three, because the question people actually ask is "what differs
  between them", and the answer is then spread across as many files as there are hosts. A table answers
  it by being read down a column.
- *Driving the payload reader from the row too* — rejected above. Consistency would cost the tolerance
  that keeps a renamed field from disabling a rule, which is the more expensive failure by a wide margin.
- *Modelling nesting and command spelling as two orthogonal fields* rather than one `HookEntryShape` —
  rejected as abstraction ahead of a second user. Two hosts, two shapes, and a third host reuses whichever
  matches; a combination nobody has asked for costs a reader two questions where one will do.
- *Leaving the generated configuration as hand-written lines* — rejected once the content became
  table-driven anyway. A configuration assembled a line at a time can carry a stray comma, and a hook
  configuration that fails to parse is a hook that never runs; there was a test for exactly that risk,
  which assembling from objects retires.
- *Writing a turn-end block for a host whose event is unverified* — rejected, and it is the one field here
  that must never be guessed. `TurnEndEvent` being null is a real answer, the command line refuses that
  combination by name, and a plausible-looking block for an event that cannot fire is the failure the whole
  design is written against. The correction above is not a licence to assume the next host has one.

### D-47 — The package carries both plugin manifests, and conformance is not an install

**Governs:** §12.2

**Decision.** A root `plugin.json` makes this an Agent Plugins 1.0 plugin alongside the Claude Code
plugin it already was. Both systems discover skills in `skills/` at the package root, so there is one
copy of them and nothing translates between them. Every skill additionally declares the
specification's optional `compatibility` field, naming the binary it needs. The readme says the Copilot
install has never been run, because it has not.

**Why this needed deciding at all.** The readme said packaging the skills for Copilot was not done, and
that *"guessing at a format would produce files that silently do nothing"*. That was the right call when
written and stopped being true in August 2026: Agent Plugins 1.0 is an open standard from OpenAI with
AWS, Microsoft, Cursor, Vercel and Google, with a published closed schema and six implementing clients.
There is nothing left to guess.

**Why it cost one file.** The skills were written for one host and already satisfy the open
Agent Skills specification — names lowercase-hyphen and matching their directories, descriptions well
inside the limits — and Claude Code puts plugin component folders at the package root, exactly where the
standard looks. So the whole of the work was a manifest with two required fields. Nothing moved, which is
the strongest evidence available that neither format is doing anything exotic.

**Why both manifests rather than migrating to one.** Anthropic is not in the coalition and Claude Code's
plugin format is unchanged and documents no awareness of the standard. Claude Code is also the host this
framework is developed and exercised on. Dropping `.claude-plugin/` to be standards-pure would trade a
working install for a conformant one; carrying both costs a file and a test that they describe the same
plugin.

**Why `compatibility` is used where the specification says most skills do not need it.** Every one of
these skills shells out to a binary the package does not carry, and §12.2's point about explicit
invocation is why that matters here: on Claude Code the install guide is read because somebody ran a
plugin command, while a client that discovered the skill by matching its description has nothing that
would ever mention a .NET tool. The field is the only place that fact can travel with the skill.

**Why conformance is reported as untried.** The package now satisfies a schema, and a schema is not a
session. Nobody has run `copilot plugin marketplace add` against this repository and watched the
skills appear, and the gap between "conforms" and "works" is exactly where D-32 put the Azure DevOps
pipeline — so it is recorded on the same terms, in the readme, where somebody deciding whether to adopt
reads it.

**Rejected.**

- *Copying the skills into each governed solution's `.agents/skills/`* — rejected, and it was the plan
  until the standard turned up. `.agents/skills/` is the cross-client path for skills belonging to **one
  repository**; the framework is installed once and governs many, so per-solution copies would put
  a directory of framework text per skill into every adopted repository, to be refreshed by `init`
  forever. A package installed once is the shape the thing already has.
- *`.github/skills/` instead* — rejected as the same idea, narrower: it is Copilot-only where
  `.agents/skills/` is at least a cross-client convention, and both are beaten by a package.
- *Rewriting `allowed-tools` into the specification's syntax* — rejected. The specification defines it as
  a space-separated string and marks it experimental with support varying by client; Claude Code's is
  comma-separated with a different inner form, and no single string satisfies both. Changing the syntax
  that works on the host this is developed on, for a field the standard itself calls experimental, trades
  a working pre-approval for a hypothetical one. The cost of leaving it is a permission prompt per command
  off Claude Code, which is friction rather than failure, and §12.2 says so out loud.
- *Dropping `argument-hint`* — rejected for the mirror reason. It is not a specification field, clients
  that do not know it warn and load the skill anyway, and it is genuinely useful on the host that reads
  it. An unknown field costs a log line; removing it costs the hint.
- *Claiming Copilot support in the readme on the strength of conformance* — rejected, and this is the
  entry's real point. "A host that is listed is a host that was exercised" is the rule D-46 established
  one commit earlier, and a manifest matching a schema is not an exercise. Writing it as supported would
  be the same defect that decision was written to close, committed knowingly rather than by accident.
- *A second marketplace catalogue for Copilot* — rejected as unnecessary rather than wrong. Copilot looks
  for `marketplace.json` in `.github/plugin/` and falls back to `.claude-plugin/`, so the catalogue
  already in the repository is the one it reads. A second copy would be a second place the plugin list
  lives.

### D-48 — Used only by the suite is not the same as dead

**Governs:** §16

**Decision.** A member nothing in the binary calls is removed **unless** it is the single statement of a
convention the binary depends on, or the inverse of something the binary produces. Those two stay, and
each says in its own remarks why it has no production caller — so the next reader, or the next dead-code
pass, does not have to work it out again.

**Why this needed deciding at all.** A reference analysis over the whole repository turned up around
fifty members in `Sdlc.Core` that nothing outside the suite names. "Delete what only tests use" would
have taken two things with it that are load-bearing:

- `Cycle.FindingsPath` is where the name of a findings file is decided. Rounds are written by skills and
  read back by glob, so the binary never needs one by name — but the suite writes its fixture rounds
  through it, which is what makes a change to the convention break the glob's tests instead of silently
  passing against files the reader no longer finds.
- `AbandonRecord.Read` parses a file the binary only ever tests for existence, because presence is what
  stops a cycle. What it is for is reading back what `sdlc draft abandon` prints: a drafter whose output
  cannot be parsed prints something nobody can use, and this is the only thing that would notice.

**And the opposite case, which is the common one.** `FindingsRound.IsClean` answered "did this round
raise a blocker" and only an assertion ever asked. It was also *wrong* as a way to answer the question
anybody cares about: a finding keeps its id across rounds, so a blocker opened in round one and answered
in round two is not open because round one said so. `FindingsReader.StandingBlockers` is the fold the
gate and the status panel both read, and its own remarks say there must be exactly one of it. So the
suite was exercising a second definition of "open" that no caller used, which is worse than no test —
it reads as coverage.

**The test for which is which.** Does something outside the suite depend on this being right? For
`FindingsPath` the glob does; for `AbandonRecord.Read` the drafter's output does. For `IsClean`,
`RemediationState.Remaining` and `HookVerdict.Path`, nothing did.

**Why the duplicates were the valuable half.** Four of the removals were not unused code but a *second*
implementation whose unused copy was the better one: `Sdlc.Cli` had its own `Git.UserName` that never
received the deadlock fix or the error-reporting fix `GitRepository` got; `ApprovalGate` wrote out the
comparison `ApprovalLedger.IsApproved` already names; `PullRequest` assembled the escalation sentence
`RemediationBudget.Describe` exists to build, down to its own pluralisation; and adoption's commit went
through `new GitRepository()` rather than the container, which made the one step that writes to git the
one step no test could substitute. In each case the fix was to use the thing already there, which is why
a dead-code pass is worth running at all — the dead member is the symptom and the live duplicate is the
defect.

**Rejected.**

- *Deleting everything the binary does not call* — rejected above. It would have moved a naming
  convention into test code and removed the only check that a drafter's output can be read back.
- *Keeping everything, on the grounds that a test is a caller* — rejected. A test over a member nothing
  else uses asserts a behaviour no caller has, and it reads as coverage of the real path while the real
  path goes unexercised. `IsClean` is exactly that, and the assertions now go through
  `StandingBlockers`, which is what the gate reads.
- *An attribute or a naming convention marking "exists for the suite"* — rejected. It is a handful of
  members, the reason differs in each case, and a marker would say "deliberate" where the remarks say
  why. A reader who disagrees with a sentence can argue with it; a reader who meets an attribute can
  only obey it.
- *Removing the record fields a renderer never reads* — rejected for now rather than decided. Several
  responses carry a field nothing prints — `PullRequest.Response.Chain` holds which chain check failed while
  the renderer says only that the chain does not hold — and in those cases the honest reading is that
  something *should* read it, so removing the field would be deleting the evidence of a thin output
  rather than cleaning up. They are listed where the work is tracked, not quietly dropped.
- *Removing the artifact-format fields nothing reads* — rejected. `Finding.Locus`, `Finding.Remedy` and
  `Disposition.Withdrawn` are §7's documented format, written by the interrogate skill; a reader of a
  findings file wants them whether or not the gate does.
  `DispositionBy` and `DispositionAt` are the live edge of that: §7 says disposition transitions carry
  who and when, and no skill asks for either field, so the gap is in the skill rather than the record.

### D-49 — A blocking finding is cleared by a fresh reader's silence, never by the author's claim

**Governs:** §6.1

**Decision.** A finding leaves `open` when the next round's fresh reader, judging the current document,
does not raise it: `answered` where the document changed to address it, `withdrawn` where it was dropped
because the objection was wrong. A finding the reader raises again stays open. A finding nobody can
place in either case stays open. The round records the transition because it holds the history; the
reader's silence is the evidence, and the reader is never asked for a disposition.

**Why this needed deciding at all.** §6.1 said a disposition exists, what its three values mean, and
that the latest round mentioning a finding says where it has got to. It never said what moves one — and
no skill said either. `interrogate` documented the silence rule in one direction only, that a round
mentioning nothing about a finding has not answered it, which is correct and is half a mechanism.
`refine` correctly refused to touch a round file. So nothing anywhere told any round to write
`answered`, and `answered` is the only exit D-27 leaves open.

**What it cost, which is how it was found.** A cycle run for real under iteration 3, the worked example
this repository calibrated against, carried three blocking findings — one each on the intent, the spec
and the plan — raised in round one, answered in the documents, and never recorded as answered. Rebuilt
inside a governed solution and put to the current binary, its intent panel read `round 2 - 1 blocking`
with `r1: 1 blocking - r2: clean` beside it. The cycle completed in anger and
could not pass today's gate. A record that only accumulates objections is not a record of a cycle.

**Why the reader's silence rather than the refiner's report.** The refiner is the session that may have
written the document, and a disposition it could set on its own reading is a blocker an author clears by
asserting it is cleared — the one inversion the whole interrogate-refine split exists to prevent (D-01,
D-29). Silence from a reader with no stake is weaker evidence than an explicit verdict and it is the
strongest available, because a reader that was asked "is F_01 answered?" would have been told F_01
exists, which is the investment bias the fresh process was bought to remove.

**Why the refiner's report still matters.** It is what distinguishes `answered` from `withdrawn`, which
reader silence alone cannot: both look like a reader not objecting, and the difference is whether the
document changed for that finding. So `refine` names every id it was given in three groups — changed,
disagreed-with, or asked — and a report that omits an id leaves the next round unable to place it, which
by the rule above means it stays open.

**Why unsure stays open.** The two failure directions are not symmetrical. A finding wrongly left open
stops a build and somebody reads it and acts; a finding wrongly cleared is a blocker that stopped
existing with nothing recording that it ever did. The second is the shape this framework refuses, so
ambiguity resolves to the expensive side.

**Rejected.**

- *Letting the refiner set dispositions* — rejected above, and it is the reach somebody has when a
  blocker will not clear. It would make the author the judge of its own corrections, which is the one
  thing the fresh process is for.
- *Letting a person waive a blocker at the gate* — rejected by D-27 and not reopened here. The gate is
  the place a person accepts three documents, not the place an objection to them is dismissed. The
  recovery path for a cycle that cannot answer a finding is abandonment or a recorded reopen, both of
  which leave a record.
- *Treating a round's silence about a finding as clearing it* — rejected, and this is the rule that was
  already right. A round that forgot to mention an objection and one that cleared it would be the same
  file, so the cheapest possible mistake would read as the strongest possible outcome.
- *Having the fresh reader report dispositions directly* — rejected. Giving it the earlier findings to
  disposition would hand it the ids, the statements and the history, which is most of the context the
  new process was opened to withhold. It judges the document; the round does the bookkeeping.
- *A counter or a flag on the cycle recording "blockers answered"* — rejected for the reason D-27's own
  entry gives about waivers, and the reason `RemediationBudget` counts rounds rather than keeping a
  tally: a count kept beside the thing it counts can disagree with it, and the cheap one to forge is the
  one that would be trusted.

### D-50 — A host is supported only while its product serves requests, and Antigravity is not a row

**Governs:** §12

**Superseded in part by D-51.** Antigravity became a row once the work listed below was done; D-51 settled the
one field that needed a principle, the neutral word where a host forbids silence. What stands: a host is
supported only while its product serves requests.

**Decision.** A row in `SupportedHosts` requires two things, not one: a surface held by a conformance
test, **and** a product that still answers. Gemini CLI is removed because the second stopped being true.
Antigravity CLI is not added in its place, because its surface breaks three assumptions the table does
not carry and one the whole hook design rests on — it is a piece of work, not a row.

**Why Gemini is out.** Google retired Gemini CLI on 18 June 2026, consolidating its tooling under
Antigravity, and its own documentation says so. The row had been committed on 3 October 2026, which is
three and a half months after the product stopped serving requests, so adoption was writing
`.gemini/settings.json` to configure a hook for a program that could not run. That is the framework's own
central failure — a directory that appears enforced and is not — reached from a direction nobody had
thought to check: the vocabulary was researched carefully from the host's live documentation, and the
question "is this product still shipping" was never asked.

**What the episode is worth keeping.** Two things, and this is why the entry exists rather than the row
simply being reverted.

- **A key's name is not a description of a field.** Gemini spelled the per-hook timeout `timeout`,
  identically to Claude Code, and read it as milliseconds against Claude's seconds. One shared number
  under one shared key would have given it a ten-millisecond budget: a hook killed before it can answer,
  on every tool call, with the configuration looking correct. The unit was briefly a field for that
  reason and is gone with the host, because both remaining hosts read seconds and a field with one value
  is the dead schema D-48 is about. `SupportedHost.TimeoutKey`'s own remarks carry the lesson so the next
  such host is met with a field rather than an assumption.
- **The write methods were right to stay code.** D-46 kept the two decision shapes as typed switches
  rather than data, on the argument that nesting and field names are structure. Gemini then produced a
  third shape no arrangement of the first two's field names could express, and Antigravity produces a
  fourth. A row of shape-fields would by now be a format language with three dialects and no reader.

**Why Antigravity is not a row.** Its hook surface, from Google's own reference, differs from every host
the table describes in four ways, and the last one inverts a rule rather than adding a case:

- **The payload is nested.** `toolCall.name` and `toolCall.args`, where every host so far puts the tool
  name and its arguments at the top level under some spelling. `ReadCall` reads top-level keys, so this
  is the first host to need a path-aware reader.
- **The config has a named-group wrapper.** `{"<hook-name>": {"enabled": true, "PreToolUse": [...]}}`,
  where the three hosts handled so far put the events directly under a `hooks` object. `HookSettings.Merge`
  works on that object, so merging into `.agents/hooks.json` is not the merge that exists.
- **The turn end is inverted and has no loop guard.** `Stop` sends the turn back with
  `decision: "continue"` and lets it go on any other value — the opposite of writing a refusal and
  staying silent otherwise. And it carries no `stop_hook_active`: the fields are `executionNum`,
  `terminationReason` and `fullyIdle`, so the guard that stops a refused turn becoming an endless one has
  to be rebuilt from a different fact.
- **`decision` is required on every tool call, including the ones the policy has no opinion about.** This
  is the one that matters. D-39 decided that a refusal is written and an allow says nothing at all,
  because an explicit allow bypasses the host's own permission system. On Antigravity the empty object is
  not silence — reports of agy denying every tool call on a hook that returns `{}` are exactly that
  shape — and the neutral value is `ask`, documented as prompting while respecting cached permissions.
  So D-39's *principle* survives, because `ask` there is "defer to the host's own permission flow", but
  its *spelling* inverts: the thing to write when there is nothing to say is a value, not an absence.
  That is a field on the row and a paragraph in D-39, not a branch.

**What would be needed, stated so the next person does not re-derive it.** A path-aware payload reader,
an allow-shape on the row, a third entry shape with a file-level wrapper, a merge that understands the
named-group layout, a turn-end inversion with a guard built on `executionNum` or `fullyIdle`, and
conformance payloads for all of it. Comparable in size to the commit that introduced the table.

**Rejected.**

- *Keeping the Gemini row because the adapter is harmless* — rejected. It is not harmless: adoption
  writes the file, the readme listed the host, and a person could reasonably read all that as support.
  An adapter for a dead product is the most expensive kind of dishonesty here, because nobody will ever
  get a failure from it.
- *Adding Antigravity in the same change that removes Gemini* — rejected, and this is the discipline the
  episode argues for. Its surface needs the same verification the others got, from its own reference
  rather than from the claim that hooks "migrate unchanged", and most of the evidence about the
  empty-object behaviour is version-specific bug reports rather than documentation. Writing a row from
  that would repeat the mistake with a different fact.
- *Trusting "hooks, subagents and skills migrate unchanged"* — rejected as the specific sentence that
  would have caused it. It is Google's migration guidance and it is true at the level of concepts; the
  event names, the config path, the payload shape and the allow value all changed.
- *Treating the retirement as a reason to narrow the framework to one host* — rejected. The adapter cost
  Copilot one row and found two real defects doing it. The lesson is to check that a product serves, not
  to stop being portable.

### D-51 — Silence is the principle; where a host forbids silence the neutral word stands in

**Governs:** §12, §12.1

**Decision.** D-39 said a refusal is written and an allow says nothing at all. Antigravity requires a
`decision` on every pre-tool call, so nothing is not an available answer there. The framework writes its
**neutral** value instead — `ask`, documented as prompting while respecting the person's existing
grants — which is what silence accomplishes on the other two hosts: the question goes back to the
person's own permission flow rather than being answered by the gate. The word is a field on the host's
row, `NeutralDecision`, and null on that field means silence. D-39's principle is unchanged; only its
spelling turned out to be host-specific.

**Why D-39 could not simply be applied.** Its reasoning was about *overriding the host*: an explicit
`permissionDecision: "allow"` is not silence, because Claude Code documents it as bypassing the
permission system — so a policy with no opinion would stop the host asking a person about the very tools
the hook matches. On Antigravity the five values are `allow`, `deny`, `ask`, `force_ask` and
`deny_unless_prior_grant`, and `decision` is mandatory. `allow` is the same bypass D-39 refuses.
`force_ask` is the same override in the restrictive direction, which D-39 also considered and rejected.
`ask` is the only value that leaves the person's own settings deciding, so it is the only one that means
what the empty object means elsewhere.

**Why this is not a loophole in D-39.** The thing D-39 protects is the host's own gate, not the literal
emptiness of the output. Writing `ask` where the host has no empty option preserves what D-39 is for; the
alternative — writing `allow` because it is nominally the "nothing is wrong" answer — would destroy it,
on a host where it is also reported not to work.

**Why the turn end is not governed there.** Antigravity has a `Stop` event, and sending a turn back is
`decision: "continue"`. But a turn-end refusal is only safe where the payload says the agent is *already*
continuing from a previous refusal: without that, the gate refuses, the host re-enters the loop, the gate
refuses again, and the turn never ends. Claude Code and Copilot both supply `stop_hook_active`.
Antigravity supplies `executionNum`, and its own documentation says that increments per attempt without
signalling prior continuations, plus `fullyIdle`, which is about background work rather than about
retries. Neither is a guard somebody should infer. So `TurnEndEvent` is null for that host — the first row
to use that value for its documented purpose — adoption writes no such block, and the command line
refuses the combination by name. The shape for the day a guard is documented is written and tested
anyway, so the change then is a row field rather than a new branch.

**Why a third ownership mode.** Antigravity's `hooks.json` is a map of named hook groups rather than one
hooks object, so the framework owns the key it named and every sibling key is a hook somebody else wrote.
That is cleaner than Claude Code's case, where the framework owns entries *inside* a shared object and has
to find them by the command they run. `ConfigOwnership.Section` replaces one top-level key and leaves the
rest of the file untouched, which also makes an uninstall the removal of a key.

**What is not established.** No Antigravity session has had a tool call refused by this. The adapter is
conformance-tested against Google's hooks reference and the generated configuration matches the documented
schema, and that is a different claim — the same distinction D-32 draws for the Azure DevOps pipeline and
D-47 for the Copilot install. Two host properties also sit outside the framework's control and are
recorded in the install guide rather than worked around: the workspace configuration loads only in a
folder the person has marked trusted, and the skills arrive through that host's own plugin mechanism
rather than through Agent Plugins.

**Rejected.**

- *Writing `allow` on a call the policy has no opinion about* — rejected twice over. It is the bypass
  D-39 exists to refuse, and it is independently reported not to permit the call on that host, so it would
  be both wrong in principle and broken in fact.
- *Writing `force_ask`* — rejected. It prompts even where a person has already granted, which overrides
  the host in the restrictive direction. D-39 weighed exactly this for `ask` on Claude Code, where `ask`
  has that behaviour; on Antigravity the two values are distinct and `ask` is the deferential one.
- *Treating the empty object as good enough and letting the host decide what to do with it* — rejected.
  Reports of that host denying every tool call on a hook returning `{}` are the shape of the risk, and a
  gate that refuses every call is not a safer failure than one that permits them: it makes the agent
  unusable, and the response to an unusable hook is to delete it.
- *Governing the turn end on an inferred guard* — rejected. `executionNum > 1` is a plausible reading of
  an undocumented integer, and a wrong reading is an endless turn: the worst possible failure for a hook
  that fires when somebody is waiting for their work to finish.
- *Owning `.agents/hooks.json` outright, because the framework writes a whole section of it* — rejected
  by D-40. The path belongs to the host and a team's own groups live beside the framework's, so owning the
  file would destroy them and report it as "updated".
- *A fourth entry shape for Antigravity's flat-list events* — rejected as unnecessary. `PreInvocation`,
  `PostInvocation` and `Stop` take a flat list of handlers where `PreToolUse` takes the grouped form, and
  the framework configures none of the flat ones. A shape with no writer is a shape nothing checks.

### D-52 — A gate decision is drafted to a file and placed by renaming it

**Governs:** §5.3

**Decision.** `sdlc draft approval` writes the **complete** ledger it would produce to
`approval.<decision>.draft.md` in the cycle directory, beside the ledger it would replace, and prints
exactly those bytes with the rename that records them. The person renames it. Nothing else changes: the
pre-tool hook still denies every agent write to the ledger, now including every spelling of a move onto
it, and there is still no command that places one.

**Why.** The flow it replaces asked a person to splice two blocks printed at two different
indentations — the entry at its real YAML indent, a header template at a four-space display indent, with
a `<the entry above>` placeholder between them. Placing a first approval therefore meant dedenting one
block and not the other and substituting by hand, through a terminal and a clipboard. A header at indent
two above a `decisions:` at indent nought reads correctly and parses as nothing, which is what arrived:
`Did not find expected <document end>`, no line number, on the one file in the system a person writes.

**What made it a trap rather than a nuisance.** The drafter read the ledger before printing, so a
mis-placed entry took `draft approval` and `status` down with it — the one command that would have
handed over the correct text refused to run until the YAML was fixed by hand. The fix for that is
separate and stands on its own: an unreadable ledger is a gate **refusal**, not a failed result, for the
same reason `UnreadableRound` is. "Could not tell" must never read as "clean", and the recovery path has
to survive the most likely malformation.

**Why the binary writes the draft and not the skill.** An agent allowed to write it would be authoring
approval text with its own hands, and the hook would need a rule naming which file beside the ledger an
agent may write — the first conditional hook rule, which D-09 says is where a bypass would live. A
command a person's shell ran moves no rule.

**Why the decision is in the file name.** The rename is the act, so it is where the decision has to be
legible: somebody moving `approval.denied.draft.md` types `denied` on the way. A single
`approval.draft.md` would let an approval and a denial look identical at the moment of recording one,
and a rename is a lower-attention act than transcribing ten lines — which is the one real thing the
clipboard bought.

**Why a revisit reproduces what stands, verbatim.** The ledger is append-only and the last entry stands,
so a rename that replaced a one-entry ledger with a one-entry file would discard a decision. The draft
therefore carries every recorded entry above the new one, copied fence to fence rather than re-emitted
from the parsed entries: a reason is prose a person wrote, and round-tripping it through a YAML emitter
is how a quoted colon becomes a different document. This also retires the second cost §5.3 used to
name — a first entry being a creation and a revisit an edit — because both are now one rename.

**Rejected.** *A skill writing the draft* — D-09's conditional rule, above. *An `sdlc approve` command* —
precisely the exception D-09 refuses to create; the hook rule set is absolute because there is nothing
for an exception to live in. *Keeping the paste and merely printing the whole file at one indentation* —
considered, and it would have prevented this particular failure. Rejected as the lesser half: the
clipboard round trip adds no governance, and a terminal that soft-wraps or a copy that picks up a prompt
prefix reintroduces the same class of defect. The file is the artifact; printing a picture of it and
asking for a transcription was the mistake. *A single `approval.draft.md`* — above. *Re-emitting carried
entries from the parsed ledger* — above.

### D-53 — A solution may be local, and the platform is recorded rather than inferred

**Governs:** §5.3, §9, §15.2

**Decision.** `--platform` takes a third value, `local`, for a repository with no remote. It writes no
pipeline. The solution document gains a third key, `platform`, which adoption writes; absent, it reads as
GitHub. `doctor` reports the guarantee as `elsewhere` on a local solution, naming what is missing and the
command that installs it, instead of reporting a problem.

**Why.** Adoption offered two platforms and defaulted to one, so somebody trying the framework on a
repository with no remote had to name a service they were not using. That wrote a pipeline nothing would
ever send a request to — the same failure D-32 names about an unrun pipeline, which "looks exactly like a
gate" — and then `pr` reached for `gh` or `az` with nowhere to push.

**Why the key, and not inference.** A solution with no pipeline is either local by choice or a GitHub
install that is broken, and nothing on disk tells those apart. Inferring meant `doctor` reporting every
local repository as missing the one check that is the guarantee: true, useless, and indistinguishable from
the report that means something. Recording it is what lets the diagnosis be a sentence rather than a
guess.

**Why absent reads as GitHub, which is the strict reading.** Every solution adopted before the key existed
chose GitHub by default, so any other reading would silently reclassify them and exempt them from a check
they are relying on. A *misspelled* value still fails — `gitub` is a typo, and reading it as GitHub would
hide it. The same reasoning puts GitHub in the fallback when the document cannot be read at all: an
unreadable file must not buy an exemption.

**What this deliberately does not do.** It does not make the guarantee optional in a solution that has a
remote, and it does not soften what is lost. §13's pull-request check is still the only non-bypassable
layer, and since D-78 nothing on one machine stands in for it. So `doctor` says so on every run, the
`init` skill says it once when the choice is made, and the `pr` skill says it again when somebody
reaches the point of wanting a remote — three places, because a cost stated only at adoption is a cost
nobody remembers paying.

**Rejected.** *Inferring the platform from the git remote* — a remote can be added without adoption being
re-run, so the inference would be stale exactly when it mattered, and a repository with two remotes has no
single answer. *Writing a pipeline anyway and letting it sit unreachable* — D-32's failure. *Treating local
as a `Problem` in `doctor`* — a check that reports a correct install as broken is a check people learn to
skip, and it would take the real problem with it. *Making it a `Sound` pass* — the opposite error: the
guarantee genuinely is not installed, and a green tick saying otherwise is the one thing this document
opens by naming. `Elsewhere` is the outcome that already means "real, and not the binary's to settle".
*A fourth key recording the remote URL* — adoption does not need it, `git` already owns it, and a copy
would go stale.

### D-54 — The scaffold maps a liveness route, and a fitness function keeps it

**Governs:** §11.1, §11.5

**Decision.** The scaffolded host registers health checks and maps `/health`. An architecture test,
`The_host_still_answers_whether_it_is_up`, reads the host's source and fails the build when either the
registration or the route is gone. `techstack.md` declares it, and it is the one row there that binds.

**Why enforced rather than declared.** A `techstack.md` row is a default a plan may depart from by saying
why (`CON_13` — named here because that is the rule this decision was taken against; `CON_15` is the rule
today, and D-59 records why), which is right for a database or a UI framework and wrong here, because the cost of the
omission is not paid by the person who chose it. A process with no liveness route is one an orchestrator
cannot distinguish from a process that is up and broken, so it keeps routing traffic to it — and that is
discovered in production by somebody who did not delete the line. That asymmetry is exactly what a
fitness function is for, and it is the same argument D-36 makes about a ban that ships with the surface it
governs.

**Why it is not an `ApiResult` endpoint, and has no `Endpoints` holder.** `Every_endpoint_returns_the_envelope`
requires any holder named `*Endpoints` to return the envelope. A health route's caller is a load balancer
or an orchestrator, which understands a status code and the framework's own payload and has never heard of
this solution's envelope — so routing liveness through it would make the one caller nobody can change
parse something unfamiliar. Going through the framework's own `MapHealthChecks` means the envelope rule
needs no exception, and an exception is where the next leak goes.

**Why the registration is checked as well as the route.** `MapHealthChecks` without `AddHealthChecks`
throws at **startup**, not at build, so a half-removal would pass the build and fail when the process
came up — the failure mode furthest from the edit that caused it.

**Why it reads source rather than reflecting.** The route is wired inside `Main` and no type records that
it happened. The same shape as `The_frameworks_response_factories_are_still_banned`, for the same reason:
what is worth defending is a line somebody can delete, and a rule that cannot see the deletion is prose.
The rule asserts the host file exists before reading it, so a moved host fails loudly instead of
inspecting nothing and passing.

**Rejected.** *A `LOC_` constraint* — binds one solution, and this belongs to every solution the profile
scaffolds. *A global `CON_`* — forbidden: no global constraint may name a framework, and health checks are
ASP.NET Core's. *Readiness checks alongside liveness* — a readiness probe asserts dependencies are
reachable, and the scaffold has no dependencies to assert; shipping an empty one would be a check that
cannot fail, which is the vacuous success this framework spends most of its rules avoiding. The comment on
the registration says where a real check goes. *An HTTP test that boots the host and calls `/health`* —
better evidence, and it needs a test host package the profile does not carry yet; the cycle that adds an
integration layer should add it then rather than this one adding a package for one assertion.

### D-55 — An app host groups its containers under one Compose project label, run id included

**Governs:** §10.2

**Decision.** A solution's AppHost labels every container it starts with `com.docker.compose.project`
— the solution's name under `local`, `{solution}-{SDLC_RUN_ID}` under `batch` — plus
`com.docker.compose.config-hash`, without which Docker Desktop does not recognise the set as a
project, and `com.docker.compose.service`, without which the rows fall back to container names.
§10.2 carries the row. Nothing in the framework implements it, which is the arrangement the run-mode
variables already have and for the same reason.

**The solution's own `AGENTS.md` names both labels, because it is the only one of these documents a
cycle can read.** §11.5 is explicit that a session inside a governed solution cannot read a file that
lives in the plugin, so this page is not a carrier however carefully it is written. The first draft of
the template named `com.docker.compose.project` alone and left `config-hash` here — which would have
had a cycle produce the ungrouped configuration this decision was written to rule out, with the page
claiming the grouping worked. A contract is worth what the document that reaches its implementer says,
and `AGENTS.md`'s rule that no document restates what another owns does not extend to one a reader
cannot open.

**Why this was measured rather than reasoned.** The project label alone was tried first and does not
work: four containers sharing it stayed flat in Docker Desktop 4.49.0. A real three-service Compose
stack ran as the control, and a hand-labelled imitation was indistinguishable from it in the
container list — which is what established that `config-hash` is the missing piece, that its value is
opaque, and that no compose file has to exist on disk. A decision written from the project label
alone would have been wrong in the direction that looks right: the containers would have stayed
ungrouped while this page said they were grouped, which is the shape of enforcement §2.1 is written
against.

**Rejected.** *Shipping an AppHost template to carry the labels* — F-24 and D-38 stand: an AppHost is
conditional (§11.1), and a scaffold that wrote one would either give every solution a host it does
not need or make `Scaffold.Files` conditional for the first time, which is a large change to buy a
label. *A `PRO_nn` on `dotnet-default`* — a constraint needs an artifact to judge and no profile
ships an AppHost, so the rule would bind nothing while sitting on the page looking enforced.
*Setting `com.docker.compose.project.config_files`* — optional, buys no grouping, and its only effect
is to silence a `docker compose ls` warning; pointing a contract at a deliberately absent file to
quiet a CLI costs more in the reading than the warning costs in the using.

### D-56 — A fourth key records the standard, and an adopted solution can opt in to the profile's

**Governs:** §8.3, §9, §11.3

**Superseded in part by D-77.** The key, its two values and what it decides all stand. The flag does
not: `sdlc init --adopt-standard` is gone, the stack files it wrote are rows in `techstack.md` brought
by a cycle, and the key is moved by a draft. Two things below read differently as a result — the one
incoherent state no longer exists, and the rejected alternative of declaring this in `techstack.md` is
what D-77 does, for reasons that entry gives.

**Decision.** `solution.md` takes a fourth key, `standard`, with values `existing` and `profile`. It
decides which conventions a plan holds new work to; `origin` no longer decides that and only supplies
the value when the key is absent — `scaffolded` reads as `profile`, `adopted` as `existing`, so every
solution adopted before the key existed reads exactly as it already behaved. `sdlc init
--adopt-standard` records `profile` on an existing codebase and writes the stack files an adopted
solution otherwise never gets.

**Why two keys rather than a mutable origin.** The origin is a historical fact and D-09 protects the
whole file to keep every hook rule absolute. Letting the origin move to express an opt-in would make
*where this code came from* a preference, and the first solution to flip it would have a file claiming
the framework wrote code it did not. Two keys cost one line in a protected file and leave the fact
alone.

**Why a flag rather than a default.** These files apply a convention to code that never agreed to one.
`Directory.Build.props` makes warnings errors, so adoption writing it unasked would hand a team a
repository that no longer builds, on day one, over files nobody touched — the worst possible first
impression of a framework whose whole argument is that it does not break what it governs. A flag puts
that cost with whoever chose it. `Once` semantics do the rest: an `.editorconfig` the repository
already had is kept, so the opt-in fills gaps and overwrites nothing.

**What the flag does not do.** It does not migrate existing code, and §18 keeps both that and
baselining as non-goals. Nothing is recorded as forgiven, no existing violation is listed, and the
warnings the new files raise on old code are the cost of the opt-in rather than a finding against
anybody. Moving the code is a cycle, with an intent, a plan and an approval.

**The one incoherent state, named rather than designed away.** On an update the flag writes the files
and cannot write the key, because `solution.md` is protected and adoption creates protected files
without ever modifying them. So the keys are printed for a person to place, exactly as every other
protected file works, and `Response.StandardPending` carries it to the report — which says that until
the paste happens the recorded standard stands and every plan is still held to the surrounding code.
Keying the stack files on what the run *asks for* rather than on what the document *records* is what
makes the flag do anything on an update, which is where a migration is actually decided, months after
adoption.

**Rejected.** *Letting `--adopt-standard` write `solution.md` on an update* — per-key writes to a
protected file would be the framework's first conditional hook rule, which is where a bypass would
live (D-09). *Declaring the migrated scope in `techstack.md` instead* — unprotected and cycle-owned,
so it needs no paste, and it could carry a per-area migration the single key cannot; rejected because
the stack files are repository-wide, so a per-area record would describe a precision the mechanism does
not have, and `techstack.md` declares what a solution *is* rather than which rules bind it. Worth
revisiting if per-directory `.editorconfig` scoping is ever built. *Reading the presence of the stack
files as the record* — an old repository plausibly has its own `.editorconfig`, which `Once` keeps, so
presence proves nothing. *A `baseline` key suppressing warnings on existing files* — §18, and it is the
thing this design is written against: a file that looks enforced and is not.

### D-57 — The components live in a Razor class library, and `Ui` is a role the rules name

**Governs:** §11.3.1

**Decision.** A solution's Blazor components live in `src/<solution>.Ui`, a Razor class library, and
that is where MudBlazor is referenced. `Web` references it and holds no component package of its own.
Both roles sit in the architecture test's two tables and neither project is written by the skeleton,
the same way `Web` already was.

```
Contracts   -> nothing, and no package reference either
Application -> Contracts
Api         -> Application
Ui          -> Contracts          MudBlazor lives here
Web         -> Contracts, Ui      the WebAssembly packages, and nothing else
```

**Why, and the honest version is that this was already decided and could not be done.**
`techstack.md` has declared MudBlazor for ui components and a Razor class library for shared UI since
the profile shipped. The architecture test it ships beside admitted only
`Microsoft.AspNetCore.Components.WebAssembly*` in a `Web` project, allowed `Web -> Contracts` and
nothing else, and had no role for a class library at all. So every road the stack file pointed down
failed a test the same profile wrote: MudBlazor in `Web` fails the package rule, a `Ui` project fails
`Every_project_under_src_is_named_in_both_rules` on arrival, and `Web -> Ui` fails the direction rule.
A plan following the declared stack had to amend the scaffolded test to do it.

That is not a defect in either file. They were written separately and never read against each other,
which is the failure mode the framework exists to catch in a cycle's documents and had no instrument
pointed at its own. It surfaced in a real run: a cycle dropped MudBlazor and argued the departure
honestly, citing the package rule as one of its two reasons, and produced a page of unstyled markup
while every gate stayed green.

**Why the library from the first component rather than the second host.** The alternative was to let
`Web` hold components until a second host appears and move them then. It is cheaper on day one and the
move is the expensive part: every component, every namespace, every test that renders one, done by the
cycle that was trying to add a phone app. The cost of deciding it now is a project with one consumer
until a second host exists, which is a project that compiles and has an inhabitant rather than an empty
one waiting to be filled.

**This is the one place the layout departs from D-38's bar for a new project**, which is two occupants
in two projects, and the departure is narrower than it looks. That bar refuses a project with no
inhabitant, because it fills with whatever arrives. `Ui` has its inhabitant on the first day. What it
lacks at first is a second *consumer*, and a project defined by what it holds does not drift the way
one defined by what is left over does.

**Why MudBlazor is permitted rather than required.** `techstack.md` says of itself that it is a
declaration of defaults rather than a set of rules and that nothing in it binds by itself. A test that
*mandated* MudBlazor would contradict the document it exists to agree with, and a trivial surface is
entitled to plain markup. What makes an unused default visible is the plan saying so, which is
`CON_13`'s job rather than this one's.

**What it costs, stated rather than discovered.** A solution with one host carries a project with one
consumer. The name is load-bearing in a way nothing else in the layout is — the role is read off the
project name, so a library called `Components` or `Shared` builds nothing and fails asking for a table
row, which is why `techstack.md` now names the project rather than describing it. And `Web` keeps a
package row that admits the WebAssembly family by prefix, so the grant there stays wider than the exact
matches elsewhere.

**Rejected.** *Admitting MudBlazor in `Web` and making the library conditional on a second host*, the
shape the AppHost row already uses — rejected on the move: components are not processes, and relocating
them later touches every file that renders one. *Leaving `techstack.md` as the thing that changes* —
demoting MudBlazor to available-rather-than-default, which removes the contradiction by removing the
declaration, and returns the profile to having no opinion about what a screen looks like. *A role for a
MAUI host at the same time* — nothing prescribes one yet, and a table row for a project nobody has is
how a table starts describing a repository that does not exist.

### D-58 — The plan's reader is given the stack file, because the rule about it is otherwise undecidable

**Governs:** §6

**Decision.** The fresh reader judging a plan is handed four things: the constraints in force, the plan,
the spec above it, and the solution's `techstack.md`. On an intent or a spec round it is handed the
first three, unchanged.

**Why.** `CON_13` forbids a plan that reaches for a package, pattern or layer `techstack.md` does not
declare without saying what the declared default would have cost. The reader was never given
`techstack.md`. So the only departures it could object to were the ones the plan itself named and
explained — which means the rule fired on the document that confessed and was silent on the document
that did not. A rule that catches the honest author and misses the careless one is worse than no rule,
because the panel still says it was checked.

**How it was found, which is the part worth keeping.** Round one of a real plan raised the gap itself,
in the findings record, and then declined to act on it: it observed that nothing in the document said
whether the component-test package was the declared default, an undeclared addition, or a replacement
for something the stack named, and recorded that it was "not raised as blocking because the document
does not itself establish that `techstack.md` fails to declare bUnit". The mechanism named its own
blindfold in writing and the round went green. Four further rounds followed on the same document, none
of which could see the file either, and the solution shipped missing two things its stack declares.

**Why this is not the context D-49 refuses.** That entry rejects handing the reader the earlier
findings — their ids, statements and history — on the grounds that it is most of what the new process
was opened to withhold, and the rejection is specific to the cycle's own record. `techstack.md` is not
the cycle's record. It predates the cycle, it is not written by the author being judged, and it is the
document one of the constraints is *about*. It is the same category as the constraint set the reader is
already handed; withholding it was never a decision, only an omission that read like one.

**Why a plan only.** `CON_13` applies to a plan and nothing else. On an intent or a spec round the file
would be material with no rule to serve, and material with no rule to serve is the definition of what
this prompt excludes. The boundary is the rule's `Applies to` rather than a judgement about how much
context is too much, which is what keeps it from widening one artifact at a time.

**An empty stack is pasted rather than omitted.** An adopted solution's table starts empty, and a
reader handed no block cannot distinguish "this solution declares nothing" from "nobody showed me". The
first is a fact about the solution that makes `CON_13` vacuous; the second is a reader that should not
have judged the rule. The same reasoning as `## Open` being required when empty (D-08).

**What it does not fix.** `CON_13` still only forbids *reaching for* something undeclared. A plan that
silently fails to apply a declared default breaks no rule, and the reader now holding the stack file can
see that gap without being able to call it one. That is a separate question about what the rule should
forbid, and this entry does not answer it — D-59 does, and `CON_15` is the rule the reader is handed
`techstack.md` to judge today. The paragraphs above name `CON_13` because that is the rule this decision
was taken against.

**Rejected.** *Giving it to every round* — the reach that turns a fourth input into a general licence,
and there is no rule on an intent or a spec it would serve. *Having the binary assemble the prompt* —
the skill composes it today and a command that built it would need its own model and credentials to be
worth anything, which is D-01's argument about why a tool call is not a fresh reader. *Leaving `CON_13`
undecidable and deleting it instead* — considered, and rejected because the rule is the only thing
standing between a declared stack and a stack nobody consults; the fix is to let it be judged.

### D-59 — Departing from a declared default is a departure in both directions

**Governs:** §7.5

**Decision.** `CON_15` replaces `CON_13`. A plan departs from `techstack.md` either by reaching for
something it does not declare or by leaving something it declares unapplied in work that calls for it,
and both have to be said out loud in `Shape and departures`. `CON_13` keeps its id and stays on the
library's page verbatim, gaining `Superseded-by`.

**Why.** `CON_13` forbade only the first half. A plan adding an undeclared package had to argue for it;
a plan silently skipping a declared one breached nothing. So the rule objected to the author who was
adding and said nothing to the author who was leaving out — which is both the cheaper mistake and the
one nobody sees afterwards, because an absence leaves no diff hunk to read.

**What it cost, which is how it was found.** A solution adopted on the default profile shipped with no
api description and no tracing registration, each of which `techstack.md` declares and one of which the
same file calls not conditional. Its plan asserted that nothing in its shape departed from the declared
stack, enumerated four concerns and generalised from them. Five interrogation rounds raised no
objection and were right not to: no rule had been broken. The gap started earlier than the plan — the
scaffold templates write neither — so the cycle inherited a non-conformance it had no instrument to
see and no rule obliging it to look.

**Why a supersession rather than a revision.** The library's own front matter settles it: a revision is
new wording for the same `Forbids` clause, and a change to what is forbidden is a new constraint. This
changes what is forbidden. The mechanism was built and had never been used — this is the first
supersession the library has carried, and it is also what separated two numbers that had been equal by
coincidence: entries on the page, and rules in force. `sdlc constraints` already distinguished them.

**Why "in work that calls for it" is in the clause.** Without a scope, a plan touching one endpoint
would owe a paragraph on why it did not use the message bus, the cache, the document store and the
machine-learning runtime. The scope is also what keeps the rule admissible: deciding whether work calls
for a default needs reading comprehension, which is the second of the three tests a constraint passes,
and a mechanical version of this rule would fire on every plan.

**Saying why remains enough.** This does not make a declared default mandatory, and `CON_13`'s argument
survives intact: a default that cannot be departed from is a cage, and the first genuinely unsuitable
case would see the whole file ignored. What changes is that an omission is now a departure like any
other, arguable at the one gate before code exists.

**Depends on D-58.** Widening the rule while the fresh reader could not see `techstack.md` would have
added an obligation nobody could judge. The reader was given the file first, deliberately.

**Rejected.** *Revising `CON_13` in place* — forbidden by the library's own rules, and it would make
every finding that cited `CON_13` unreadable against the rule it was actually judged under. *A second
constraint covering omission, leaving `CON_13` live* — two rules for one idea, and a plan would have to
be read twice against what is plainly a single question. *Making the declared defaults binding instead*
— that is an architecture test's job where a row is worth enforcing, as liveness already is, and it is
a different decision from this one.

### D-60 — The scaffold ships observability and an api description, and a fitness function holds the names together

**Governs:** §11.5

**Decision.** A scaffolded solution gains a fifth project under `src/`, `ServiceDefaults`, holding the
OpenTelemetry registration and the kernel's `AddTraceResultLogging` configured with pinned source and
meter names. Every host calls `AddServiceDefaults`. The api generates an OpenAPI document, renders it
with Swagger UI and redirects `/` there, all three in development only. `ObservabilityTests` is a new
architecture test holding the pieces together.

**Why the names are pinned rather than defaulted, which is the whole of this entry.** The kernel writes
spans to an `ActivitySource` whose name comes from `TraceResultOptions`, and OpenTelemetry collects only
from sources named in `AddSource`. Those are two strings in two calls, and when they disagree every
span is discarded at the point it is created. There is no exception, no warning, and nothing to see — a
dashboard with no data is indistinguishable from a service with no traffic.

That is not a hypothetical. In the codebase this kernel was lifted from, the source was named
`TraceResult` and the registration asked for the application's name. A hundred and fifty-eight handlers
were instrumented, every one correctly, and not one span was ever collected. The meter went the same
way: the operation counter, the failure counter and the duration histogram were recorded into a meter
nothing subscribed to, while the instrumentation packages' own meters kept the dashboard looking
populated. Nothing failed, so nothing was fixed.

**Why not the kernel's default.** It defaults both names to the process name, which coincides with what
`AddSource(builder.Environment.ApplicationName)` asks for — usually. Measured rather than assumed:
under `dotnet run` and as a built executable the process name is the assembly name and they match;
under `dotnet app.dll`, which is how a container starts one, the process name is `dotnet` and they do
not. Working in development and silent in production is the worst shape this failure can take, so the
scaffold names both explicitly and a test asserts that the same constant is used on both sides.

**Why a project rather than an extension in the api.** The names have to be identical in every host or
traces from two of them do not join. One project is the only arrangement where that is structural
rather than remembered, and a solution's second host is exactly the moment nobody is thinking about it.
It takes only the observability half of Aspire's service defaults: liveness stays in the api, where it
already is and where `EndpointTests` already guards it (D-54), because two files answering for one
route would leave the fitness function watching the wrong one.

**The viewer and the generator are separate packages.** `Microsoft.AspNetCore.OpenApi` produces the
document, which is the declared default and what a client generator reads; Swagger UI only renders it.
Microsoft stopped shipping a UI in the templates at .NET 9, so a browsable page needs a third-party
package either way — and keeping the two apart means swapping the page never changes the document.

**Development only.** The document names every route, field and status the process answers, which is a
map for anybody who should not have one. Publishing it is a decision a plan can make and say so.

**What it costs.** Five packages a solution did not carry before, and a project with one consumer until
it has two hosts — the same cost D-57 took for the component library, for the same reason. The exporter
is registered and inert unless `OTEL_EXPORTER_OTLP_ENDPOINT` is set, so a solution with no collector
pays registration and nothing else.

**Rejected.** *Leaving the row declared and unapplied* — which is what `CON_15` now forbids and what
this entry exists to end. *Taking Aspire's service defaults whole* — service discovery and HTTP
resilience are real, and neither is something the profile has decided; adopting them by copying a
template would be the silent half of a departure. *Binding the Azure Monitor exporter* — the stack file
names it as the destination, and OTLP is how a process reaches it, so the exporter choice belongs to
whatever deploys the solution rather than to the scaffold. *Asserting the names match by comparing two
string literals* — a test that compares two literals passes the day somebody changes both; the constant
is what makes them unable to drift, and the test guards the constant being bypassed.

### D-61 — Covering an outcome means covering all of it

**Governs:** §7.5

**Decision.** `CON_16` replaces `CON_04`. A spec breaches it by leaving a stated outcome with no
criterion at all, as before, and now also by covering only part of one — unless the remainder is
carried by another criterion or named in `Out of scope`. `CON_04` keeps its id and stays on the
library's page verbatim with `Superseded-by`.

**Why.** `CON_04` asked whether each outcome had a criterion. That catches the outcome dropped whole,
which is the loud failure. It does not catch the outcome quietly narrowed, which is the common one and
much the harder to see: a criterion covering half of an outcome still traces to it, still reads as
derived, and satisfies a coverage check exactly as well as one covering all of it.

**What it cost, which is how it was found.** An intent asked for "a die on the screen showing a number
between 1 and 6". The spec's criterion read "displays a face value that is an integer from 1 to 6" —
the same sentence with the thing the person asked to look at removed. The plan then dropped the
component library for defensible reasons, and the build rendered a numeral in a bare paragraph tag.
Every gate was green at every step, correctly, because no rule had been broken. The person who asked
for it opened the page and asked whether the application was working.

**Why this is not `CON_05` in reverse.** `CON_05` forbids a criterion no statement in the intent
supports, and the narrowed criterion is fully supported — it is derived from the outcome, just not from
all of it. Gaps, creep and narrowing fail differently and are remedied differently: a gap sends you
back for another criterion, creep sends you to delete one, and narrowing sends you to widen the one
that is already there. Keeping them separate is the same reasoning `CON_05` records about itself.

**`Out of scope` is the exit, and naming it is what keeps the rule from deadlocking a spec.** An
outcome can have a part no test can reach — the usual case is judging how something looks, which
`CON_12` already keeps out of a criterion. The rule does not demand that part be tested. It demands
that dropping it be written down, which turns a word going missing into a decision a reader can
disagree with at the gate.

**And the mechanism is in the spec skill rather than the rule.** A criterion carries the outcome's own
words rather than a paraphrase of them, so the difference between what was asked for and what is being
checked is visible on the page instead of resting on a reader remembering the intent. Nothing
downstream compares the two again: build implements the spec and verify checks the spec.

**Rejected.** *Revising `CON_04` in place* — forbidden by the library's own rules, and it would make
every finding that cited `CON_04` unreadable against the rule it was judged under. *A mechanical check
that every significant word of an outcome appears in some criterion* — it fails on synonyms and passes
on a criterion that quotes the words and tests something narrower, which is the failure dressed as the
fix. *Having verify compare the spec to the intent* — verify derives from the evidence and the diff
(`CON_08`), and giving it the intent would make it an author of criteria rather than an auditor of
them; the comparison belongs at the spec gate, before anybody has built anything.

### D-62 — The solution document is drafted to a file, like a gate decision

**Governs:** §8

**Superseded in part by D-94.** Adoption no longer writes the document with a placeholder of its own: it
writes the drafter's prompt as a draft, and a person places it. Everything here about the drafter —
carrying the keys and the prose through, a prompt rather than invented prose — stands.

**Decision.** `sdlc draft solution` writes a complete solution document beside the real one and prints
the rename that places it, the same shape D-52 gave a gate decision. It carries the four keys through
exactly as recorded and any prose already written through unchanged; only the shipped placeholder is
replaced, and by a prompt rather than by invented prose.

**Why.** Adoption printed the document for a person to paste, and in a real adoption it was never
pasted. The file sat on `Replace this with a paragraph a newcomer could read` for the life of the
cycle, so every plan in that solution was written against a document that said nothing about what the
solution was for or what good looked like in it. Nothing failed — nothing reads the prose — and the
cost landed on the person who later wanted to know. A block to paste is a step somebody has to
remember; a rename is one command.

**Why it carries the prose through rather than regenerating it.** A draft that replaced the body would
make the rename destructive for every solution that had written one, which is most of them after the
first week. Carrying it through is what makes "rename this over that" safe to say without qualification
— and it is the reason this can be offered at all rather than only at adoption.

**Why it carries the keys through rather than recomputing them.** The origin is a historical fact, the
standard decides which conventions new work follows, and the platform decides whether a pull-request
check governs the merge. A draft that defaulted any of them would reclassify a solution by being
renamed: a `local` solution would come back as `github`, and `doctor` would then report a broken
install rather than a recorded choice (D-53). Changing a key stays a separate act with its own drafter.

**Why a prompt where the placeholder was.** This knows the four keys and knows nothing about what the
solution is for. Writing a plausible paragraph would be the tool asserting something only a person can
say, and a sentence nobody wrote is worse than a blank because it reads as settled.

**The protection does not move.** Every agent write to the real file stays denied, the binary writes
only the draft, and nothing here knows how to place it — the same division D-09 and D-52 already rest
on. What changes is the cost of doing it right, not who is allowed to.

**Rejected.** *Letting adoption write the file outright* — it is one of the four a person writes, and
an exception for "only the first time" is the conditional rule D-09 says is where a bypass would live.
*Folding this into `draft profile`* — that drafter changes a key, this one gives you the whole file;
one prints a decision and the other preserves what is already there. *Having the draft fill the prose
from the adoption interview's answers* — tempting, and it would put words in the person's mouth at the
one moment they are least likely to read them closely.

### D-63 — A citation is the rule's id and its own line, frozen into the round

**Governs:** §6.1, §7.1

**Decision.** A finding's `cites` is one object carrying the constraint's id and the one line its
heading states, copied verbatim from the set the round was judged against. Every output that shows a
citation shows the line with it — the status panel, the findings history, the suggestions listing, a
gate refusal and an approval draft. A citation without a heading is rejected when the round is read
back, at every severity. It stays one citation and does not become a list.

**Why.** A bare `CON_03` is an index entry. It says a rule was breached without saying which, so the
only way to read the finding is to resolve the id against the library — which nobody does, and which
nothing downstream obliges them to do. Five renderers printed the id alone, and the one that matters
most is the status panel, because that is where a person meets a blocker when deciding what to do about
it. `CON_10.2` requires a gate refusal's reason to say what has to change, and that is not a judgement
anybody can make from an id.

**Why it is one object rather than two fields.** §7.1 already calls a constraint's id and its one-line
statement together the constraint's *name*, so this is the pair the design describes rather than a
second arrangement of it. Two sibling fields can be written apart and drift; one object cannot be
half-filled without the reader noticing.

**Why it is frozen rather than resolved at render time.** A round is already a historical record pinned
to the hash of the artifact above it, and the heading is the wording the reader actually judged against
— which is what somebody reading a finished cycle months later needs, not whatever the library says by
then. Nothing in a repository records which build of the global library judged a cycle:
`framework_version` is deliberately the artifact format and not the package version, so the wording was
otherwise unrecoverable. Resolving at render time would also have made `sdlc status` and the gate fail
whenever the library did not parse, which is a new way for two commands that do not read it today to
break.

**Why this is not the copy `CON_09` forbids.** That rule forbids an artifact reproducing a constraint
*instead of* citing it, and the cost it names is two live copies diverging with nothing to say which
binds. Neither applies: the heading sits beside the citation rather than in place of it, and it is
evidence of what was read rather than a second authority. What keeps the copy from becoming a
paraphrase is that the reader is told to copy the line verbatim and a round without one is rejected.

**Why it stays one citation.** A finding is one objection resting on one rule, which is what keeps the
refiner's three dispositions meaning something: a finding answered against two of its three rules would
be neither open nor answered, and a gate refusal would stop naming one thing to fix. Two rules whose
remedies exclude each other is a conflict, which §6 already makes an ending of the loop — so
multiplicity belongs to a conflict, where it is the whole point, and not to a finding. Note that §6's
three endings are stated and none of them is implemented; that gap is not closed here.

**The format change is additive and `framework_version` does not move.** A round written before this
carries `cites` as a string, which no longer reads — so the suite's fixtures were updated rather than a
compatibility path being kept. Nothing in a governed solution needed migrating: the rule lands with the
binary that enforces it, and the rounds it rejects are ones no shipped reader had yet written.

**Rejected.** *An array of citations* — considered first, and it buys a more precise way to express a
conflict that was already spotted, at the cost of the cardinality rule stated in five places; the
oscillation it was meant to catch is a cross-round phenomenon that no within-finding field can see,
because each round's reader is handed only the current document. *Resolving the id to a heading when
something renders it* — no copy anywhere and the wording can never be wrong, but it threads the
constraint library into five responses and makes two commands depend on it parsing. *Instructing the
skills to name the rule in prose and changing no format* — the smallest option, and it leaves every
rendered output exactly as unreadable as it was.

### D-64 — A conflict is recorded as its own thing, and settled by the next reader's silence

**Governs:** §6, §6.1

**Decision.** A round may carry a `conflicts` array beside `findings`. A conflict names two rules or
more, each as the `{id, heading}` citation D-63 defined, with a statement of why each remedy excludes
the other. It has no id and no disposition. The conflicts that stand are the latest round's, and the
status panel and the findings history show them under their own heading, apart from the blockers. A
conflict that names fewer than two rules, or a rule without its heading, or no statement at all, is
rejected when the round is read back. Nothing halts on one yet; this makes the ending exist.

**Why.** §6 has said since iteration 3 that a loop "stops on convergence or on conflict, not on a
count", and that "three endings have to be distinguishable: converged, open, conflicting". The code
distinguished none of them. A conflict landed as prose inside one finding's `statement`, where it was
indistinguishable from any other objection to the status panel, the gate and the suggestions listing —
so nothing counted it, nothing stopped on it, and nothing told a person it had happened. The promise was
in the design document and the mechanism was nowhere.

**Why not a finding, and why not a third severity.** A finding objects to the artifact and is answered
by editing it. A conflict cannot be: its whole claim is that no version of the artifact satisfies both
rules, so an agent that read one as a blocker would edit the document in a circle — which is the loop
this exists to end. D-30 deliberately reduced three severities to two, and a `conflict` severity would
resurrect exactly what it removed while leaving the two things conflated.

**Why multiplicity belongs here and not on a finding.** D-63 kept `cites` a single citation because a
finding is one objection resting on one rule, which is what keeps the three dispositions meaning
something. A conflict is about more than one rule by definition. So `between` is a list, two entries or
more: one rule cannot conflict with itself, and a single-entry conflict is a finding wearing the wrong
shape. More than two is permitted — three mutually unsatisfiable rules is conceivable, nobody has seen
one, and capping it at two would be a limit with no argument behind it.

**Why no id and no disposition.** A conflict is a per-round observation, and it is settled the way
everything else here is settled: by the next fresh reader's silence (D-49). A conflict declared in round
two and not declared in round three is one the refiner found an exit for — `CON_16`'s `Out of scope` and
`CON_14`'s `## Open` exist to be exactly that. Accumulating conflicts across rounds would report a
resolved one for the life of the cycle, which is the mistake the standing fold exists to avoid for
findings. The interrogate skill is told not to carry a previous round's conflicts forward: if it still
holds, this round's reader will have said so independently, and that independence is the whole value of
the declaration.

**Why one declaration settles nothing on its own.** A declared conflict is an assertion, and nothing in
this framework advances on assertion. It is also an escape hatch — an agent stuck on a blocker it cannot
answer has an obvious out in calling it a conflict, the same hazard the abandonment record is written to
prevent. What makes it usable is that a reader is handed only the constraints, the artifact and the
artifact above it, and never the prior rounds: two readers declaring the same conflict are two uninvested
processes agreeing with no knowledge of each other. That corroboration is counted rather than trusted,
and the counting is not part of this decision.

**Why absent and empty mean the same thing, where `findings` makes them differ.** D-31's reasoning about
`## Open` applies to `findings`: "nothing is wrong" and "the author forgot" need different responses, so
a clean round records an empty array rather than omitting it. A reader that found no conflict is the
overwhelming default, so requiring the key would put something on every round that is empty in almost all
of them — the decoration `CON_11` exists to refuse.

**One bug this found, worth recording because the test found it rather than a reader.** The findings
history printed "nothing raised" and skipped the rest of the artifact when no finding stood, so a round
whose only content was a declared conflict reported nothing raised above the one line that mattered. A
conflict counts as something raised.

**Rejected.** *A `conflict` severity on a finding* — resurrects what D-30 removed and leaves the two
conflated. *Accumulating conflicts across rounds* — reports a resolved conflict forever, for a thing with
no disposition to clear it. *Requiring the `conflicts` key on every round* — decoration on almost every
round, where the equivalent rule for `findings` buys a real distinction. *Halting the loop on one
declaration* — that is an assertion halting a cycle, and the corroboration that fixes it needs a counter,
which is its own decision.

### D-65 — The interrogation loop stops on oscillation, never on a count

**Governs:** §6

**Revisited by D-127.** Its premise — that a loop which keeps finding real things should keep going — met a
cycle of 88 rounds whose readers kept imagining one more case; the proof rules now block only what a test never
reaches, so the loop has an end the spec names. The oscillation counter stands.

**Decision.** Points are counted per rule, per artifact, from the rounds alone. A **relapse** — one rule
going `open -> answered -> open`, where the rule was answered by going quiet or one finding was answered
and came back by its id — is one point. A **conflict declaration** naming that rule is one
point. At two points the panel's `Loop` line tells the refiner it is refighting old ground and names
what the rule is caught against; at three the loop stops and hands back to a person. There is no limit
on rounds. A halt reports and does not refuse the gate.

**Why there is no round cap.** `RemediationBudget` said the cap was on code and not on
artifacts because "an unbounded interrogation loop is a person deciding to keep reading, which has been
worth eleven rounds before now". The premise was false: the stage skills run the loop themselves, and
`skills/spec/SKILL.md` told the session to continue "until a round is clean or nothing further can be
settled" — a judgement the same session made about its own work, which is the inversion the
interrogate/refine split exists to prevent. So the loop needed a guard. A cap on rounds is the wrong
one: it kills the long honest reading and permits the short pathological one, which is backwards.

**Why a sequence and not a tally.** One rule cited in rounds one, three and five for three different
mistakes is a sloppy author, and the loop is converging fine. One rule cited, *answered*, and cited
again is the loop going backwards. The two have the same tally, so counting citations would conflate
them. What is counted is the transition.

**Whose transition.** The rule's, or one finding's — never one finding's answer and another's
objection. A rule is answered in a round that raises nothing open against it; a finding is answered by
its own id. A round that answers one finding and raises a different one under the same rule is the
reader moving on to the next place the same mistake was made, which is the sloppy author above, and the
counter first got this wrong: keyed on the rule alone, it armed on any answered finding and scored on any
open one. A plan whose browser proofs each waited on an HTTP response rather than the rendered page
halted after five rounds that had each fixed one proof and found the next, with nothing ever raised
twice. Counting the rule's own quiet keeps what keying on the rule was for — a fresh reader that raises
the old objection under a new id still scores, because the rule went quiet first — and the id
transition catches the one finding refought while another under the same rule stays open throughout.

**Why these two signals and not others.** Both are corroborated rather than asserted, which is the
property that makes them usable at all. D-49 derives `answered` from a fresh reader declining to raise
something, so a relapse is two independent readers — one silent, one not — and nobody in the loop can
fabricate either half. A reader is never shown the prior rounds, so two readers declaring one conflict
are two uninvested processes agreeing with no knowledge of each other. Neither number is one the loop
can move directly, which is what separates this from a self-reported counter.

**Why per rule and not per artifact.** One rule coming back three times is the same ground refought. Two
different rules relapsing once each is two unrelated incomplete fixes, and aggregating them would halt a
loop that is converging on both. Per-rule counting also makes constraint-pair bookkeeping unnecessary:
nothing relapses repeatedly on one rule without something else pushing back each time, so the pair is
implied, and it is recorded as what the rule is `Against`.

**Why two and three.** One relapse is an incomplete fix and those are ordinary, so one point says
nothing. Three points is roughly six rounds of genuine ping-pong — deliberate room for a loop that
oscillates *on its way to* converging, which is the normal shape of a refiner finding a boundary: narrow,
overshoot, broaden, overshoot, then find the wording that satisfies both. Halting at two would kill that
one round before it succeeds. Constants rather than configuration, for the reason
`RemediationBudget.Limit` gives: the number a team would raise it to is the number at which the bound
stops meaning anything.

**Why the warning changes what the refiner is told, and is not just a display.** This is what makes the
extra room worth paying for. The refiner is handed findings and no history, so it cannot know it is
refighting old ground, and more laps at the same approach is only more spend. At two points the `Loop`
line names the rule, the rounds, and the rule it is trading with, and the refine skill is told to look
for an exit — a remainder named in `Out of scope`, a question that belongs under `## Open` — rather than
editing the same sentence again.

**Why a halt reports rather than refusing the gate.** A relapse requires an open blocking finding, and
`GateRefusal.OpenBlocker` already refuses a build on one. A gate refusal would therefore be redundant in
the common case and wrong in the only case where it would bite — the counter reaching three, then the
fix landing and the next reader going silent, which is a loop that converged. A halt is evidence that
automation got stuck, not evidence the artifact is wrong, and what decides whether the artifact advances
is still the blockers.

**What a halt must not claim.** The counter cannot tell a genuine conflict from a refiner repeating a
mistake. Both need a person, so the distinction changes nothing about what happens — but the line says
what it knows (this rule has come back three times, against these rules, in these rounds) and never that
the rules conflict.

**What clears a halt.** Steering, which already edits the intent, spec and plan together, records the
correction as a fixed decision with attribution, and leaves the downstream rounds stale so the loop runs
again. The counter moves with the history. **Nothing mechanical stops an agent steering itself**, and
there is nowhere to put such a guard: the hook denies writes to the protected files, and `steer` is
a skill rather than a file. What the reset rests on is downstream — a fabricated steer is a fabricated
attribution sitting in the intent, which a person reads at the approval gate before any code exists.
That is the same layer every advisory rule here has, and it is written down rather than assumed.

**Rejected.** *A cap on rounds* — kills the eleven-round honest case and permits the four-round
pathological one. *A configurable patience* — the argument against a configurable `Limit` applies
unchanged. *Counting per artifact* — aggregates unrelated incomplete fixes into a halt. *Counting
citations rather than transitions* — conflates a sloppy author with a loop going backwards. *Counting
per finding id alone* — ids are carried across rounds by the interrogate skill's judgement, so the same
objection under a new id would escape. *A separate warning for a rule raising many distinct findings* —
proposed as a backstop for that, and unneeded once the rule's quiet is counted; the repeated mistake is
answered upstream instead, by a reader naming every instance and refine healing every instance. *Halting on
one conflict declaration* — an assertion stopping a cycle, and an escape hatch for an agent stuck on a
blocker it cannot answer. *A new `GateRefusal` value* — redundant where it would fire and wrong where it
would bite.

### D-66 — The remediation loop is bounded by progress, with no ceiling behind it

**Governs:** §6

**Amended by D-85.** An escalated cycle opens a pull request only as a draft, which nobody merges until a person
decides.

**Amended by D-159.** Remediation verifies again after each pass and goes round on its own while it is working,
checking in with a person every fourth pass. The bound is still progress, never a count.

**Amended by D-179.** The first stop no longer escalates: the next pass may take one different approach, recorded
as a deviation, and must reduce what is open; the second stop escalates. The every-fourth-pass check-in is gone.

**Decision.** `RemediationBudget.Limit` is removed. Remediation continues while each pass strictly
reduces the open blocking findings. It stops when a pass undoes what an earlier one answered — a relapse
on the verification, read by the same counter the artifact loop uses — or when two consecutive passes
reduce nothing. There is no pass ceiling. An escalated cycle still never opens a pull request ready for review.

**Why the count had to go.** Three was a judgement, and both of its failure modes showed up: it failed an
honest cycle that needed a fourth pass, and it let a cycle making no progress at all spend all three
before stopping. A count cannot tell those apart, because the thing that matters is not how many passes
there have been but whether they are working.

**Why these two signals.** A regression is the code-side shape of oscillation, and it is the one that
stops the loop on the spot: a loop breaking what it already fixed is not going to finish, and every
further pass is spend against a moving target. A stall takes two passes rather than one, because a pass
that fixes one thing and uncovers another of equal size has made real progress the count cannot see —
one flat pass is ordinary, two in a row is not.

**Why it reuses the artifact loop's counter.** A remediation pass is a verify findings round, and a
finding answered by one pass and raised again by the next is exactly the relapse D-65 defines. So
`Oscillation.Count` over the verify rounds is the regression check, and nothing new had to be invented
for it. This is what split `StuckRule.Points` into `Relapses` and `Declarations`: a declaration is a
judgement about the rules and a relapse is a measurement of what happened, and only the measurement
belongs in a decision about code.

**What no ceiling costs, recorded because it is the reason this was a decision and not a detail.**
`RemediationBudget` said the cap was what made the unattended half safe: *"A batch is only safe to run
unwatched because a cycle that cannot be made to pass stops instead of opening a pull request."* That
property now rests entirely on the progress predicate, which is a better signal and **not a guarantee**.
A loop that closes one finding while opening another satisfies "strictly reduces" on alternate passes and
never terminates.
The judgement is that a blind three was failing honest cycles often enough to cost more than that tail
risk, and that the regression and stall rules catch the realistic bad loops. If an unattended batch is
ever seen running away, the remedy is a ceiling put back deliberately rather than this rule quietly
tightened.

**Why the skill is told what that costs it.** The bound used to stop the agent; now it mostly does not,
so `skills/remediate/SKILL.md` says in as many words that nothing will stop it at pass nine, and that the
test is whether it can say what the next pass will fix. A guard that moved from the tool to the operator
without telling the operator is worse than either.

**Why a regression says something different from a stall.** They want different things from a person. A
regression means looking at what the last pass actually did; a stall means asking whether the finding is
answerable at all. So `Describe` names which of the two stopped the cycle rather than reporting one
escalated state.

**Rejected.** *Keeping a high ceiling behind the predicate* — recommended, and declined: a ceiling nobody
reaches is a number that will be argued about instead of the rule that actually stops the loop. *Counting
a conflict declaration as a regression* — a declaration is a judgement about the rules and remediation is
about the code. *Stopping on one flat pass* — punishes a pass that traded one finding for another of the
same size, which is ordinary progress.

### D-67 — The declared stack is a person's file, created once from the profile's template

**Governs:** §5.3, §8

**Superseded in part by D-76.** Adoption no longer creates the file: a person places it from a draft,
which starts from the framework's default where no file is in place. The drafter proposing no rows
holds for every draft after the first. Why the file is protected, and the byte copy, stand.

**Decision.** `techstack.md` becomes the fifth protected file. Adoption creates it from the profile's
template and nothing writes it again: every agent write is denied by file path and by shell command,
exactly as for the other four. A change after that is `sdlc draft techstack`, which copies the file beside
itself for an edit a person renames into place. And the plan schema refuses a plan whose `Files` section
declares any of them.

**Why.** `DeclaredFiles` says it in as many words: *"The solution's own constraints and its declared stack
are the two rule sources a plan is read against."* Two rule sources, and only one of them was protected.
The reason given for protecting the other applies here unchanged — a cycle judged by the rule it is
changing is the same deadlock as the framework governing itself. `CON_15` judges every plan against the
declared stack, so an agent able to write that file could satisfy the rule by adding the row it wanted and
then truthfully not be departing from anything. The asymmetry was the whole finding.

**What it makes `CON_15` mean, which is better than what it meant.** The rule never asked a plan to change
the stack file; it asked a plan to *argue*. Protected, the only path inside a cycle is to depart and say
what the declared default would have cost, and declaring a new default becomes a separate deliberate act
with a person's hand on it. Before this, a cycle could make the argument unnecessary by editing what the
argument was about.

**The draft is a byte copy, which is the whole guarantee.** Renaming it applies what somebody changed and
nothing else — nothing merged, nothing regenerated, nothing silently dropped. An agent may edit the draft,
because only `techstack.md` is denied and `techstack.draft.md` is an ordinary file; what an agent cannot do
is place it. The drafter proposes no rows, for the reason a constraint's wording is never typed into a tool: which
packages a solution declares is a judgement about how a team works, and a tool filling them in would be
making that judgement while looking like bookkeeping.

**Why the schema refuses a plan that declares one, rather than the comparison tolerating it.** Such a plan
cannot be carried out as written. The build is denied the write, so the file never changes and the evidence
comparison reports it as `UNDELIVERED` — which means "the plan's blast radius was wider than the change"
and sends the author looking for an edit they forgot rather than at a declaration that was never
executable. Same symptom, wrong diagnosis. It is mechanically decidable, so §2.3 puts it in the schema
rather than a prompt, and the schema runs before the build, which is the one moment the mistake is still
free to fix. **It asks the hook rather than keeping a second list**: two lists of protected paths would
eventually disagree, and the one that mattered would be whichever the author had not read. A
`techstack.md` outside `.sdlc` is therefore an ordinary file to both.

**What this costs.** A stack change is now a person's act rather than a cycle's. That is the point, and the
cost is real: `.sdlc/README.md` said the file was owned by "a cycle whose plan declares it", and the
adoption skill offered to fill it in directly. Both are now wrong and both were rewritten. The drafter is
what keeps the cost to one command and one rename rather than a hand-edit, which is the same reason D-62
gave for drafting the solution document to a file.

**Rejected.** *Leaving it writable and strengthening the signal* — recommended first and then declined: it
treats a closed hole as a reporting problem, and the plan's reader is already handed the stack file, so the
signal would be advising a reader that the thing it was handed may have been edited by the cycle it is
judging. *Filtering protected paths out of the file comparison* — silent; the impossible declaration stays
in the plan with nothing saying so. *A drafter that proposes rows from the codebase* — that is adoption's
job once, and after that it would be a tool declaring a stack.

### D-68 — A profile selects one flat stack table, and says when it has no skeleton

**Governs:** §8.3, §11.5

**Superseded in part by D-76.** The `profile` key, the `--profile` option, the refusal of an unknown
name and `Scaffolds` are gone: no solution records a profile. One flat table a person owns, no
stacking, and overlap handled in the framework all stand.

**Decision.** `StackProfiles` ships two embedded profiles, `dotnet-default` and `ml-tensorflow`. The
`profile` key selects which declared stack adoption writes. Rows are composed in the framework from a
shared platform set plus the profile's own, and emitted as **one flat table** a person then owns. A profile
declares whether it ships a solution skeleton: `sdlc scaffold` refuses for one that does not, and the
convention files are written only for one that does. An unknown profile name is refused before anything is
written, by adoption and by `sdlc draft profile` alike.

**Why.** The `profile` key existed from iteration 3 and selected nothing. `request.Profile` was used in
exactly one place — writing the name into `solution.md` — and never read to choose anything, while the
declared stack, the scaffold, the convention files and the architecture suite were all .NET with no
profile anywhere near them. A key that records a choice nothing acts on is a key that will eventually be
wrong about the solution it describes.

**Why one profile per solution, and no stacking.** Merging two profiles' tables needs a precedence rule on
a concern key, and the cost that disqualifies it is worse: `techstack.md` would become a **derived** file.
The thing every plan is judged against would then be generated rather than written, and D-67's "a person
places it" would stop meaning anything. A solution that wants rows another profile declares copies them
in — a one-time edit against permanent merge machinery.

**Where overlap is handled instead.** In the framework, while authoring, which is where it is cheap. Two
profiles sharing their platform choices share one set of rows rather than repeating twenty that drift
apart when edited separately. Nothing in a governed repository knows a composition happened, and the suite
asserts that both profiles name the same cloud rather than that they happen to agree today.

**Why a profile says whether it scaffolds.** The scaffold is twenty-five .NET templates and an
architecture suite written against them. Letting it run for a profile declaring Python would hand a
solution a layout its own stack file contradicts — a profile lying about itself, which is worse than a
profile with no scaffold, because the declarations are what a plan is judged against. So `Scaffolds` is
false on `ml-tensorflow`, `sdlc scaffold` refuses with one sentence instead of writing twenty-five
misleading files, and `--adopt-standard` writes nothing for it either: warnings-as-errors in a props file
and an SDK pin in `global.json` are .NET, and a profile declaring another language has nothing to put in
them.

**Why the TensorFlow profile ships declarations and no skeleton, deliberately.** The .NET skeleton earned
its shape from a solution that was actually built and a review that followed it. Writing a Python
equivalent before anything has been built from this profile would be guesswork carrying the authority of a
default, and the first real solution here is what the skeleton should be written from. **The material gap
is the architecture suite**, which is the only mechanical enforcement of shape the framework has — so the
profile's own notes say that out loud, in the file a plan reads first, rather than leaving it to be
discovered.

**Why an unknown name is refused rather than recorded.** Nothing resolves an external profile, so a
solution recording one would carry a name selecting nothing and declare a stack it never got — and the
first plan judged against it would be judged against an empty table nobody chose. The refusal names every
profile that exists, because one that only says no sends somebody looking for the flag that makes it work.
Easy to relax the day a profile can come from a package; a solution that already records an unresolvable
name still reads, since adoption validates what was asked for rather than what was recorded.

**Rejected.** *Stacking profiles* — makes the stack file derived, which is the one thing it must not be.
*A `dotnet-ml` profile sharing the .NET scaffold* — the cheaper second profile, and it answers a different
question: this one is for model work in Python, and pretending it is .NET-shaped would be the dishonesty
`Scaffolds` exists to prevent. *Twenty-four Python templates now* — guesswork with the authority of a
default. *Composing the help text from the profile list* — `Usage.Text` is a const, so the suite holds the
two together instead, the same way the readme's counts are asserted rather than trusted.

### D-69 — A constraint is proposed from the record, never drafted, and never written by a tool

**Governs:** §5.3, §8.1, §15, §15.2, §16, §19

**Decision.** `sdlc draft constraint` is retired and `sdlc propose constraints` replaces it. The verbs
split on **who made the decision**: `draft` hands back a finished file for a decision somebody already
took; `propose` reads the record and argues for one they have not. Identical grammar — a subject after
the verb, one skill behind each — so the only thing to remember is which side of the decision you are on.

The new command reads every findings round in the cycles directory, blocking and suggestion alike and
closed included, plus every stopped cycle's hand-written reason and the existing rule set. It reports
rules cited in **three or more distinct cycles**, findings that rested on no rule, the stopped cycles'
reasons, the next free id, and what a person has already refused under a `## Considered and rejected`
heading in the solution's own rule file. It proposes; it writes nothing that binds, and the hook still
denies every agent write to that file. Where the record holds no pattern it prints the empty form at the
next free id with the three admission tests — the shape, when it cannot propose the rule. Both that
command and `suggestions` keep a copy of what they printed under `.sdlc/reports/`.

**Why the drafter had to go rather than sit beside it.** It was the one member of its family that handed
back a blank. Every other drafter produces finished bytes and a rename or a paste; that one produced an
empty form, which is why nobody could remember what it did — the name described the family it was filed
under rather than the thing it performed. Two commands both producing constraint text, one of them empty,
is the confusion the split fixes.

**Why a tool may now propose wording at all, having refused to before.** The old refusal was *"a tool
accepting a statement on the command line would be proposing the rule"*, and it was right about the thing
it was looking at: a drafter taking `"no direct bus publish"` as an argument would have rubber-stamped a
sentence somebody typed into the shape of a rule, with no evidence and no argument. An evidenced proposal
is a different act. So the rule that replaces it is narrower and statable: **a tool may propose a rule
when it brings the evidence, and may not shape a rule somebody just typed.** `init` has always worked
this way — §9 has it interview and then propose a `LOC_` set from the answers — so the licence is not
new, only its second source.

**Why distinct cycles, and why three.** Three findings against one rule inside a single cycle is one
artifact going round the loop; the same rule blocking three separate cycles is a solution walking into the
same wall. Two is coincidence, three is a pattern. There is deliberately **no floor** on how much history
a solution must have first: three blocked cycles out of a solution's first four *is* a pattern, and a
floor would suppress the most useful report this can produce at exactly the moment a rule is cheapest to
add. A floor was in the plan and was dropped for that reason.

**Why it reads what `suggestions` cannot.** That command folds a history down to what is still **open**
and non-blocking, which is right for a list of work to pick up. A closed blocker that recurred across
three cycles is the strongest evidence here, and folding first would discard every recurrence that was
dealt with properly — which is most of them. The two commands therefore read the same files and can never
be one command.

**Why candidates are labelled and never numbered.** Pre-assigning `LOC_07`, `LOC_08` and `LOC_09` to
three proposals and having a person accept only the middle one leaves a gap, and §7.4 makes a gap the
record of a constraint that was **removed**. A proposal nobody took would be indistinguishable from a rule
somebody retired. So the next free id is stated once and the person numbers what they accept.

**Why removal is never printed.** A rule out of force keeps its place on the page with `Superseded-by`, so
a finding that cited it stays readable. Whatever the report prints is what gets pasted, which makes the
printed text the place that rule is really enforced — a report offering an entry to cut would get the
entry cut. §7.4 already names deleting a superseded entry as the regression nothing else would notice.

**Why a refusal needs a home.** Without one the same two candidates return on every run forever, which
teaches people to skim the report. The section is hand-written like everything else in that file, and the
parser ignores it — it recognises only `## LOC_nn — statement` headings. The refusals are **echoed**
rather than silently applied, because a suppressed candidate would make the report's silence ambiguous:
nothing found, or something found and hidden.

**Why it is stateless, and why a report is not a record.** Nothing records which cycles have been
absorbed. Such a marker is §19 item 3's completion-certificate trap — a mistaken one silently loses the
learning and looks identical to a correct one — and it is the same reason `CycleIndex` globs rather than
keeping a manifest. The kept reports are the same judgement applied to output: **nothing reads one back,
ever.** The directory carries its own ignore file rather than an entry merged into the repository's, which
keeps the whole thing a file the framework named under D-40 and means an existing solution gets the ignore
the first time it writes a report rather than needing an adoption re-run. Tracking them would be worse
than untidy — an untracked report in the tree reaches a build's diff as a file no plan declared, which is
`CON_07.2`.

**Why `LOC_` only.** A `CON_` proposal in somebody else's repository is advice they cannot act on: only a
plugin contributor can change the library, and there is no channel from a solution to it (§2.7). Where a
recurrence meets the bar and no solution-level rule could reach it, the report says so in one line and
points at the plugin's issue tracker — rare by construction, because the bar gates it.

**What it does not do, stated plainly.** It proposes no decisions and no theme, though `propose` is a
family and both are the obvious next subjects. **A decision cannot be mined** — see §19 item 3 — so that is
different mechanism rather than a second section of this one. It also says nothing about which *stage* a
problem was caused at, which is the `caused-by` half of §19 item 3 and still open.

**Rejected.**

- *Regenerating the rule file from the cycles* — the first shape proposed, and the dangerous one. A
  generator writing "the correct current rule set" drops superseded entries, because they are not current
  rules and read as clutter, and closes id gaps into a tidy sequence. Nothing notices: the replacements are
  all present, the file looks right, the count looks plausible. §7.4 names exactly this as the regression
  nothing else would catch.
- *Copy-then-amend, with the file written for a rename* — the improved version of the same idea, and still
  refused. `draft techstack` is safe as a rename because the draft is a **byte copy** and the rename
  applies one edit with nothing merged and nothing regenerated; a regenerated rule file is merged and
  regenerated by definition. It would also make whole-file replacement the review step for the one file
  whose rules are typed by the person accountable for them.
- *Add, change and remove as three symmetric operations* — `remove` is not a legal operation on this file,
  and `change` is two different acts that §7.4 says cannot be told apart mechanically: a revision replaces
  wording and leaves no predecessor, a supersession keeps the old entry. An agent calling a real change a
  revision loses the old rule for good.
- *Deriving rules from one cycle's plan, at the end of a cycle or on `verify`* — three reasons. A plan is a
  proposal about one change, so a rule derived from it is a local choice promoted to bind all future work.
  There is a loop in it: plans are written by an agent and judged by the constraints, so an agent's choice
  this cycle would become the rule its own work is judged by next cycle — the same loop the declared stack
  is protected to prevent, one hop longer. And `verify` is the stage that reacts to test results, which is
  the one place that must never reach a rule document.
- *A mode of `suggestions`* — "suggestion" is already a finding severity (D-30), and that command lists
  findings *of that severity*. A proposed constraint is not one, so the name would collide in exactly the
  conversations where finding vocabulary has to be precise.
- *Renaming today's `suggestions` to free the name* — it is the one command whose name is an exact match
  for a domain term. Renaming it would take a precisely-named command and make it vague in order to give
  the word to something it does not describe.
- *Keeping the evidence and the form in two commands* — the report argues, the drafter supplies the frame,
  the person assembles. Refused on reflection: the only thing the drafter uniquely knew was the next free
  id, which this has to read anyway, so the second step contained no decision and bought nothing but
  friction.
- *A floor of roughly ten merged cycles* — in the plan, then dropped. See above.

### D-70 — A decision is captured forward from an approved cycle, and recorded in a person's file

**Governs:** §5.3, §8, §8.1.1, §15.2, §16, §19

**Corrected 2026-11-08 by D-148:** *mined* below means a rule earned backward from the findings. Mining now names
the whole act of reading cycles for what they settled; the distinction drawn here stands under those words.

**Decision.** A solution records its settled choices in `.sdlc/decisions.md`, a sixth protected file.
`sdlc decisions` renders what stands so a stage can read it; `sdlc propose decisions` reads what the
solution's **approved** cycles stated — an intent's `Fixed decisions`, a plan's `Shape and departures` —
and hands the passages over for a person to record. Entries carry `DEC_nn` ids, monotonic and never
reused, with four parts: `Decided`, `Because`, `Instead of`, `From`. A reversed decision takes a new id
and the old entry stays on the page. **The record binds nothing.**

**Reversed in part by D-72**, which makes a plan say what a recorded decision would have cost before
departing from it. Everything else in this entry stands; what was overtaken is the last sentence above
and the *why it binds nothing* paragraph below, and both are left as written because a commit citing this
id should still mean what it meant.

**Why a record at all.** A constraint stops a cycle doing something; a decision stops it *re-deciding*
something. Cycle forty cannot see that cycle seven chose an outbox over two-phase commit and why, because
the reasoning sits in one plan's `Shape and departures` and nothing reads across cycles. That is the gap,
and it is the one a person asking for a "charter" is pointing at.

**Why it is captured rather than mined, which is the whole reason it is not D-69's second section.** A
constraint is earned backward from findings: the same rule blocking three cycles says a rule is missing. A
decision never collides with a rule at all. A colour, a layout convention, a code-style choice, a pattern
like draft-then-rename produces **no finding**, so no amount of history review surfaces it. The two need
opposite mechanisms, and bundling them would have made one command that was good at neither.

**Why only approved cycles.** An approval records a hash of the three planning documents against a
person's name, so a passage from an approved cycle is one a person signed off on those exact bytes. That
is the answer to the authorship problem that killed the first version of this idea: a hand-maintained
charter goes stale, and an agent-written one is doctrine nobody approved that later cycles then align to.
A cycle whose approval was **reopened** states nothing either — the ledger is append-only and the last
entry stands, so a passage from one would be prose a person explicitly sent back — and nor does a
**stopped** cycle, because a choice lifted out of abandoned work is the opposite of a settled one.

**Why the file is protected, and for a sharper reason than the rule file.** `constraints.md` and
`techstack.md` are protected because a plan is judged against them, so an agent able to write either could
satisfy a rule by editing it. Nothing judges a plan against this record — and it still must not be
agent-written, because a **stage reads it for alignment**. An agent that could write it could invent
doctrine and then align to it, which is a tighter loop than the one the other two guard against.

**Why it binds nothing, stated plainly because the plan expected otherwise.** The working plan and the
open question that became D-72 both claimed an entry would be covered by `CON_15` as a declared
default. That is wrong:
`CON_15`'s `Forbids` clause names `techstack.md` specifically, so a plan departing from a recorded
decision breaks no rule today. Making it bind takes a **new** global constraint rather than a reworded
one, because what is forbidden would change (§7.4), and a global rule is a person's to write. The gap is
recorded rather than papered over. The enforcement was wanted, and D-72 is where it was decided.

**What the four parts are for, and why `Instead of` is required.** It is what separates a decision from a
fact. An entry whose alternatives were never real records something nobody chose, and reading it costs
attention at every cycle for nothing — the same job the `Forbids` clause does for a constraint. `Because`
is the half that cannot be recovered later: a passage usually says *what* without saying *why*.

**Why there is no revision suffix, unlike a constraint id.** A constraint carries one because its wording
can improve without changing what it forbids, so a finding judged under the old words was judged under the
same rule. A decision forbids nothing, so there is no equivalent invariant holding two wordings together —
a rewritten reason *is* a different reason. Either the entry stands as written or it is superseded.

**Rejected.**

- *A derived view over the approved artifacts, with no file* — the shape an open question leaned toward, and it
  cannot go stale, which is a real advantage. Refused because it can only ever hold what some cycle
  happened to say, and most of what wants recording never passes through a cycle: a theme, a code-style
  choice, a convention invented once and applied everywhere since. A record that structurally cannot hold
  those is not the record anybody asked for.
- *Reading unapproved cycles too* — more material, and the material is unsigned. It would make the record
  a place where an agent's draft prose becomes doctrine, which is the failure the approval requirement
  exists to prevent.
- *Leaving the file unprotected* — it reads like a courtesy until you notice a stage consults it. Then an
  agent writing it is an agent writing its own brief.
- *Folding this into `propose constraints` as a second section* — one command reading two corpora for two
  purposes. The mining and the capture have nothing in common but the verb.
- *Deriving a decision from `CON_15` departures automatically* — a repeated departure is a real signal
  that a default has moved, and recognising that two prose passages are the same departure is a judgement.
  The proposer hands the passages over; it does not claim they match.

### D-71 — A theme is a register of roles, machine-readable, and protected by nothing

**Named `theme` rather than `palette`, and the name is load-bearing in one direction.** It was
`palette.json` when it shipped, which undersold it: the register carries `font-body`, `font-heading` and
`font-mono` as well as colours, and a palette is colours. **The cost is that "theme" invites light and
dark.** The shape is one flat map of role to value and cannot express two themes; supporting them means a
level above the roles — `themes.light.surface` — which is a change to the file rather than a flag. So
when somebody asks for dark mode the honest answer is that the shape changes, and that is a consequence
of the name chosen here rather than something discovered later.

**Governs:** §8, §8.1.2, §15.2, §16, §19

**Decision.** A solution with a front-end surface or a report keeps `.sdlc/theme.json`: semantic
**roles** mapped to values, with a `settled` flag. `sdlc theme` renders it; `sdlc propose theme`
prints the skeleton of roles for a solution that has none and names the empty roles in one that does. It
**never proposes a value.** The file is not protected, nothing enforces its existence, and enforcement
where a solution wants it is a linter.

**Why roles rather than values.** `cancel` is a role; `blue-400` is a value wearing a role's clothes. Roles
survive a rebrand — the values change and the roles do not — and they give a stage something to *look up*
when it builds a page, which a flat list of hex codes does not.

**Why JSON rather than prose, and why that is the whole design.** A markdown page of hex codes that a
stylesheet also holds is two places the truth lives, and the one that goes stale is always the one a tool
trusts. JSON is importable by every front-end toolchain, so a stylesheet reads *this* file rather than
copying out of it, and the same bytes feed a linter. The *reason* for a theme — a brand, a contrast
target — is a decision and belongs in `decisions.md`, so values and reasons sit in one place each.

**Why a tool never proposes a colour.** A colour is a brand's or a designer's. A skeleton of roles is
bookkeeping; a theme of invented values is a tool making the one decision nobody delegated to it, and it
would be adopted by somebody skimming.

**Why `settled` exists.** An empty theme could mean *not decided yet* or *deliberately none*, and those
read identically in a file of empty values. One flag separates them, and it also covers the ordinary case
of a role left empty because it does not apply to this solution.

**Why it is not protected, unlike the other two records.** Nobody is judged against a colour. No
constraint reads this file, so an agent writing it cannot satisfy a rule by doing so, and no stage takes
its brief from it the way one does from the decision record. There is no loop to close — and a hook rule
nothing needs is a rule somebody later carves an exception into, which is how an absolute rule stops being
absolute. So a cycle changes a value by declaring the file, like any other declared work.

**Why `init` could write the skeleton without breaking D-35.** A tokens file is data, not code — the same
class as `.editorconfig` and the props files, which constrain nothing until code exists.
**Corrected 2026-10-13:** this said adoption already writes those files, which was true when written.
Adoption writes none of them now and a cycle brings them (D-76, D-77); §9 owns where they come from.
The argument is that a tokens file is data rather than code, and it is unchanged. It is not written today because adoption cannot tell whether a solution has a
front-end surface, and §2.1 is the rule against a check that cannot really check.

**Rejected.**

- *A markdown theme beside the other governance files* — the first shape proposed. Refused because the
  values would be duplicated into a stylesheet within a month, and the prose copy is the one a tool
  trusts.
- *Generating CSS custom properties from it* — the honest way to have one source and native CSS. It is
  build machinery, and inventing a generator for every front-end toolchain is a much larger thing than
  this earns. Importing JSON is already native everywhere that matters.
- *A `solution.md` key saying whether a solution has surfaces* — a fifth key to let a check assert the
  theme exists. The check would then have to decide what counts as a UI, which nothing here can do
  honestly: §2.1's failure mode is a directory that appears enforced and is not.
- *A long skeleton covering every role a design system might want* — guesswork with the authority of a
  default. The roles a solution needs are the ones it adds; the sixteen shipped are the ones a surface
  cannot avoid choosing.
- *A constraint forbidding a literal colour outside the theme* — admissible on the first and third
  admission tests and refused by the second: a linter decides it, and a linter fails a build where a
  constraint cannot.

### D-72 — A plan says why it departs from a recorded decision, and that is a new constraint

**Governs:** §7.5, §8.1.1, §19

**Superseded in part by D-139.** `CON_19` is superseded by `CON_24`: a departure from a recorded decision is
declared where it arises — in the intent or the plan — and later stages rely on it, and the change itself is
read against the decisions at verify. What stands: a departure is argued rather than silent.

**Decision.** `CON_19` is added to the global library: a plan whose approach contradicts a standing entry
in the solution's `decisions.md` says in `Shape and departures` what the recorded decision would have cost
here. **Departing stays legal**; departing in silence does not. This reverses the half of D-70 that
shipped the record binding nothing, and D-70 is left as written.

**Why a new constraint and not a reworded `CON_15`.** §7.4 decides it with no judgement needed: *a change
to what is forbidden is a new constraint.* Today a plan may contradict a recorded decision and breach
nothing; under this rule it may not do so silently. That is something becoming illegal, which is the
definition separating a supersession from a revision — a revision is better words for the same `Forbids`.

**Why two parallel rules rather than one covering both records.** `CON_15` could have been superseded by a
rule naming "a declared default or a recorded decision". Refused on §7.2's first test: `CON_15`'s
`Forbids` names `techstack.md` concretely enough that an example could be written, and the merged version
would have to generalise to the point where a reader has to decide which record is meant before they can
tell whether the rule fires. It would also have put `CON_15` out of force across the drafter's text, the
plan skill and three documents that cite it — churn with nothing bought, since a finding has to say which
record it is about either way.

**Why departing stays legal, which is the half worth stating.** A decision that cannot be revisited is a
cage, and the first case it genuinely does not fit would see the record ignored rather than amended —
exactly the failure `CON_15`'s own `Why` describes for a declared default. What this catches is nobody
noticing. An entry names the alternatives that were real, so a plan reaching for one of them is either
correcting a decision that has stopped fitting or repeating an argument somebody already had and lost, and
those need opposite responses from the person at the gate. Without the rule both arrive as a plan that
simply does the other thing.

**Why `Instead of` is what makes the rule decidable.** A reader judging a plan against an entry has to
know which alternatives that entry weighed. Without the clause the rule would ask whether a plan
contradicts a paragraph, with nothing saying what contradicting it would look like — so the clause being
required (D-70) is what this rule rests on, and the two are a pair.

**Why no analyzer could decide it.** Whether an approach contradicts a paragraph of prose is a judgement
about language. §7.2's second test is the one that disqualifies most candidates and it passes here, which
is also why this is a constraint rather than a schema rule about the record.

**What it costs, stated plainly.** The global library grows to seventeen rules in force, and every one is
read at every interrogation of the artifact it applies to. This one applies to a plan, which already
carries `CON_06`, `CON_14`, `CON_15` and `CON_18` — the most-governed document in the chain. It also fires
only in a solution that has a decision record, so for most solutions it is a rule that can never trigger,
which is the shape `CON_11` exists to be suspicious of. It is admitted anyway because the record it
governs is the one a stage reads for alignment: a rule that fires rarely and prevents a silent
contradiction of something a person wrote is not decoration.

**Rejected.**

- *Leaving the record advisory* — what shipped in D-70, and reversed on a request. The argument for it was
  that reading the record is what prevents an unknowing departure. True, and it rests on a stage choosing
  to read something nothing requires it to read, which is the advisory layer §2.1 puts at the bottom for
  a reason.
- *Rewording `CON_15` to cover both records* — refused above, on §7.4 and on concreteness.
- *A schema rule instead* — a schema can check that a plan has a `Shape and departures` section, which it
  already does. It cannot tell whether what is in there addresses the decision the plan contradicts, which
  is the whole content of this rule.
- *Making the theme bind the same way* — refused for the reason D-71 gives: *a colour outside the
  theme* is mechanically decidable, so §2.3 puts it in a linter, which fails a build where a constraint
  cannot.

### D-73 — A decision whose facts went stale is corrected and dated, not superseded

**Governs:** §20

**Decision.** Four forms, and which applies turns on **what moved**:

| Form | When | What happens to the entry |
|---|---|---|
| `Superseded by` / `Superseded in part by` | a later entry **decided differently** | text untouched; the later id carries the reasoning |
| `Reversed in part by` | the **conclusion** was reversed | text untouched; the later id says what reversed and why |
| **`Corrected <date>`** | the decision and its reasoning stand, and a **fact inside the entry** — a list, a count, a mechanism, a path — no longer describes what is true | the fact is brought current and a dated line says what changed and which section owns it. No reasoning is rewritten and no id is issued |
| a quotation left as read | the entry **quotes** something that was wrong when quoted | the quotation stays, annotated: it is the wording the decision was taken against |

**And an entry states a fact that lives elsewhere at its peril.** Where a count or a list has an owner
in §1–18, prefer naming the section over repeating it — `Governs` already points that way. Applied when
an entry is next touched rather than swept through seventy-two of them: the value is per entry, and a
sweep is the large edit D-44 declined.

**Why.** The preamble covered reversal and nothing else, so an entry whose *reasoning* stood while a
list inside it went short had no recorded form — and three entries improvised three different ones.
D-15 annotated a wrong quotation, D-28 wrote `Superseded in part by D-40`, D-70 wrote
`Reversed in part by D-72`. None of the three describes the case that actually recurs: D-43 states what
the keystroke layer denies *"so nobody has to rediscover it"* and named four files, because D-67 and
D-70 had not yet protected the other two. Nothing was decided differently and nothing was reversed. The
list was simply true when written, and a reader who did what the heading invited learned a guarantee a
third short.

**Why the distinction is load-bearing rather than tidy.** The other three forms all say *the decision
moved*, and a reader meeting one goes looking for the entry that replaced it. On a stale fact there is
no such entry, so a supersession note sends them hunting for something that does not exist and quietly
puts a live decision out of force on the page. A correction says the opposite thing — this still binds,
and one fact in it has been brought current.

**Why dated.** The date is what separates a correction from an edit. §20's whole promise is that a
commit citing an id still means what it meant, and an undated change to an entry's text is
indistinguishable from the silent rewrite the preamble forbids. A date and a named cause make the
change auditable against the commit that made it.

**Why a quotation is the exception.** D-15 quotes `CON_07` revision 1, which claimed a hook enforced
the declared file set when none ever had. That is not a stale fact — it was false when written, and it
is the wording the decision was taken against. Correcting it would make the record describe a
conversation nobody had. The test is whether the entry asserts the fact or reports having read it.

**Why this earns an id at all.** §20's test is *"foreclosing an alternative somebody would otherwise
reach for"*, and three entries reached for three different alternatives — which is the strongest
evidence available that the alternative is reachable. The preamble does carry format rules without ids,
but those state what the fields *are*; this is a procedure for a recurring situation with a `Rejected`
list worth keeping, which is what an entry is for.

**Rejected.**

- *No id, in the preamble beside the other format rules* — the first answer, and withdrawn. It reads as
  a field convention where it is a procedure, and it would leave the three forms already improvised
  with nowhere to be recorded as weighed.
- *Calling it a supersession* — it says a decision changed when none did, and it puts a binding entry
  out of force on the page. A reader then looks for the replacement and finds nothing.
- *Calling it a reversal* — the same, more strongly: a commit citing the id would stop meaning what it
  meant, which is the one thing the monotonic rule exists to guarantee.
- *Editing the stale fact in place with no date and no cause* — the cheapest, and it is the silent
  rewrite the preamble already forbids. The record would describe a conversation nobody had.
- *Deleting the stale fact and leaving no trace* — loses why the entry said it, and makes a corrected
  entry indistinguishable from one that never claimed anything.
- *A sweep removing every count and list from all seventy-two entries now* — the thorough version, and
  declined on D-44's grounds: a 72-entry restructure of the file the framework is specified in, for a
  benefit that arrives per entry. The rule above applies it as entries are touched instead.

### D-74 — The profile tier is filled, and a profile's rules are found by its name

**Governs:** §7.2, §7.3, §11.5

**Superseded in part by D-76.** The tier no longer resolves from a profile a solution records. A
solution is judged against the rules its declared stack marks `true`, and ids are unique across every
profile's document rather than per profile. The three rules and the reasons for them stand.

**Decision.** `PRO_nn` constraints become real. Each profile may ship one document, embedded in the
binary and resolved by the profile's own name, so that giving a profile its first rule is adding a file
and a profile with no file has no rules rather than an empty set. The profile tier resolves from the
profile a solution records, between the global library and the solution's own. An explicit path still
wins, which is the seam an external profile package would arrive through. `dotnet-default` ships three
rules; `ml-tensorflow` ships none.

**And stack neutrality is narrowed to the tier it belongs to.** §7.2 said *"No constraint may name a
language, framework or package"* unqualified. That is true of the global library and false of the tier
whose whole purpose is to hold the rules that need a name — and stated that broadly it is the sentence
that would have had somebody reject the first profile rule written as a violation of the framework.

**Why.** The tier was wired and empty, and three documents told a person otherwise: `draft profile`
printed *"a different profile resolves a different set of PRO_ constraints and templates, so run
'sdlc constraints' afterwards"*, the component dictionary said the `profile` key decided which rules
resolved, and the first-cycle guide listed the tier as though it had content. None of it was true. The
parameter existed, no caller passed it, no profile shipped a document, and `sdlc constraints` printed an
identical set before and after a migration. **A tier that resolves to nothing is indistinguishable from
one whose document was dropped from the build** — the same class of failure as D-41's packed tool
shipping no library at all, and it survived three iterations because every test read the library from
disk.

The alternative was to correct the wording and leave the tier reserved, which §10.2 does honestly for
the AppHost environment variables. Rejected because the two cases are not alike: §10.2 says in as many
words that nothing reads them, and these three said the opposite at the one moment a person is deciding.

**Why three rules, which is the part that looks thin and is not.** §7.2's second admission test is that
no analyzer, schema or hook could decide it, and most candidates for a stack rule fail it — *one folder
per feature* is a fitness function, *commands go through the mediator* is an analyzer, *liveness is
mapped* is already an architecture test (§11.1). What survives is the judgement half of three
convictions this framework has paid for: a criterion about the browser proven by parsing an HTTP
response, a plan naming the kernel and selecting none of it, and a proof about stored data run against
an in-memory provider. Each needs a package name in its `Forbids` clause and so could not have been
written anywhere else.

**Why no file-wins fallback, unlike the global library.** D-41 keeps a discovered file ahead of the
embedded copy so that editing the global library here takes effect with no rebuild. A profile's rules
get no such chain: the global set is edited constantly and a profile carries three rules that move
rarely, and a second discovery order would be two ways to answer one question — which is exactly how
`ProtectedPaths` ended up with a front door and an open back door. The cost, named: changing a profile's
rules during the framework's own development needs a rebuild.

**Rejected.**

- *Rules in `StackProfile` as string arrays*, beside the `Notes` already there. A constraint document is
  parsed, validated against the four-part shape and rendered; as a C# array it would be the one
  constraint library no reader could read as a document, and the suite's shape assertions would run over
  something no author ever saw whole.
- *One document for every profile, with the applicable rules selected inside it.* A selection rule, in a
  file, about which of its own entries apply — and the first profile wanting a rule the others must not
  have would need a syntax for that. A file per profile makes the question disappear.
- *Writing rules for `ml-tensorflow` too, so the tier looks uniform.* Nothing has been built from that
  profile. A rule written ahead of the first real solution is a guess carrying the authority of a
  constraint, which is the argument that already keeps a skeleton out of it (D-68).

### D-75 — The stack options menu is a second file, and nothing ever renames it

**Governs:** §8, §11.5, §16

**Superseded in part by D-76.** `doctor` no longer counts rows differing from a recorded profile —
there is none — and an empty declared stack is sound rather than a problem. The menu also lists every
stack rule, and its empty table is the default profile's. The menu being a report nothing renames stands.

**Decision.** `sdlc draft techstack` writes two files. The draft stays what it was — a byte copy of the
declared stack, which a person renames into place. The second is **a report** under `.sdlc/reports/`:
every concern the shipped profiles know about with what each declares for it, the alternatives this framework has
argued, the choices it refused, and an empty table of the recorded profile's concerns for a solution
starting over rather than amending a row. The menu is derived from the shipped profiles, rewritten on
every run, read back by nothing, and never renamed into place. `sdlc doctor` gains a `declared stack`
check that reports a row declaring nothing, a file with no rows, a file carrying the menu, and how far
the table has moved from the recorded profile.

**Why a menu at all.** D-68 settled that a solution wanting rows another profile declares copies them
in — a one-time edit against permanent merge machinery. What it did not settle was how anybody finds out
what those rows say: the tables live in the framework's source, and an adopted solution's declared stack
opens with four empty rows and an instruction to fill them in from what the repository actually uses.
Open question 8 makes the same argument for a profile's rules as a menu — every item was already argued
by somebody, which beats a blank page and costs nothing.

**Why it is a report rather than a file beside the draft, which is where this first put it.** The menu
outlives the rename — nothing deletes it — so an untracked copy would sit in `.sdlc/` indefinitely. And
`evidence` stages untracked paths with `--intent-to-add` before diffing, excluding only ignored ones, so
that copy would reach **every later cycle's diff as a file no plan declared** — which is what `CON_07.2`
fires on. D-69's reports directory already carries exactly that argument and the `.gitignore` that
answers it, and the menu matches its definition without stretching it: a copy of what a command printed,
worked through rather than read once, and read back by nothing. The cost is one directory of separation
from the draft, paid for by the drafter printing the full path.

**Why it is a separate file rather than a section of the draft.** Two reasons, and the second decides
it. The draft is a byte copy, and that is the whole guarantee of the rename (D-67): candidates inside it
would make placing it apply more than what somebody changed. Worse, they would survive into the declared
stack — and a declared stack listing answers the solution has **not** chosen is one a plan can reach into
and truthfully not be departing from anything, which is precisely the deadlock protecting that file
closed. The marker at the top of the menu is what lets `doctor` report the one remaining route in, a
person pasting it.

**Why the empty table is in the menu and not the draft.** It was asked for as the draft itself — a blank
form to fill in. Refused, and the refusal is the useful part of this entry: the declared stack is never
blank, because adoption writes it from the template, so a blank draft would make the rename a wholesale
replacement — and every row nobody retyped would be dropped from the one file every plan is judged
against, silently, discovered by a later plan that had stopped departing from anything. In the menu it is
a deliberate copy sitting in the draft in front of the person before they place it.

**Why derived rather than authored.** Every answer in the menu is a row some profile actually declares,
so the menu cannot come to disagree with the tables it was built from. Two short sections are authored —
an alternative the framework weighed and a choice it refused — because those are argued in §11 and no
profile declares them, so derivation would lose them. Each carries its reasoning: D-67's argument against
a drafter proposing rows is that a tool filling a table in makes a judgement while looking like
bookkeeping, and a candidate with only a name beside it in a menu reads as an endorsement.

**Why drift is information and not a fault.** A profile migration moves the solution document and leaves
the declared stack exactly as it was, by design, and nothing reconciles the two — so a solution can
record one profile and declare another's stack indefinitely. Worth saying, because a person expects a
migration that does not happen; not worth failing, because the file is theirs and departing is what
`CON_15` exists to let them argue for. A panel that cried wolf at every customised stack would teach
somebody to stop reading it, which is the failure `CheckOutcome.Elsewhere` already exists to avoid.

**Rejected.**

- *A resolution chain — one default profile plus override bundles, merged when the stack is read.* The
  shape this started as. It makes the declared stack a derived file, which is the whole of what D-68
  refused: the thing every plan is judged against would be generated rather than written, and *a person
  places it* would stop meaning anything.
- *An overlay applied once at adoption.* Materialised, so nothing is derived at read time — but the
  precedence rule then lives in code and the person inherits a merge they did not make and cannot see.
  Strictly worse than the menu for more machinery.
- *A third composed profile per useful combination.* Admissible, and where overlap between profiles is
  already handled (D-68). Declined for now because it needs a new profile per combination and nothing
  has asked for one; the menu serves the same need without a new name.
- *Printing the menu to the terminal instead of writing it.* Keeps the byte-copy guarantee absolutely
  intact and was the safe answer. Refused because a person then edits one surface while reading another,
  and a file is what makes the menu available while the draft sits open.
- *Gating the rename on a check that the menu is absent.* Nothing is in the write path: a person renames
  by hand, so there is no command to refuse. `doctor` reports it instead, which is what `doctor` is for.
- *Keeping the menu at `.sdlc/techstack.options.md` and ignoring it with an entry of its own.* The shape
  the first implementation had, and the ignore would have been a new framework-owned file in every
  governed solution — `.sdlc/` holds tracked records, so it could not use the reports directory's blanket
  `*` and would need a named entry maintained alongside the constant. D-69's directory already exists and
  already argues the case.

### D-76 — The declared stack lists its own rules, a person places it, and no solution records a profile

**Governs:** §5.3, §7.3, §8.2, §8.3, §9, §11.5

**Superseded in part by D-81.** `sdlc init --profile` and `sdlc draft profile` are no longer answered
with a sentence: the first is refused as an option `init` does not take, the second as a drafter that
does not exist. And an old `profile` line is no longer read as a fallback for a stack file that lists no
rule: such a solution is held to none. Everything else stands.

**Corrected 2026-10-13:** this says the file holds two tables, which was the count when it was written.
D-77 added a third, for the build settings files, and §8.2 owns the count. Everything this entry
decides about the first two stands, including that the skeleton brings the build settings.

**Decision.** `techstack.md` holds two tables and nothing about the stack is selected from anywhere
else. The first pins choices, as before. The second, under `## Rules`, lists stack rules one row each —
a `PRO_` id, `true` or `false`, and what the rule holds a plan to — and a solution is judged against
exactly the ones marked `true`. Adoption does not write the file: `sdlc draft techstack` writes a first
draft of the default profile's rows with every shipped rule switched on, a person cuts it down and
renames it, and `sdlc new` refuses to open a cycle until it is there. A file with nothing in it is a
legitimate declared stack: nothing pinned, no stack rule in force. `solution.md` drops to three keys;
`sdlc init --profile` and `sdlc draft profile` are gone and answered with a sentence; the .NET build
settings are written by `sdlc scaffold` with the skeleton rather than by adoption.

**Why.** The `profile` key did three jobs and was visible in none of them. It seeded the declared stack
once, at adoption; it selected the `PRO_` tier on every interrogation; and it was the yes-or-no that let
the .NET skeleton and build settings be written. A person reading their own stack file could not see the
second or third — recording `dotnet-default` brought three rules with nothing in the solution saying so,
and the file's own header said nothing in it bound by itself. And the key was asked for at the wrong
moment: on the adoption command line, before anybody had said what the solution was built from, with
the answer protected the instant it was written.

**It was also two sources of truth, and they had already disagreed.** A refresh resolved the profile
from the command line rather than from the recorded document, so a plain `sdlc init` on a scaffolded
solution recording `ml-tensorflow` would have written `.editorconfig`, the props files and `global.json`
into a Python repository. Nothing failed on it because no test re-ran adoption without the flag on that
profile. Removing the option removes the second source rather than reconciling it.

**Why the rules are rows rather than a name.** A flag such as `rules: dotnet-default` in the stack file
was the first shape considered, and it has the fault the profile had: it is a pointer somebody has to
look up. The expanded form puts what binds on the page, makes declining one rule an edit to the line
that says it is on, and costs one thing — an id has to be unique across every shipped document, because
a row names a rule by id alone. D-74 numbered each profile's rules from 01; one document ships rules
today, so the change is free now and a constraint on the next.

**Why the approval stands in for the skeleton flag.** `StackProfile.Scaffolds` existed so a profile
declaring Python could not be handed twenty-five .NET templates. There is no profile to ask, and nothing
needs to be: `sdlc scaffold` already runs only behind a plan a person approved, and a plan declaring
those files says the solution is .NET. Where the declared stack pins something else, that plan had to
argue the departure under `CON_15` to be approved at all. The same reasoning moves the build settings:
D-35 put them at adoption because they constrain nothing until code exists, which is equally the reason
nothing is lost by their arriving with the code — and at adoption they are a decision about a stack
nobody has declared.

**Why every draft starts from the default, adopted repositories included.** D-67 gave an adopted
solution four empty rows, because the file was written straight into place and a guess written down as
a declaration is worse than nothing. A draft is not a declaration. It is read and cut down before it is
placed, and the adoption skill edits it from the repository first — the one place reading the codebase
is right. The risk that remains is a default renamed unread onto a codebase that is not .NET, and it is
said out loud in the skill and in the drafter's own output rather than designed away.

**Why an empty file is the open state, and needs no marker.** While adoption wrote the file, empty meant
nobody had got round to it, and `doctor` was right to call it a problem. Now a person places it, so the
rename is the statement: present and empty is a decision that nothing is pinned, absent is nobody
having decided. That is the distinction D-53 drew for `platform: local` — recorded rather than inferred
— and here the record is the file's existence. The cost, named: on an empty stack nothing keeps the
second cycle from choosing a different framework from the first.

**Why `sdlc new` is where the missing file is refused.** A cycle that reached its plan with no declared
stack would be judged against nothing, with no stack rule in force and every gate green — the failure
D-74 describes, a tier that resolves to nothing looking exactly like one that was dropped. Refusing at
the plan would spend an intent and a spec first. Refusing at the open spends nothing, and the remedy is
one command and one rename.

**What an existing solution keeps.** Its `solution.md` still carries a `profile:` line no tool may take
out, and its stack file lists no rule. That line is read as a fallback — only for a stack file that
declares defaults and lists no rule — so upgrading the binary drops nothing a solution was held to. It
ends the moment the stack file says anything about rules, or is emptied. `doctor` says where such a
solution's rules still come from, and `draft solution` writes the document without the line.

**What this costs.** A rule a later release adds reaches no existing solution until somebody adds its
row; `doctor` names it so it is declined rather than unseen, and that is the right way round — an
upgrade of the binary should not change what a plan is judged against. The third column of a rule row
can go stale against the rule's wording; nothing binds on it, and `sdlc constraints` prints the rule
itself. And the declared stack is no longer only "a declaration of defaults": one table of it selects
rules, which every sentence that said nothing in the file binds had to be rewritten to say.

**What is left undone, deliberately.** `standard: profile` is still spelled that way, though no solution
records a profile. The key means what it meant — new work follows the framework's conventions rather
than the surrounding code — and renaming the value would touch every existing protected `solution.md`
for a word. Worth doing with the next change to that file's keys, not for its own sake.

**Rejected.**

- *Dropping the skill's question and keeping the `--profile` option.* Delivers the default without
  asking and leaves both sources of truth, the invisible rule selection and the refresh defect.
- *A named flag in the stack file — `rules: dotnet-default`, or `dotnet: true`.* The profile key moved
  one file over. Still a pointer, and the boolean bakes one stack into the file's format.
- *Inferring the rules from the `language, framework` row.* A typo or a reworded cell silently turns
  the tier off, in a file a person edits by hand — a tier that resolves to nothing and says nothing.
- *A marker line for the open state.* The placed file already is the statement; a marker would be a
  second one that could disagree with it.
- *Keeping the build settings at adoption, on the default.* A solution on another stack deletes five
  files once. Cheaper to build, and it is adoption deciding the stack on the way past.
- *A new skill between adoption and the first cycle.* Everything that happens there already has a home
  — the stack in `draft`, rules and a theme in `propose` — so it would orchestrate three skills and add
  a nineteenth to every index. Worth revisiting if adoption still reads as overloaded.
- *Removing `ml-tensorflow`.* The options menu is derived from the profiles, so its rows would leave
  the menu with it. It stays as menu content and governs nothing.
- *Empty rows for an adopted repository's first draft.* The argument for them was about a file written
  into place, and no longer applies to a draft.

### D-77 — The build settings are rows in the declared stack, and a cycle brings them

**Governs:** §8.2, §8.3, §9, §11.3, §15.2, §18

**Amended by D-162.** `draft solution` moves the approval and the coverage floor too, each only when asked by name.

**Superseded in part by D-81.** `--adopt-standard` is no longer answered with a sentence; it is refused
as an option `init` does not take. Everything else stands.

**Decision.** `techstack.md` takes a third table, `## Build settings`: one row for each of the five
.NET build settings files, with `true` or `false` and what the file does. `sdlc init --adopt-standard`
is removed and answered with a sentence. `sdlc scaffold <id>` writes build settings on an adopted
solution — never the skeleton — and only the files the cycle's approved plan declares. The first stack
draft starts those rows `true` on a scaffolded solution and `false` on an adopted one. `sdlc stack`
prints the declared stack and which of the files it takes are not on disk. `standard` stays in
`solution.md` and is moved by `sdlc draft solution --standard`.

**Why.** D-76 said adoption decides nothing about the stack and moved these files to the skeleton, and
left one thing behind: a flag on adoption that wrote five .NET files into an existing codebase. That
flag ran before the stack was declared, so it chose .NET settings for a solution nobody had described
yet, and it never read the stack once there was one — `sdlc init --adopt-standard` in a repository
declared on another language wrote a `global.json` into it. D-76 named that defect for a plain refresh
and fixed it there; the flag kept it.

**The flag also did two things that were never one decision.** It recorded which conventions a plan
defaults to, which applies to any stack, and it wrote files that only mean something on .NET. One
switch for both meant a team could not have the first without the second.

**Why the files arrive through a cycle rather than on the strength of a row.** `Directory.Build.props`
makes warnings errors, so the file landing is the moment a build can fail on code nobody touched.
Written at adoption, or by whatever ran next after a row was switched on, that failure belongs to
nobody: no intent asked for it, no plan declared the file, and the evidence comparison reports it as
undeclared in a cycle about something else. Inside a cycle whose plan declares it, the same failure is
the planned scope of one change a person approved. This is D-35's argument for code, applied to the
files that judge code.

**Why the plan is the authority and the binary does not read the row.** D-76 already made the approval
stand in for a flag: a plan declaring .NET files says the solution is .NET, and where the declared
stack says otherwise the plan had to argue the departure under `CON_15` to be approved. A second check
in the binary would be a second answer to a question the gate has answered. So a row switched off does
not forbid a plan that argues for the file, and a row switched on writes nothing without one.

**Why rows rather than one switch.** D-76 rejected `dotnet: true` in the stack file as a pointer
somebody has to look up, which bakes one stack into the file's format. A row per file puts what a
solution takes on the page, makes keeping your own `.editorconfig` an edit to one line, and carries
what each file does beside its name. The options menu carries the rest — what is in each file, what it
costs a codebase that predates it, and which other file it is useless without — because a draft that
starts five rows at `false` is otherwise five names and nothing to choose by.

**Why the rows start `false` on an adopted repository.** Every other part of the first draft starts
switched on, and D-76 accepted that a default renamed unread is a risk said out loud rather than
designed away. This one is different in kind: a rule switched on by accident produces a finding
somebody reads; warnings-as-errors switched on by accident produces a repository that does not build.

**Why this takes up what D-56 rejected.** D-56 weighed declaring the opt-in in `techstack.md` and
refused, for two reasons: the file was unprotected and cycle-owned, and it declared what a solution
*is* rather than which rules bind it. D-67 protected the file and D-76 made one of its tables select
rules, so neither holds. The third reason — that a per-area record would describe a precision the
mechanism does not have — is not disturbed: the rows are whole-repository, as the files are.

**Why `sdlc stack` is a command.** Whether a declared file is on disk is a file listing, and what a file
listing can decide the binary owns (§15.2). A plan stage working it out by reading would get it right
most of the time, and this is the comparison that decides whether a plan declares a file that makes
warnings errors. The rest of the comparison — whether the code uses what the defaults declare — needs
reading the code, and stays with the stage that reads it.

**Why a plan closes the gap only when its intent asks.** A declared file that is missing is visible to
every plan written afterwards. If each one picked it up, the first cycle after a row was switched on
would absorb a repair of every warning in the codebase, whatever it was about. `CON_05` keeps that out
of a spec whose intent did not ask for it, so no criterion would stand behind the work and nothing in
the cycle would prove it. So a plan about something else names the gap and leaves it.

**What the incoherent state became.** D-56 named one state where the files on disk and the rule a plan
reads disagreed: the flag on an update wrote the files and could only print the key. That state is
gone, because nothing writes both. What replaces it is deliberate and visible: a row switched on with
no file yet, which `sdlc stack` and `doctor` both report, and which `doctor` does not call a fault —
the interval before the cycle lands is the design working.

**What this costs.** Taking the build settings into an existing codebase is slower: a draft, a rename
and a cycle, where it was one flag. A scaffolded solution's skeleton still arrives with all five files
whatever its rows say, because it does not compile without them — so on that path a row switched off
is a statement the skeleton overrides, and the draft's own text says so. And `scaffold` now means two
things, which its refusal on an adopted solution has to explain.

**Found on the way.** A plan declaring `.editorconfig` was reported as not declaring it: the reader
recognised a path by an extension or a slash, and a dotfile at the root has neither. The same
comparison lists that file as governing. Fixed in the reader, because `scaffold` reads the same
section to decide what an adopted solution's plan asked for.

**Rejected.**

- *Running `sdlc scaffold` before every build, writing whatever is missing.* The first shape proposed.
  The files would reach a cycle's diff undeclared, the fallout would land in whichever cycle built
  next, concurrent builds would each write the same five files, and the skeleton would come back every
  time a team deleted its reference slice. Fixing the first of those needs an exemption from the
  declared-files comparison, which is an exception carved into a signal that has none.
- *One switch in the stack file.* D-76 rejected it for the rules, and the reasons transfer.
- *A standalone command that reads the stack and writes the files outside a cycle.* Closes the
  ordering fault and the other-language fault, and leaves the one that matters: a file that makes
  warnings errors, arriving with no plan behind it.
- *Making the binary refuse a plan that declares a file whose row is `false`.* A second gate on a
  question `CON_15` already puts to the plan, and the first place a declared default would bind
  mechanically — which §8.2 says is a `LOC_` constraint's or an architecture test's job.
- *Moving `standard` into the stack file as well.* It would put every stack choice in one file, and it
  is the one key every solution has whatever it is built on. Left where it is, with D-76's note that
  the value `profile` is misnamed still standing.
- *Starting the rows `true` everywhere, like the rest of the draft.* The cost of an unread rename is
  not a finding here; it is a broken build.
- *Reading the presence of the files as the declaration.* D-56 rejected it and the reason stands: an
  old repository plausibly has its own `.editorconfig`, so presence proves nothing about intent.

### D-78 — There is no pre-push hook, and a cycle branch may be pushed at any time

**Governs:** §2.1, §8, §9

**Decision.** Adoption writes no git hook and names none to install. `.sdlc/hooks/pre-push` and the
`git config core.hooksPath .sdlc/hooks` line are gone from `init`, from `doctor` and from the
solution's `README.md`, and `.sdlc/hooks/` is no longer a governing path in the declared-files
comparison. A cycle branch may be pushed whenever somebody wants it on the remote. On a `local`
solution `doctor` says that nothing mechanical decides what reaches the default branch, where it used
to name the hook as the one layer that did.

**Why.** The hook ran `sdlc pr-ready` before a push of `cycle/*` and refused when the cycle was not
ready. Three things were wrong with that, and each is enough alone.

*It was written and almost never ran.* Installing it is `core.hooksPath`, which is per clone and
untracked, so it ran only where somebody had remembered a line printed once at adoption. A file under
`.sdlc/hooks` that looks like enforcement and does nothing is §2.1's own failure mode — "a directory
that appears enforced and is not" — written by the framework into every solution.

*Where it did run, it refused the wrong thing.* A push is not a merge. It refused every push of a cycle
branch that had not yet verified, which is every push of work in progress: a backup, a second machine,
a draft pull request opened for an early look. Pushing often is a habit worth having, and the hook made
governed work the one place it was refused.

*What it guarded has two guards already.* The `pr` skill asks `sdlc pr-ready` before it pushes, every
time, and that is the stage that pushes in order to open a pull request. The pull-request check refuses
an unready chain at the merge, which is the guarantee. Between them the hook saved one round trip
through CI, for a person pushing by hand, on a clone where it happened to be installed.

**On a local solution it guarded nothing at all.** `local` means no remote, so there is no push for a
pre-push hook to see, and a `git merge` into the default branch never passed through it. The
guides and `doctor` called it "the only mechanical layer" there. The true sentence is that a local
solution has no mechanical layer over a merge, and that is what they say now.

**What it costs.** A person who pushes an unready cycle branch by hand and opens a pull request learns
it from a red check rather than at the prompt. That is the check working. A solution adopted before
this still has the file, and a clone that set `core.hooksPath` still runs it — `sdlc pr-ready` has not
moved, so it works as it did — until somebody deletes the file or unsets the key. Update does not
remove it: it was never installed by the framework, so removing it is not the framework's either.

**Rejected.**

- *`init` running `git config core.hooksPath` itself.* It installs on the one clone that ran adoption
  and on no other, since git gives a repository no way to switch hooks on for whoever clones it. The
  adopter would see it working and every teammate would have the silent absence. It also sets a key
  that disables whatever a team keeps in `.git/hooks`, and it automates a check that refuses pushes
  nobody wants refused.
- *A skill setting `core.hooksPath`.* The `pr` skill is the only one that pushes, and its first
  instruction is the command the hook runs. It would install a hook to repeat what it had just done.
- *The pre-tool hook refusing an agent's `git push` of an unready cycle.* It needs no per-clone
  install, which is the hook's real defect answered. But `HookPolicy` is a pure function over one tool
  call, on the critical path of every edit, and verifying a chain there reads and hashes a cycle from
  inside it. It matches command text, so a bare `git push` on a cycle branch says nothing it can
  match. And it would still refuse the push of work in progress.
- *Keeping the hook and narrowing it to the default branch.* What reaches the default branch on a
  remote is branch policy's to decide, and the remote is the only place that can enforce it. A local
  copy of that rule is the same uninstalled file with a different pattern in it.
- *Removing the file from existing solutions on update.* Update rewrites what the framework owns and
  deletes nothing. A stale hook that still works is not worth the first deletion.

### D-79 — Adoption ends with one next step, and `doctor` names the one after it

**Governs:** §9, §15.2

**Superseded in part by D-94.** Adoption drafts every file now, so the block names each draft and its
rename rather than one command, and a placed paragraph still carrying the prompt is a `doctor` problem.
That `doctor` prints the same block from the same list, read from disk, stands.

**Decision.** `sdlc init` ends its report with a sentence saying what a person still has to place
before the first cycle, and one command: the first step not yet done. There are two steps, in this
order — a paragraph in `solution.md` saying what the solution is, from `sdlc draft solution`, then the
declared stack, from `sdlc draft techstack`. `sdlc doctor` ends with the same block, read from the same
list. When both are placed and no cycle exists the step is the first cycle; once a cycle exists
neither command prints the block. `Solutions/Setup` is the one list, and it reads disk every time.

**Why.** The report ended with four commands under "Next", and a fifth instruction below them. One was
the step. `sdlc constraints` and `sdlc decisions` are views, and in a repository adopted a minute ago
the second shows nothing. `sdlc propose constraints` was described as "what the history says the rules
are missing" to somebody with no history. A person reading that has five things and has to work out
which one is theirs to do — and the one thing they had to do that was not there at all was the
paragraph, which a cycle once went through with the placeholder still in it.

**Why the paragraph comes first, when the stack is the one that blocks.** What a solution is built from
follows from what it is. It is also the `init` skill's first question, so with the stack named first
the command said one thing and the skill, in the same conversation, asked another. The stack is still
named in the sentence, and the block says no cycle opens without it when it is the step left.

**Why `doctor` and not something adoption remembers.** Each step ends with a person renaming a draft
into place, and a rename runs nothing. So "what now" after the first step cannot come from what
adoption printed. `doctor` already reads this repository's state and already reports a missing stack;
it prints the block from disk, which also makes it right when somebody places the stack first.

**A missing stack is still a problem in `doctor`, and the block does not change that.** The check is
the fault and exits 1; the block is the order to do things in. The placeholder paragraph is not a
check: no stage reads that prose, so calling it a problem would fail every freshly adopted repository
for something that breaks nothing.

**Rejected.**

- *The stack first, since it is the only step that blocks a cycle.* The order the report had. It puts
  the answer that depends on the other one first, and it disagrees with the skill.
- *Listing every step with a number against each.* A shorter list is still a list, and the report's
  job at that moment is to say what to do now.
- *Keeping the views under "Next" as things worth knowing.* They are in the command sheet adoption
  writes into `.sdlc/README.md`, which is where somebody looking for a command looks.
- *A new command for it — `sdlc next`.* `doctor` is already what a person runs to ask what state the
  repository is in, and a second command would be a second answer to keep in step with it.
- *`sdlc status` with no cycle id.* The status panel is about one cycle, and before the first one there
  is no cycle for it to be about.
- *Making the placeholder paragraph a `doctor` problem so the exit code carries it.* Nothing reads the
  prose. A non-zero exit for it would make `doctor` unusable in a script on every new repository.
- *Proposing constraints as a step.* It is a branch the `init` skill takes when an interview answer
  survives the admission tests, and for most solutions none does (§9). A step that is usually skipped
  teaches people to skip steps.

### D-80 — Six skills keep a task list where the host has one, and a stage's stops at the hand-back

**Governs:** §15

**Amended by D-187.** `implement` keeps the build's own step list and `build` one line per cycle, where `batch-build` did; still seven.

**Amended by D-142, D-158 and D-187.** `to-plan` keeps one line per cycle; the build's list moved to the `build` playbook, one line per cycle, and `implement`, which runs where nobody sees a list, keeps none — so six skills keep a task list.

**Decision.** `init`, `intent`, `spec`, `plan` and `build` each tell the agent to open a task list of
that skill's own steps, if its host has one, and to mark each done as it finishes. The list holds
nothing after the skill's hand-back. `batch-build` opens one too, shaped differently: one line per
cycle, ticked only when that cycle's outcome is `passed`, and `build` keeps none of its own while a
batch is running it. No list is ever the record: what is done is what is on disk and what `sdlc
doctor`, `sdlc status` and `sdlc cycles --pr-ready` report. A host with no task list runs every step
unchanged.

**Why.** These five are the long ones a person sits through — an interview, a loop of rounds, an
implementation — and the steps that get dropped in them are the quiet ones: the paragraph left on its
placeholder, the constraints never considered, the evidence recorded and not committed. A visible
list makes a skipped step something a person can see while there is still time to say so.

**Why it stops at the hand-back.** A skill stops and a person decides whether the next stage runs. A
list showing spec, plan and build under an intent that has just converged invites the agent to carry
on, and tells the person the decision is already made. So each list ends on the hand-back, and the
next stage is named where it always was, by the status panel.

**Why it is never the record.** The agent writes the list and the agent ticks it, in one session, on
one host. That is the advisory layer of §2.1 with a tick box on it. In `init` two items are closed
only when `doctor` stops naming them, because a draft written is not a draft placed; in `build` the
items come from the plan's `Files` section, so the list cannot widen what was approved.

**Why the batch has one, when it is meant to run unattended.** Unattended is not unobserved. The
first batches are worth watching, and remediation has no ceiling (D-66), so the question somebody
glancing in has is which cycle is still going — and without a list that is answered only by the report
at the end. There is no hand-back to protect inside a batch either: starting the run was the
decision, so every cycle on the list is one a person already agreed to.

**Why its tick means `passed` and not "finished".** A batch has four outcomes and a tick box has two
states. Ticking a cycle that escalated would show a column of ticks over a run that needs a person,
so the other three outcomes are written onto an unticked line. And the build stage stands down
inside a batch because seven lines per cycle would bury the one line per cycle that is the point —
which also bounds the list at the size of the batch.

**Why "if your host has one".** Each host has its own tool for this under its own name, some have
none, and a skill ships to all of them unchanged (D-47). Naming a tool would make a skill fail or
quietly do less on every other host.

**Rejected.**

- *A task list for the whole cycle, opened by `intent`.* The shape first asked for. It shows six stages
  nobody has yet agreed to run, and it is a second answer to what `sdlc status` already says.
- *The binary writing a checklist file into the cycle.* A file is a record, and this one would be ticked
  by the thing it is checking. The record of a stage is its artifact, its rounds and its evidence.
- *Every skill keeping one.* `status`, `constraints`, `draft`, `suggestions` and `propose` are one
  command and a report. `interrogate`, `refine`, `verify` and `remediate` each already write what
  they did as findings or a verdict, and `pr`, `steer` and `resolve-conflict` are short or already
  report per cycle. A list on a two-step skill is noise that trains people to stop reading lists.
- *No list for `batch-build`, because it already reports one line per cycle.* Where this entry first
  stood. The report arrives when the run ends, and the run is the long thing.
- *Nesting each cycle's build steps under its line in a batch.* Seven or more lines per cycle, so a
  batch of nine is a list nobody scans.
- *One item per interrogation round.* The list would grow while the artifact went in circles, which
  reads as progress at exactly the moment it is not.
- *Naming the host's tool in the skill.* Three hosts, three names, and a fourth host tomorrow.

### D-81 — What a release removed is gone, and `init` refuses an option it does not take

**Governs:** §8.3, §9, §15.2

**Decision.** The binary keeps no answer for a command or option it no longer has. `sdlc init --profile`,
`sdlc init --adopt-standard`, `sdlc draft profile`, `sdlc draft constraint` and `sdlc pr-ready --all`
each printed a sentence naming where the thing went; all five are gone. `sdlc draft` refuses a drafter
that does not exist, and `sdlc pr-ready` asks for a cycle id. `init` refuses any option other than
`--platform` and `--solution`, naming what it was given and pointing at `sdlc help`.

The same goes for two readings kept for solutions adopted before a change. An old `profile` line in
`solution.md` is no longer read as a fallback for a stack file that lists no rule (D-76): the rules come from
the declared stack alone, and a stack that lists none holds the solution to none — `doctor` says so, as
it does for any such stack. And adoption no longer names a `pull-request.yml` an earlier adoption left
behind (D-40).

**Why.** Each answer was written for somebody with a line kept from before the change, and every one of
them dates from a release this framework has moved several past. A redirect is code, a test surface and a
paragraph in three documents, and it describes something a new reader never met — the refusals sheet
listed two options nobody adopting today would think to type, and a reader took it for a live command.
What made the answers necessary for `init` was that the parser accepts any option, so removing one
would have left `init --profile dotnet-default` adopting the repository while saying nothing about the
part it dropped. Refusing what `init` does not take closes that without the binary remembering what
used to be there. The other three removals fall through to refusals that already existed.

**Why the two readings go too.** Both kept a solution adopted several releases ago working exactly as it
had, at the cost of a branch in the rule resolution, a branch in `doctor`, a notice in adoption and the
paragraphs explaining each. The project is moving from one person's machine to a team, and every
solution that matters has either moved to a stack file that lists its rules or can do so with one draft
and one rename.

**Why only `init`.** Adoption is the one command whose run is hard to take back: it writes the hook
configuration, the pipeline and the record of where the code came from, and it is a person's to run
(§5.3). Every other verb that ignores an option it does not read costs a re-run at most.

**Rejected.**

- *Keeping the answers indefinitely.* Each is a small kindness and they accumulate; the documents
  describing them read as a list of commands to anybody who never used the old ones.
- *Removing the answers and letting `init` ignore unknown options.* Adoption would run on a line that
  asked for something it no longer does, which is the failure the answers existed to prevent.
- *Keeping the profile fallback until every solution has moved.* Nothing can tell when that has
  happened, so it would never be removed. `doctor` reporting a stack held to no rule is the notice.
- *Refusing to read a `solution.md` that still carries the line.* Every such solution would look corrupted
  on upgrade, over a key that now means nothing. The reader ignores keys it does not know.
- *Refusing unknown options on every verb.* The right shape eventually, but it needs each verb's
  options declared in one place, and `sdlc help` is the only list today. Worth doing when a second verb
  has the same cost.

### D-82 — The cycle is grouped into three phases, Define, Build and Operate, and a phase is never a command

**Governs:** §3.3

**Decision.** **Define** is intent, spec and plan, ending at the planning approval. **Build** is build,
verify and the pull request. **Operate** watches what is running and feeds new work back into Define as
leads (D-89). The phases are labels over the stages that already exist: they appear in the documents and
the stage panel, and nothing runs a phase.

**Why.** The framework has grown work on both sides of the cycle it was written around — a factory that
builds unattended (D-84) and a run that reads production (D-89) — and both need a name a person can hold
for where they sit. The boundaries are ones that already exist: Define ends at the one gate (§5.1), and
Build ends where a person takes the result.

**Rejected.**

- *"Design" for the first phase.* D-16 decided there is no `design` skill, and the word would read as
  its return. It also collides with the UI/UX perspective (D-90).
- *A command per phase* — `sdlc define` running intent, spec and plan. It is the chained orchestrator
  D-16 rejected: the separate stages are where a person decides to continue.
- *"Maintain" for the third.* Operate is narrower: it reads what runs and proposes; it maintains
  nothing itself.

### D-83 — Approved plans wait on an integration branch, `development`, and reach it by a reviewed pull request

**Governs:** §10.4, §18

**Amended by D-178 and D-184.** A cycle a person builds with *build it* reaches the integration branch with its plan
and its code in one pull request, from an admission made on their machine; the plan pull request remains how plans
reach the factory.

**Decision.** A solution has an integration branch, `development` by default and named in `solution.md`.
An approved cycle's planning documents reach it by a pull request from `cycle/<id>/plan`, which deletes
its branch on merge. Every built cycle is pull-requested back into it. It is the working head: main
receives only what a person promotes from it (D-88). The local approval remains **the** gate (§5.1); the
plan's pull request is admission to the factory, not a second approval.

**This reverses a non-goal.** §18 listed *"a shared batch queue"*, and D-22's section said there is no
shared queue. The integration branch is one, on purpose: a scheduled build needs one place to find
approved work, and a pipeline checks out one ref.

**Why a branch rather than a queue service.** It needs nothing that isn't already there. Admission is a
pull request the platform already reviews, the queue's contents are files the binary already reads, and
"queued" is "merged into `development` with no verify" — a listing, not a state somebody maintains.

**Why the name is a setting.** The factory checks it out and targets it, so the framework has to know
it, and teams name it differently. A person's file holds it because it decides where governed code lands.

**Rejected.**

- *Merging plans straight into the default branch.* The pull-request check refuses a chain with no
  verify, correctly — a plan with no code is not mergeable there.
- *A dedicated `planned` branch holding only plans, with code delivered elsewhere.* Plans and code would
  live on different branches, and keeping them in step became most of the design: status commits pushed
  onto it, resets, recreating it from main.
- *`develop`, GitFlow's name.* Weighed for familiarity; `development` was chosen, with `feature/...` and
  `cycle/...` beside it, since a branch `development` cannot coexist with branches named `development/...`.
- *Approving remotely, on the plan's pull request.* *"Remote plan approval"* stays a non-goal: the
  pull request admits, the local paste approves.

### D-84 — The factory automates four things — finding approved plans, building, verifying, opening pull requests — and nothing else

**Governs:** §10.5

**Amended by D-187.** The factory runs `/sdlc:build --unattended`, not `batch-build --pr --unattended`.

**Superseded in part by D-143.** The factory is no longer run on a schedule: a person starts every run, and
starting it is the confirmation D-24 asks for. What stands: the four things it automates, and its refusal to
merge.

**Decision.** The factory is `batch-build --pr` run on a schedule against `development`. It finds the
approved cycles with no verify, builds and verifies each, and opens a pull request per cycle. Review,
conflicts, merging and promotion are a person's, with tools for each (§10.5). **The factory never
merges.** The schedule is the confirmation D-24 asks for, given non-interactively; one run holds an
exclusive lock, so two never pick the same cycle; and the pipeline job's timeout is the spend ceiling.

**Why the schedule can be the confirmation.** D-24 asked once before an unattended run because volume is
a cost somebody should choose, and rejected no confirmation at all on exactly that ground. A schedule is
that choice, made once, by a person, where it can be read. D-80 already argued the same of the batch's
task list: starting the run was the decision.

**Why the timeout is the ceiling, and not the gate.** D-66 removed the remediation ceiling and said that
if an unattended batch is ever seen running away, the remedy is a ceiling put back deliberately. The job
timeout is that, at the layer that owns the money: it stops the run, it writes no outcome, and it leaves
the gate's progress rule as it is.

**Why it never merges.** Merging what passed was weighed. Code would reach `development` read by nobody,
the factory would need permission to push past branch policy, and two pull requests that pass apart and
break together would land with nobody watching. Merging stays a person's act until practice shows it
can be trusted to something else.

**Rejected.**

- *The factory merging the cycles that passed, leaving only conflicts and escalations as branches.* Above.
- *A state file — `queued.md` — recording what the factory took.* Merging the plan queues it, and the
  factory's branches and pull requests hold the rest (D-85). A file would mean the factory committing to
  `development` every night, unreviewed.
- *Claim and outcome commits pushed onto the shared branch*, and *a `factory/<id>` ref marking a claim.*
  Both were the factory writing to a shared branch; under this decision it writes to none.
- *One delivery branch per night, with a multi-cycle `verify-chain`.* A cycle is the unit of review and
  of rejection; batching them makes rejecting one cost the rest.
- *A scheduler or queue service.* A pipeline schedule and an exclusive lock are the whole of it.

### D-85 — Every cycle the factory touches gets a pull request — a draft when it did not pass — and a cycle's branches sit under `cycle/<id>/`

**Governs:** §10.3, §10.5, §16

**Amended by D-184.** `cycle/<id>/build-unattended` is also where *build it* builds a person's cycle, in a process of
its own; it is no longer the factory's alone.

**Decision.** A cycle that passed gets a pull request ready for review. A `blocked` or `escalated` cycle
gets a **draft** pull request carrying the attempted code, the verify and the evidence; its check goes
red, which is accurate. A cycle's branches are named by the kind of work:

| Branch | Who | What |
|---|---|---|
| `cycle/<id>/plan` | a person | the planning documents; deleted when its pull request merges |
| `cycle/<id>/build` | a person | a build run by hand |
| `cycle/<id>/build-unattended` | the factory | a batched build |
| `cycle/<id>/forward` | the cycle | a release-targeted fix carried into `development` (D-88) |

Any `cycle/<id>/...` branch on the remote holds the cycle back from the factory, and the sitrep names
it and why. Deleting the branch puts the cycle back in the queue. The bare `cycle/<id>` stays readable
for cycles already on one; nothing new creates it, since git cannot hold both forms at once.

**Superseded in part: D-23.** That entry rejected *"opening one for a `blocked` cycle with a warning — the
verdict is the only thing between unattended building and unreviewed work reaching a pull request."*
The fear was work that should not merge being presented as though it might. A draft is the platform's
own statement that it is not ready, and the check refuses a blocked or escalated chain at the merge
regardless — so the verdict still stands between the work and the branch, and what changed is that the
work is now somewhere a person looks.

**Why a blocked cycle needs one.** Without it, its verify lives only on a throwaway pipeline agent, so
nobody sees it, and the next run builds it again, every night, at full cost — `development` shows an
approved cycle with no verify until something merges.

**Why the branch is the claim.** The factory writes to no shared branch (D-84), so the only durable mark
that it took a cycle is something it pushed. A branch costs nothing, needs no cleanup the pull request
does not already do, and its name records how the cycle moved — which the pull request keeps after the
branch is gone.

**Rejected.**

- *`build/<id>` for the factory beside `cycle/<id>` for the author.* Two roots for one cycle; under
  `cycle/<id>/` everything about it is in one place.
- *The factory reusing `cycle/<id>`.* It is the author's planning branch and may still exist after its
  pull request merged, so its existence could not say whether the factory had taken the cycle.
- *No pull request for a cycle that did not pass.* Above.

### D-86 — Collisions are resolved at merge, one pull request at a time, by a person — the claim graph advises rather than schedules

**Governs:** §10.1, §10.5, §15, §18

**Decision.** Every cycle in a batch builds independently from the same base. The claim graph no longer
serialises groups or rebases one onto another; it predicts which pull requests will conflict and suggests
a merge order, in the sitrep. A person merges each pull request in turn, and resolves a conflict with
`resolve-conflict`, which is widened from its enumerated list to any conflict on a cycle's pull request,
**inside the cycle's declared files**, ending in fresh evidence and a fresh `verify`. Two of its rules
stay: the same setting with two values stops, and migrations are regenerated, never merged. Every open
pull request into `development` is re-checked when another merges (§13), and `development` itself builds
on every merge.

**This reverses a non-goal and a scope.** §18 listed *"resolving merge conflicts as the primary
strategy"*, and `resolve-conflict` was enumerated because *"a skill that resolved whatever happened to
conflict would quietly become the thing that merges real code."* That fear was an agent merging code
nobody checks afterwards. Here every resolution is rebuilt, re-verified in a fresh process (D-01) and
reviewed on its pull request before anything merges.

**Why build independently.** Serialising and rebasing made a batch a stack: rejecting one pull request
invalidated every one built on it, and a person reviewing the morning's work could not take them in any
order. Independent builds cost a conflict at merge, which is where a person is.

**Why it stays inside the declared files.** If fixing B after A's rename means editing a file B's plan
never named, that is a change of plan, not a merge. It stops and hands back, and the person reaches for
`steer`, a reopen or an abandonment.

**Rejected.**

- *Keeping the serialised schedule under the factory.* Above.
- *The factory resolving conflicts unattended.* Deferred, not rejected: what practice should show first
  is which conflicts recur and how often a resolution stays inside the declared files.
- *Re-checking a pull request only when it conflicts.* It misses the case that matters — two pull
  requests that merge cleanly and break together — until after both have landed.

### D-87 — The pull-request check reads the diff: a plan alone gets the admission check, anything else the full chain

**Governs:** §13

**Decision.** When a pull request changes only one cycle's planning documents — intent, spec, plan,
their findings rounds and the approval — `verify-chain` runs the **admission check**: every planning
document's shape is sound, the standing decision is `approved`, the three hashes match, and every round's
upstream matches. It builds nothing and asks for no verify. A pull request that changes anything else gets
the full chain, as before.

**Why the diff and not the branch name.** Whoever opens the pull request picks the branch name. One file
outside the planning documents, and the full chain runs and fails — so a plan's pull request cannot carry
code past the check.

**Why there is a check at all.** The first instinct was none, since there is nothing to build. But a
required check that never reports blocks the merge on GitHub, and the cost of a hash comparison is
seconds. The factory refuses an unapproved or edited plan on its own, so what this guards is code arriving
on a plan's pull request.

**Rejected.**

- *No check on a plan's pull request.* Above.
- *Choosing by branch name — `cycle/<id>/plan` gets the light check.* A label the author chooses.
- *Azure DevOps path filters excluding the planning documents from the policy.* Native, and correct on
  that platform; GitHub has no equivalent, and the rule would live in two platforms' settings rather
  than the binary.

### D-88 — Main is outside the guarantee, and a fix for a release is carried forward into `development`

**Governs:** §13, §18

**Decision.** The guarantee covers what reaches `development`. Promotion to main — by merge commit, from
a stable point, usually through `release/<version>` — is the team's process, and the framework has no
part in it beyond saying, in the adoption guide, that main's branch policy is theirs. A fix found on a
release is a cycle like any other, with the bug as its lead (D-89). Its intent may name a release branch;
the cycle then runs from that branch and back into it, built by hand, and **opens a second pull request,
from `cycle/<id>/forward`, carrying the same fix into `development`.**

**Why the framework stops at `development`.** Promotion is where a team's release practice lives — QA,
release branches, sign-off — and every team's is different. The framework's promise is about how a change
is admitted and verified; once that has happened on `development`, what is promoted and when is a
decision about the product, not the change.

**Why the forward pull request is opened by the cycle.** The next release is cut from `development`, so a
fix that reached only the release branch ships its bug again. A list of fixes awaiting a forward port is
a list people learn to stop reading. A clean cherry-pick is checked by build and tests, as a clean merge
is; one that conflicts goes through *fix it* — `resolve-conflict`, then a fresh verify (D-186) — because the record
it carries verified the release's code, not `development`'s.

**Rejected.**

- *Fixing on `development` and cherry-picking onto the release.* Workable, and it remains open to a team;
  it makes an urgent release wait for a full pass through `development`.
- *A separate "sub-intent" artifact for a bug.* A bug is a small intent; a second kind of document would
  need a second set of rules.
- *`init` writing a step for main's branch policy.* It would put the framework back into the step it has
  stepped out of.
- *Squashing `development` into main.* Main and `development` would stop sharing history, and every
  promotion would need a reset or a merge back.

### D-89 — A lead is a reference to something in a tracker, and Operate files work items rather than writing its own artifact

**Governs:** §3.4, §15

**Amended by D-200.** A lead seeds a suggested intent rather than an interview; the person still confirms it,
and a premise in the lead they never said is asked about. What stands is that no lead stands in for the person.

**Superseded in part by D-143.** Operate is no longer a scheduled run: the factory builds and nothing more, and
`sdlc operate` is a command a person runs. What stands: a lead is a reference to a tracker item, and Operate files
work items rather than an artifact of its own.

**Decision.** A lead is anything a person can hand `intent` to begin a cycle, named by a prefix spelled in
full: `azuredevops:1234`, `github:56`, `jira:PROJ-123`, `suggestion:<cycle>/<finding>`, or a path. Only
those prefixes are read as one; anything else is a path. The binary fetches and normalises a lead —
deterministic, so the binary's — and the skill interviews from that; the intent records the reference so
the cycle's pull request can link and close the item. Operate is a scheduled run that queries the
solution's telemetry store, groups errors by a signature, strips personal data, and files a work item for
each signature with no open one. The tracker and the store are declared in `solution.md`; credentials
never are.

**Why the tracker is the intake.** A lead file of Operate's own would have needed three answers the
tracker already has: review is triage on the board people already use, dismissal is closing the item,
and deduplication is the signature on open items. And Operate files nothing into the repository, so
nothing unreviewed lands on `development`.

**Why through `intent` and not a new skill.** `intent --from` seeds the interview and the person still
answers it. A lead-to-intent skill would skip the interview, which is the shape D-16 rejected.

**Why a work item is untrusted.** A public issue is written by anybody, and it is handed to an agent. The
binary marks it as data in what it prints, and the planning approval stands between it and any code.

**Rejected.**

- *A lead file committed to `development`.* Unreviewed commits on the shared branch, and dismissal would
  need a person-only file of its own.
- *A lead report under `.sdlc/reports/`.* Read back by nothing, so it cannot deduplicate across runs — kept
  only for a solution with no tracker.
- *Short prefixes — `ado:`, `gh:`.* Chosen against in favour of names a reader does not have to decode.
- *Operate as a skill.* Querying, grouping, deduplicating and filing are all deterministic, so by §15.2
  the run is the binary's.

### D-90 — A perspective is a method that steers authoring and judges in a fresh reader of its own

**Governs:** §6.5

**Amended by D-175.** The rules a perspective may block on are the bullets in its Rules section that open with an
id, parsed by the binary; an id in a sentence there is a reference.

**Corrected 2026-11-14.** The fixtures below — an artifact with a planted defect, and a suite that holds a
perspective's reader finds it — are not built: they need a model to run, so they are an evaluation outside the
suite (§6.5). The rest of the decision stands.

**Amended by D-164.** A perspective reads a cycle's first verify round only.

**Decision.** A perspective — security, operability, maintainability, accessibility, UI/UX, infrastructure
and cost, data and migrations, API compatibility, performance — is a document embedded in the binary, the
way a stack profile is. It carries a **method** for examining the work, the **questions** it asks at each
stage from intent through verify, the **rules** it enforces, and the **evidence** it requires. Authoring
stages read a short *cover this* list per active perspective; `interrogate` runs one fresh process per
active perspective with its full method, then **one reconciling reader** over that round's findings;
`verify` asks each perspective's questions of the evidence. Security, operability and maintainability are
always on; the intent names any others, and the plan's declared files add what the intent missed. Only a
finding citing a rule blocks; what a method finds beyond the rules is a suggestion.

**When two perspectives' findings contradict**, neither is applied: both become suggestions, each with
its reasoning and a reference to the other. A rule beats a method finding. Two rules that cannot both be
met are a conflict, as D-64 already records one, and go to a person.

**Why a method and not a label.** A filter over the rule set makes nobody look harder: a rule says what
is forbidden, not how to find it. What a security reviewer brings is the method — trust boundaries traced,
every input followed to where it is used.

**Why it steers as well as judges.** A missing threat model found at verify costs a rebuild; written in at
plan it costs nothing. A perspective that only judges finds what it could have prevented.

**Why a reader per perspective.** One reader holding every rule spreads its attention, and a reader that
has found three security problems tends to stop before the missing empty state. The reconciling reader
comes after, so no reader is anchored by another's findings and order decides nothing.

**Why it never widens.** The first version said the spec was where perspectives add the most, and the
spec skill wrote each list in. In a trading solution's first cycle the no-new-scope rule (`CON_05`) then
blocked five criteria the lists had put there — keyboard use, an accessibility scan, announcements,
failure logging, the provider's key — because nothing in the intent asked for them. The rule was right:
a list that arrives with every cycle is not a person asking. So a list steers the criteria the intent
asked for, and what it would add instead reaches the intent through a person (D-97).

**Why the intent names them.** The spec is where perspectives shape the most, and declared files first
exist in the plan. An automatic step choosing them would decide unseen how much scrutiny a cycle gets; a line in
the intent is seen in the interview and covered by the approval's hash.

**Every perspective proves its cost.** It ships with fixtures — an artifact with a defect planted in it —
and the suite holds that its reader finds it.

**Rejected.**

- *A skill per perspective.* Nine skills differing in what they read, with methods moved into skill text.
- *One reader with every perspective.* Above.
- *Subagents.* A subagent is spawned by the session that wrote the artifact; the fresh process exists so
  the reader has no stake (D-01).
- *A perspective as a tag on rules.* The first proposal: it changes what a reader is shown, not how it
  looks.
- *Each reader seeing the earlier readers' findings and removing what conflicts.* Order would decide whose
  finding survives, later readers would be anchored, and the readers would run one at a time.
- *A new tier for perspective rules.* The three tiers and the declared stack are already every place a rule
  may live (§7.3).
- *Counting an active perspective's list as support for a criterion under `CON_05`.* It would end the
  contradiction by letting every list item into every spec unasked — removing the guard rather than
  routing round it, since nobody would ever have chosen those criteria.

### D-91 — One repository, one binary, two plugins: the sdlc plugin is the engine and the factory runs it unattended

**Governs:** §12, §16

**Decision.** The factory ships as a second plugin from this repository, on the same release, using the
same binary. Anything a person uses in a cycle — every stage, `intent --from`, `resolve-conflict`, the
sitrep read locally — belongs to the sdlc plugin and works with no factory. The factory adds no stage and
no rule: it adds what runs unattended or on a schedule — the pipeline templates, the headless runner,
Operate's scheduled run. It requires the sdlc plugin rather than copying it.

**Why one binary.** The factory depends on the core contracts — `verify-chain`, the claim graph, the
evidence format, the artifact schemas — and two binaries would put version skew on exactly those.

**Rejected.**

- *Two repositories.* The same skew, across a release boundary. Worth revisiting only if a different team
  owns the factory.
- *One plugin.* A solution that never runs unattended would carry pipeline templates and a scheduler it
  does not use.

### D-92 — The toolchain's raw evidence is a pipeline artifact; the summary, the base and the chain stay committed

**Governs:** §4.5

**Amended by D-161.** The verify round's evidence hash covers the coverage summary as well, and the cycles
directory's ignore file keeps what the chain reads whatever the repository's own ignore file says.

**Superseded in part: D-13**, which kept the original beside the summary in the cycle's evidence. That
stands locally, while a build runs; what changes is what is committed. `build.log` and `tests.trx` are
ignored by git and published by the pipeline — the trx to the platform's test tab, so Azure DevOps shows
the tests and the coverage. `tests.json`, `base.sha` and the chain stay committed, because the
pull-request check reads `tests.json` and verify's citations rest on it.

**Why.** Every cycle committed a build log nobody reads after the merge and a trx file the platform
displays better than a diff does. The record that matters to a later reader — which tests ran and what
they concluded — is the summary, and that stays with the code.

**What it costs.** A verify statement citing the build output points at a pipeline artifact, which the
platform keeps for a retention period rather than forever. `CON_08` is still met when the claim is made;
a reader long after may not be able to open what it cited. So the verify skill cites `tests.json` for what
ran and how it ended, and the raw output only for what the summary does not hold.

**How it holds.** The cycles directory's ignore file carries the two patterns, and opening a cycle
appends any block an older file lacks, because the file was written only when absent and every solution
that had opened a cycle went on committing both — the first governed solution did, for two cycles, after this was decided.
The verify round's evidence hash covers `tests.json` and `diff.patch` only: the pull-request check
recomputes it on a clean checkout, where the log is not, and a round recorded under the old hash, which
carried the log, is recomputed that way. The pull-request pipeline reports its own run with
`--report-trx` and publishes it — Azure DevOps to its test tab, GitHub as an artifact.

**Rejected.**

- *Committing everything, as before.* Noise in every cycle's diff, kept forever, for a file nobody reopens.
- *Moving the summary out too.* `verify-chain` reads it, and `propose` and `suggestions` read the record.

### D-93 — A row is declined by answering it, a release names what was never asked, and adoption stamps its release

**Governs:** §8.2, §9

**Closes the gap D-28 left open** — *"the judgement half, proposing changes to constraints and the tech
stack, remains open"* — for the declared stack. Update mode refreshed what the framework owns; nothing
told a solution what a release had added to the profile or the stack rules, and nothing told a person
that a repository's framework files were a release behind the binary on their machine.

**Decision.** Three parts.

1. **A default is declined by writing `none`, never by deleting its row.** A rule was already declined
   by `false`. So *no row at all* means one thing: nobody was asked.
2. **What was never asked is named, and nothing writes it.** A default the default profile declares, or
   a stack rule this release ships, with no row in the declared stack is listed by `sdlc stack`, named
   on `doctor`'s `declared stack` check — sound, because it is information — named under the drafter's
   rename command, and named at the end of an update's report. The `init` skill, on an update, reads the
   repository and proposes an answer for each; the person decides, and the answers go into a draft they
   rename. The draft stays a byte copy.
3. **`.sdlc/README.md` carries the release that last wrote the framework's files**, and `doctor`'s
   `framework files` check compares it with the binary: older or missing is a problem a person fixes by
   running `init`; newer is a problem fixed by upgrading the binary, since re-running the older one would
   roll the files back.

**Why `none` rather than an "added in" version on every row.** A version history would let a tool say
what is new since a solution last looked, at the cost of release metadata on every row and rule and a
version recorded in a person's file — which adoption cannot write after creating it, so it would freeze
at adoption while reading as current. Declining by answering needs neither: absence is exact. It also
records the decision. *We use no ORM* was invisible when the row was deleted; now it is a row a plan
reaching for one departs from.

**Why against the default profile only.** It is the one profile a draft is written from (D-76). Every
other profile's rows are in the options menu to copy across; a .NET solution asked about experiment
tracking at every release would learn to stop reading the list.

**Why the stamp lives in `.sdlc/README.md`.** Adoption rewrites every file it owns in one run, so one
stamp speaks for all of them; that file is the framework's outright and is markdown. A hook configuration
is a host's JSON with a schema of its own, and the pipeline already pins the version it installs.

**What it costs.** A stack placed before this release was told to delete what was not true, so the first
comparison names every row it deleted — a deleted row and an unasked one look the same. Each is answered
once with `none`, and the list is quiet after that. The `init` skill says so before showing the list.

**Rejected.**

- *Reporting new rules only, and leaving new rows to the options menu.* No convention changes and nothing
  is ever noisy — and it misses most of what a release adds, which is rows. The axe row in 0.23.0, the
  case that raised this, would never have reached a solution adopted before it.
- *The drafter adding unmentioned rows to the draft.* The draft is a byte copy so the rename applies only
  what somebody changed (D-67); a tool filling in rows makes the judgement while looking like bookkeeping.
  The skill proposes and a person answers instead.
- *Migrations with up and down steps, as EF Core has.* EF owns the data it migrates; here a migration
  could write only the framework's files, which update mode already regenerates whole, and could only
  print a draft for a person's. A cycle's artifacts are signed — an approval hashes the planning
  documents — so rewriting them into a new format would invalidate every approval; a format change is
  read by the binary instead, as every one so far has been (`framework_version`, meant for this, was retired by D-160). And *down* is reinstalling the
  older binary and running `init`, so a down step is compatibility code D-81 already declined to carry.
  Revisit when a release changes the *shape* of a person's file — and then as a drafter and a `doctor`
  check, not a numbered chain.
- *A version in the solution document, or in the declared stack.* Adoption creates the solution document
  once and never rewrites it, and a version in the stack is a field a person must remember to move. The
  stack needs no version to say what is new.
- *A migration skill of its own.* The judgement — does this row apply here — is the one the `init` skill
  already makes when it edits a first draft from the repository. A second skill would make it twice.
- *`init` interviewing again on an update.* Update mode is valuable because it is mechanical and
  repeatable; the walk is the skill's, after the command, not the command's.

### D-94 — Adoption drafts all three files a person places, commits, and creates the integration branch

**Governs:** §5.3, §8.2, §9, §15.2, §16

**Superseded in part by D-144.** The refusal of uncommitted work moved from `sdlc new` to `sdlc branch <id> plan`
without a worktree, the one step that switches a checkout. What stands: adoption drafts the three files, commits,
and creates the integration branch.

**Decision.** Five parts, from one walked adoption.

1. **`init` places none of the files only a person writes; it drafts three.** `solution.draft.md`,
   `techstack.draft.md` and `constraints.draft.md`, beside where each goes, never over a draft already
   there, and ignored by git. The constraints draft has its header and no rule.
2. **Each carries a note at its top saying only a person changes the file**, and why an agent's write is
   denied — and `docs/mechanisms/protected-files.md` says how the guard works, once.
3. **The report and `doctor` name every draft left, its rename and the commit**, not one command.
4. **A placed solution document still carrying the prompt is a `doctor` problem**, and the check knows
   the drafter's prompt as well as the old placeholder.
5. **After its commit, `init` creates the integration branch and switches to it** when it exists neither
   locally nor on the remote — `development`, or `--integration-branch <name>`, which is refused when the
   document records another. `doctor` fails while it is missing. And **`sdlc new` refuses while anything
   is uncommitted**, naming the files; the intent skill asks the person what to do with them.

**Recovering a draft is running `init` again.** The drafts are ignored, so a clone taken before anything
was placed has none of them and nothing recording the origin. `init` drafts again whatever is neither
placed nor drafted, and decides the origin as a first run would — with the files adoption itself commits
not counted as code, so its own hooks cannot reclassify a new solution as adopted. `.sdlc/README.md`
says so in the solution.

**Why: the walk.** Adoption wrote `solution.md` with one placeholder, then named `sdlc draft solution`,
whose draft carried a *different* one — the first said nothing reads the prose, the second that every
plan does — and the person was told to rename the second over the first. The rename changed nothing but
which placeholder was there, and the check knew only the first, so `doctor` said *nothing is left to
place* over a paragraph that said nothing. Meanwhile no `development` existed, so the cycle's plan branch
started from `master`, and the placed stack and paragraph — uncommitted — rode onto it as the first
cycle's work. And the guide had the person run `sdlc branch` after the skill already had.

**Why drafts and not the file, when D-62 rejected adoption writing it.** It did write it, despite that
entry: create-but-never-modify on the one file adoption observes. Drafting it is what D-62's rejection
actually asked for, and the keys adoption observed are still recorded — in the draft, which a second
`init` reads as recorded until the file is placed.

**Why fail on the placeholder, when D-79 rejected it.** D-79's reason was that nothing read the prose, so
failing every fresh repository on it would make `doctor` unusable in a script. Both halves moved: the
plan reads the paragraph for what good looks like, and every fresh repository now fails `doctor` anyway
until two files are placed — so the exit code is accurate rather than noisy.

**Why the refusal over uncommitted work is in the binary.** A file listing decides it, which is the
binary's by the rule every command follows, and a person opening a cycle by hand gets the same answer as
the skill. What to do with the files is the person's; the refusal decides nothing about them.

**Rejected.**

- *A `sdlc place` command that renames the drafts.* The rename is the decision, and a command that made
  it would be the exception D-09 refuses to create.
- *Committing the drafts.* A draft is a proposal; committed, placing it reads as a delete and a create,
  and a draft left behind would reach a later cycle's diff.
- *Requiring `constraints.md`.* A solution with no rules of its own is sound, and a step that is usually
  skipped teaches people to skip steps (D-79).
- *The integration branch as a row in the declared stack.* The declared stack is what a plan is judged
  against, and a branch name gives `CON_15` nothing to judge. It decides where governed code lands, which
  is the solution document's (D-83).
- *Removing `sdlc branch` and having the intent skill run git itself.* `build`, `batch-build` and the
  forward branch need the same base calculation, and the binary is where it lives once. The person's path
  no longer names it; the skills do.
- *The intent skill stashing uncommitted work on the person's behalf.* Work moved out of sight is work
  somebody has to find.

### D-95 — The intent interview settles the type first and asks by type, one question at a time, with examples

**Governs:** §3.1

**Amended by D-200.** The interview described here is the path for `--interview`, a new solution and a request
too thin to read a direction from; the default suggests the intent and asks what it inferred. The type still comes
first, and parts 3 and 4 hold on both paths.

**Decision.** Four parts.

1. **The type comes before the first question.** `/sdlc:intent --type bug|add|change` names it; a lead may
   carry it; a new solution has no flag and is detected — `origin: scaffolded` and no cycle yet approved.
   Otherwise the opening answer decides it and the skill confirms in a line. A flag wins over detection,
   and a flag the answers contradict is asked about rather than followed.
2. **The interview opens with one question** — *what is this cycle for?*, or for a new solution *what
   should someone be able to do first?* — **then asks a short set for the type, one question per turn**:
   a bug's reproduction, a feature's person and job, a change's dependants, a new solution's users and
   bounds; then what must keep working, what is decided, and what it touches.
3. **Every question carries example answers**, all tailored from the solution's paragraph and what the
   person has said, pointing different ways and carrying no figure — **and *not sure* is an answer**,
   recorded by what it is about: an unmeasured figure as unconfirmed, an unanswerable question under
   `Open`, something nobody has found out nowhere.
4. **The skill takes no sentence.** Text typed after its name is read as the answer to the opening.

**The sections do not change.** `## Problem` opens with who has it, and for a bug fix follows the
reproduction's order, but the set of sections is the same for every type.

**Why.** The interview asked the intent's section headings as questions — *what happens today that
shouldn't, what must not change* — so it read as a form and got abstract answers, and a person starting
work honestly could not answer most of it. The type shapes the whole conversation, yet was settled last.
Asking by type, one question at a time, with examples, is the refinement conversation an agile team
already has; the intent's sections are the story it produces — who, under `Problem`; what they want, under
`Wanted outcomes`; why, under `Problem`; and the type says whether it is a bug, an addition or a change.

**Rejected.**

- *The "As a… I want… so that…" template as the intent's shape.* Not because "I want" is a solution —
  wanting is the problem space — but because the intent already holds every part of a story, and a
  one-line story on top would be a second place to say the same thing that fits a bug fix or a new
  solution poorly. An answer that names a mechanism is caught by the interview's probe, *what does not
  having that cause?*, whatever the format.
- *Generic examples beside the tailored ones, to loosen the tailored one's anchor.* The first version.
  In a trading solution's first cycle the person was offered a die, a sales chart, paper, no
  multiplayer, a six-sided die and one button, picked none of them, and found them no help — while the
  tailored *"watch it move minute by minute"* still reached the intent as an unattributed granularity
  and became its only blocker. The generic ones did not loosen the anchor; tailored examples that point
  different ways and carry no figure do the same work without the noise.
- *A sentence argument.* It skipped the guided opening and was where a solution got typed. `--from`
  covers starting from text somebody already wrote.
- *`--type new`.* A new solution is a fact about the repository, which the skill can read; in an adopted
  one it could not be true.
- *Detecting a new solution from "no intent yet".* An adopted solution's first cycle has none either.
- *Offering a new solution's first cycles as choices.* It is the one place the skill would draft rather
  than elicit; the opening question with examples does the same work without putting the agent's idea of
  the first cycle in front of the person's.
- *Sections per type, or a section for who.* The sections are what the schema checks, the spec derives
  from and the approval hashes, and they are the same for every type — which is what lets the questions
  vary. Specs or interrogations that keep failing to *find* something would be the evidence for a section.

### D-96 — The factory's agent is an image built from one commit, and the first thing the factory bundle ships

**Governs:** §10.5

**Decision.** `factory/` holds a Dockerfile that builds an Azure Pipelines agent carrying `sdlc`, Claude
Code and the `sdlc` plugin, with the binary packed and the plugin copied from the commit being built. It
runs on a Linux host as a systemd service, one fresh container per job, registering into a pool of its
own with a token scoped to agent pools. It is the headless runner D-91 named, and the first piece of the
factory bundle; the bundle's manifest, the pipeline templates and Operate's scheduled run stay where they
are until there is a second template to ship.

**Why from one commit.** D-91 kept one binary so the factory and the engine could not drift, and an agent
assembled by hand reopens exactly that gap: the binary from one install, the plugin from another. Built
together they cannot disagree, and the image carries no version number of its own to go stale.

**Why a fresh container per job.** A factory run ends in branches and pull requests and nothing else
(D-84), so whatever a job leaves on the agent is debris the next one may read. Exiting after one job
makes "nothing carries over" a property of the agent rather than a cleanup step.

**Why a machine of its own.** The factory runs the agent with its permission prompts off, and a solution's
integration tests need the host's Docker, which is control of that host. On a person's own computer, or
under their account, a run could reach every repository and credential they have, and would build with
whatever their working copy of the plugin held that night.

**Rejected.**

- *Installing the tools on an agent by hand.* The two halves drift, and nothing says so until a run
  reinstalls from a feed that may not exist.
- *An image written into each solution.* A copy per solution drifts from the binary it has to match, and
  a solution does not own the factory's agent.
- *A container that restarts in place.* Docker's restart policy keeps the container's filesystem, so a job
  would inherit the last one's work directory.
- *Docker Desktop as the host.* It runs only while somebody is signed in, and sits beside that person's
  own credentials.
- *A registry before a second machine needs one.* The image is built where it runs; a registry is an
  account, a credential and a push step for one host.
- *The whole second plugin now.* A manifest and a moved command with one file behind them; it comes with
  the second template.

### D-97 — A person takes a raised suggestion into the intent through `steer`, by its id

**Governs:** §3.2, §6.5

**Amended by D-176.** `CON_05` is now `CON_26`, which counts a criterion another rule in force requires as
supported. What stands: a raised suggestion reaches the spec through the intent, by its id.

**Decision.** A spec's criteria derive only from the intent (`CON_05`), and that rule does not loosen.
What a perspective finds beyond the intent reaches it one way: **a person names the suggestion's id to
`steer`**, and decides it.

| The person | Written into the intent | What the next round does |
|---|---|---|
| takes it in | `Wanted outcomes` gains it, in their words, with their name, the date and the finding's id | its reader finds the outcome stated, and the round records the finding `answered` |
| declines it | `Fixed decisions` gains *not in this cycle*, with their name, the date, the finding's id and why | its reader finds it decided, and the round records it `answered` |
| leaves it | nothing | it stays open, and stays in `sdlc suggestions` for a later cycle |

**Several in one run**, because each run re-interrogates the chain from the intent down to where the
cycle has got to; one at a time would pay that once per suggestion. With only an intent, `steer` takes
finding ids alone. The intent, spec and plan hand-backs each ask once, grouped by perspective, which to
take in, decline or leave, and skip the question when nothing is open. Only an open, non-blocking
finding of this cycle's latest rounds qualifies: a blocker is `refine`'s, and another cycle's suggestion
is a lead for a cycle of its own (`--from suggestion:`).

**Why.** In a trading solution's first cycle the spec skill wrote each perspective's list in, and
`CON_05` blocked five criteria — keyboard use, an accessibility scan, announcements, failure logging and
the provider's key — because nothing in the intent asked for them. The intent's own rounds had raised the
same concerns as twenty suggestions, and nothing asked the person to take them or leave them, so the
author used them anyway. The agent then recommended `steer` for new outcomes, which `steer` refused; the
spec skill sent a missing outcome there all the same. The rule was right and the routes around it were
wrong. A person choosing from what a fresh reader found is neither an agent widening scope nor a new
piece of work arriving midway, and it is the path that keeps `CON_05` whole.

**Why the intent and not the spec.** The spec alone defines *done*, and it derives from the intent; an
obligation written straight into the spec would be one the approval covers but nothing upstream asked
for. Written into the intent it is attributed, hashed by the approval, and every stage below it derives
from it as from anything else.

**Why no new disposition.** A disposition moves only on a fresh reader's silence (D-49). Writing the
person's verdict into the intent lets the next round record `answered` the ordinary way — and a reader
that raises the finding again is saying the wording did not settle it.

**The trust layer** is the one every steer rests on: nothing mechanical stops an agent writing a
fabricated attribution, and what catches it is a person reading the intent at the approval gate before
any code exists.

**Standing properties are not for this.** A suggestion taken in cycle after cycle — every screen usable
by keyboard — is a rule for the solution's own constraints, which `sdlc propose constraints` counts.

**Rejected.**

- *Counting an active perspective's list as support under `CON_05`.* Ends the contradiction by letting
  every list item into every spec unasked (D-90).
- *`adopted` and `declined` dispositions a person sets.* The first proposal. It would be the only
  disposition not moved by a reader, breaking D-49, and the intent already has the places to say both.
- *A decide mode on the `suggestions` skill.* It would turn a read-only listing into an editor of the
  intent and copy the chain-carrying `steer` already does.
- *A new skill for it.* The same edit and the same re-interrogation as `steer`, under a second name.
- *`steer` taking any new outcome.* An outcome nobody raised has had no reader's scrutiny and no
  interview; that is a new cycle.
- *Writing plan-stage suggestions into the plan as unapproved extra proof.* A plan proves the spec;
  what it would add goes under `Risk`, and its reader raises it for the person to decide.

### D-98 — The AppHost condition binds as `PRO_04`, and the scaffold carries the AppHost's rows from the start

**Governs:** §11.1, §11.3.1

**Decision.** Three parts.

1. **`PRO_04` on `dotnet-default`:** a plan whose work runs more than one process starts them from an
   Aspire AppHost. A process is a host project, or a backing service a developer would otherwise start by
   hand. Reaching one process, for instance by serving the page from the api, meets the rule as fully as
   an AppHost does.
2. **The scaffolded `StructureTests` carries an `AppHost` row in both tables**: it may reference the
   hosts it starts, `Api` and `Web`, and take `Aspire.Hosting` packages by prefix. The row waits for its
   project the way the `Ui` and `Web` rows do.
3. **The scaffolded `ConventionTests` fails when a project under `src/` is neither read nor named as
   exempt.** `ServiceDefaults` joins the assemblies it reads; `Contracts` and `AppHost` are exempt by name,
   each with its reason.

**Why.** The first solution to meet the condition, a die rolled from a standalone WebAssembly page and an
api, departed from the orchestration default with a reason `CON_15` accepted. The reason was cost: an
AppHost had no row in the architecture suite, so adding one was a change to the rules the cycle was
judged by. It shipped two processes started by two commands and a README still asking somebody to say
how to start the application. The traces `AddServiceDefaults` registers were exported nowhere, because
nothing set the endpoint an AppHost sets for every process it starts. A default is the right mechanism
when the cost of departing falls on the cycle that argues it. This cost fell on everybody who ran the
solution afterwards, so the condition binds. The rows remove the cost the departure rested on, which is
what keeps the rule from charging every two-process cycle a rule change. The convention guard came from
the same solution: its component library was outside every convention rule, two of its fields broke the
naming rule, and the suite was green.

**Measured rather than reasoned.** An AppHost was added to a copy of that solution with Aspire 13.4.6.
It built once a patched MessagePack was pinned, because the hosting package took a version NuGet's audit
flags and warnings are errors. It started both processes from one command and showed both on its
dashboard. With the two rows in place, every test passed with no other table edit. **It did not hand the
page the api's address.** A standalone WebAssembly page reads its configuration in the browser, where an
environment variable does not reach. The integration that does is `Aspire.Hosting.Blazor`, which is
prerelease and carries a diagnostic the build would refuse. So the rule's `Why` claims one command, the
dashboard and the exporter, and not service discovery.

**Rejected.**

- *A `LOC_` rule in each solution.* Every solution with two processes would rediscover the same rule
  after paying for its absence once.
- *Scaffolding an AppHost always.* D-55 and F-24 stand: a single-process solution would get a host it
  does not need, and `Scaffold.Files` would become conditional.
- *Leaving it a default.* The first solution to meet the condition is the outcome.
- *D-55's rejection of "a `PRO_nn` on `dotnet-default`", read as covering this.* That was a rule about
  an AppHost's container labels, which has nothing to judge until an AppHost exists. `PRO_04` judges the
  plan, which always exists.
- *Taking `Aspire.Hosting.Blazor` so the page gets the address.* A prerelease package with an unstable
  API, in every solution with a page, to remove one line of configuration.
- *Loading every `src/` assembly in `ConventionTests` automatically.* It needs every project referenced
  from the test project anyway. And it would turn the AppHost's generated `Projects` types and every
  Razor component's unsealed generated half into failures nobody chose. A guard that asks is the same
  shape `Every_project_under_src_is_named_in_both_rules` already has.

### D-99 — Operability earns `CON_20` on two cycles, and two perspectives' methods name what their readers kept finding

**Governs:** §6.5, §7.5

**Amended by D-175.** Operability blocks on `CON_20` only where it binds, at a spec; its reader's other blockers
are suggestions.

**Decision.** `CON_20` joins the global set: a spec says what is recorded when the action fails. The
operability perspective lists it as the rule its reader may block on. The accessibility perspective's
*Cover this*, *Questions* and *Evidence* name what an automated scan cannot decide: a visible focus
indicator, reflow at 320 CSS pixels, 3:1 contrast for a graphic that carries meaning, forced colours,
and focus on the failure path. The security perspective's name a control proven by what it refuses, and
disclosure checked where an outsider reads it rather than in a component's markup.

**Why.** Two trial solutions left 251 open suggestions between them. Grouped by the objection rather than
by finding, the same few came back at three or four stages of each cycle. **Operability's was the
strongest**: a failure that leaves nothing behind for whoever investigates it. The perspective's method
already asked for a criterion and a test that reads the record, the author built the gap anyway, and the
reader could only suggest. That is what a rule is for. `CON_17` covers the person told and says nothing
about the record, so this is a new rule beside it. It is not a revision, because a revision may not change
what is forbidden. **Accessibility's and security's were not missing rules**: the authors were never told
to cover them. A perspective's *Cover this* is what an authoring stage reads, and it named the scan and
keyboard focus and nothing the scan misses, so the reader found the rest every round.

**Departing from the three-cycle threshold, stated.** How a perspective earns rules says the same
objection across three cycles. This is two, and both built the same die, so part of the recurrence is
the same problem solved twice. It was adopted on two because the method had already asked and been
ignored. That is a different failure from a reader with an opinion, and a third cycle would only measure
the cost of waiting. The method changes need no threshold: they are guidance for authors, not rules.

**Rejected.**

- *`CON_17.2`.* A revision cannot change what is forbidden (§7.4).
- *Superseding `CON_17` with one rule covering both audiences.* Every blocking finding cites one rule. A
  finding about the player's message and one about the record are different remedies, and one rule
  covering both would make every citation ambiguous about which half failed.
- *A `LOC_` rule in each solution*, as How a perspective earns rules says for a solution's own pattern.
  Both solutions met it, and nothing about the objection depends on either one.
- *A `PRO_` rule for what the scan cannot see, now.* It would have to name the scan engine, which makes it
  stack-tier, and the method change is untested. A third cycle that still misses them is the evidence for
  one.
- *A rule that a control's proof includes a refusal.* It may already be `CON_06`'s question, a proof
  adequate to its criterion. The method change asks it first.

### D-100 — The panel names a stage the way the host it is printed in invokes one

**Governs:** §14

**Amended by D-187.** `sdlc build` is now a command, so the panel's `sdlc build <id>` runs where the binary cannot tell the host.

**Decision.** The Next line prints a stage — a skill — in the host's own form when the binary can tell
which host it runs in, and the host-neutral `sdlc <stage>` when it cannot. Each host's row carries both
facts: how a stage is invoked, and the environment variable the host sets in its shells. Claude Code has
both (`/sdlc:{0}`, `CLAUDECODE`); Copilot and Antigravity have neither, because a stage there is asked for
in a sentence and has nothing to type. The binary's own commands — `verify-chain`, `status`,
`draft approval`, `suggestions` — print as commands on every host.

**Why.** cycle-02 ended on `Next  sdlc pr <id>`, and typing it was answered with "'pr' is a skill" and the
`/sdlc:pr` the panel could have printed. That is one step for nothing at the end of every lap, on the line
§14 calls the most-read output in the plugin. The neutral form was deliberate, and it is kept wherever it
is the only honest one.

**Why the environment and not a flag.** The call that needs it is the one every stage skill makes when it
hands back. A `--host` flag is one more argument for every skill on every host to remember, and the one
that forgets prints the wrong form while nothing fails. The marker is set in every shell Claude Code
starts, the factory's headless runs included, and in no person's own terminal, where the neutral form and
its refusal still apply.

**Rejected.**

- *`/sdlc:<stage>` always.* Wrong on two of the three hosts, and in a person's own terminal it names
  something they cannot type there.
- *Keeping `sdlc <stage>` everywhere.* Correct and host-neutral, and costs a refusal each time.
- *Guessing a marker for Copilot or Antigravity.* Neither documents one; a guessed marker is a panel that
  names one host's invocation to someone using another.

### D-199 — An agent may run adoption: what it decides, a person places

**Governs:** §9

**Supersedes D-28's** "human-invoked and never model-invoked".

**Decision.** The pre-tool hook no longer judges `sdlc init`. An agent may run it in any mode, and the `init` skill
runs it rather than handing a person the line, and commits what the person placed: the rename was the decision,
and the commit only records it. What the hook guards is unchanged: the seven files only a person
writes, a findings round and the harvest ledger.

**Why.** Everything that needs guarding is already a protected file. Adoption decides three things a person must:
the origin, the stack and the rules, and it only drafts each (D-94), so they bind when a person renames the draft.
The rest it writes -- the hook configuration, the pipeline, `.sdlc/README.md`, the line-endings rule, the pin -- is
the framework's own: an agent could already edit each directly, since none is a protected path, and `verify-chain`
compares each with what this release writes at the pull request, which does not care who ran `init`. So the rule
guarded nothing those two did not, and it cost: every upgrade ended in `doctor` sending a person to type a command
the agent had named, and its text match refused commit messages, pull-request bodies and searches that only
mentioned the command.

**Rejected.** *Allowing it only once `solution.md` is placed*: the case it kept -- an agent adopting a repository
nobody agreed to govern -- produces drafts on a local branch, which bind nothing until a person places them and
reach nobody without a pull request. It added a condition, a directory walk and a word list of ways to change
directory, to guard a commit a person still reviews.

### D-238 — The factory is started with one command, worked out from what the solution records

**Governs:** §10.5

**Decision.** `sdlc factory run [--buffer <n>] [--pipeline <name>]` starts the factory on the recorded platform through
that platform's own CLI, signed in as the person: `gh workflow run sdlc-factory.yml --ref <integration branch> -f
buffer=<n>` on GitHub, `az pipelines run --name sdlc-factory --branch <integration branch> --parameters buffer=<n>` on
Azure DevOps, where `--pipeline` names a pipeline called something else. It prints the command, then runs it. It
refuses on a local solution, and where the pipeline file was never written.

**Why.** Starting the factory meant remembering a workflow file's name, the branch to run it on and the input it takes,
on two platforms that spell all three differently. The binary already knows each one. A person's command still starts
it, so starting it stays the decision to spend (D-143), and the token is the platform CLI's, never the binary's (D-89).

**Rejected.** *Running the series locally under the factory's name*: the factory is the run on the platform's agent,
with its own sign-in and its own sitrep; a local series is `sdlc series run`. *Calling the platforms' APIs directly*:
it would mean the binary holding a token (D-89).

### D-237 — A check a newer release tightened is accepted by a person, not rebuilt for

**Governs:** §8, §10.6

**Decision.** The binary keeps a list of the pull-request checks each release added or tightened, by the name each
check reports and the release line it changed in (`CheckChanges`). When the chain check refuses a cycle on a check that
changed in a release later than the newest release any of the cycle's findings rounds records, it says so -- what
changed, in which release, under which release the cycle was judged -- and names `sdlc draft approval <id>
--accept-check "<check>"`. That drafts an **`accepted_checks`** entry for the cycle's approval ledger: the checks, who,
when, and a reason the person writes. Placed, the check passes for that cycle, saying it was accepted. Like a deviations
entry it never stands as a decision about the cycle, so the approval before it stays in force. A cycle judged again
under the newer release accepts nothing: the check holds it as it now stands. The list is kept by hand, in the change
that adds or tightens a check; it is empty until one does.

**Why.** A series moved to a newer release partway through, to take a fix, and its finished cycles were judged again by
checks that did not exist when they passed. Nothing they did had changed. Rebuilding them spends a build on work that
was right when it was made, and pinning the old release keeps the bug the move was for. Which release judged a cycle is
already recorded (D-131, D-160); only the list of what changed was missing.

**Rejected.** *Pinning a series to the release it started on*: the move was usually to take a fix the series needed.
*A deviation in `deviations.md`*: a deviation quotes the approved text it departs from, and this departs from none;
and a recorded deviation is accepted by merging (D-181), which a check that refuses the pull request never allows.
*Accepting every check that changed, unasked*: some tightened checks catch something real, and only a person can say
the cycle stands. *A new protected file*: the approval ledger is already where a person's decisions about a cycle live.

### D-236 — A wave holds no dependencies: blocker waves first, then work waves, with one setting, the cycle buffer

**Governs:** §10.6

**Supersedes D-228's** wave size and its one item at a time for building; planning stays one item at a time per
process.

**Decision.** **A wave holds nothing that depends on anything else in it.** It takes its items itself, from a list a
person gives it or from its pool: a **blocker** is a ready item that something else in the pool names in its
`succeeds:` or `waits_on:`; when any blocker is ready the wave is a **blocker wave** and takes only the ready blockers,
most waited-on first; otherwise it is a **work wave** and takes everything ready. Blockers that block each other never
land together, because the one waiting is not ready until the other merged. **A wave closes on a new blocker**: when it
parks a cycle -- on work not merged yet, or on a blocker it wrote (D-235) -- it starts nothing more, finishes what is
running, and closes, and what it never started is **released** back to the pool, so the blocker gets a wave of its own
straight away. **One setting, the cycle buffer**: at most that many cycles in progress at once, planning or building,
2 unless a person says (`--buffer` on `sdlc series start`, `sdlc wave run` and `sdlc factory run`); each wave records
its own. Two cycles that declare the same file never build at once. **There is no wave size and no wave limit**: a
series takes on its frozen list and nothing else (D-231), shown with its size before it runs, and the number of waves
follows from what waits on what.

**Why.** D-228 bounded a wave because the whole spend landed in one usage window and a limit reached mid-wave left
every item half done. D-233 removed the second -- every step is committed -- and the buffer bounds the first. A wave
size was a number a person picked to stand in for "until the work is done"; the list already says what the work is.
Blocker waves first unblock work as early as the dependencies allow, and closing on a new blocker handles it the moment
it is found rather than after a wave of unrelated work.

**Rejected.** *Filling a blocker wave's idle slots with independent work*: faster in total, but it mixes the two kinds
of wave and delays the close; a blocker wave is kept to blockers. *Finishing a wave before handling a blocker it found*:
the blocker waits behind every cycle the wave has left. *Two settings, parallel builds and a buffer*: they overlap; one
number says how much is in progress. *A cap on how many cycles a series takes*: the frozen list, printed before it runs,
is that cap.

### D-235 — A wave sorts its trouble: parked, a blocker it writes, taken out, released

**Governs:** §10.6

**Decision.** A wave never leaves a cycle half done. **Parked**: planning's park check finds the cycle needs a file only
another unmerged plan creates (D-145). **A blocker it writes**: the wave's judging step decides a stopped cycle needs
work no cycle covers -- a missing prerequisite, or a test that comes and goes that its change did not cause (D-216) --
and runs `sdlc wave defer <cycle> --needs <slug> --what <line> --why <reason>`, which writes that work as a successor
with **`blocks: <cycle>`** in place of `succeeds:` (it waits on nothing, so it is ready at once) and parks the cycle on
it. With `--test` and `--results` it first checks the run shows the test failing and a recorded run shows it passing.
**One new blocker per cycle**: a second needs a person. **Taken out**: its verification stays blocked, its build does
not finish, its merge conflicts, or the suite fails on the merged result; it is never merged, its branch is pushed, and
the wave's record says why. **Released**: never started, because the wave closed on a new blocker. **Stopped**: an item
whose planning could not settle, waiting for a person. The wave's record, `.sdlc/waves/<id>/wave.json`, holds what git
cannot show -- taken out, released, stopped, the blockers it opened -- and its report carries **Blockers found**,
**Taken out** and **Needs a person**. Taken out is not abandoned: a person starts a wave from it later.

**Why.** One blocked cycle used to hold a run's whole pull request, and the only answer was to abandon everything.
A fix for a test that comes and goes was the one case a series answered itself (D-232); a missing prerequisite is the
same shape, and both are work that has to come first.

**Rejected.** *Holding the stopped cycles inside the wave until the fix passes*: it breaks the rule that a wave holds no
dependencies, and a standalone wave could never fix itself. *Writing the blocker as a successor that `succeeds:` the
cycle it unblocks*: the cycle waits on it, so the two would wait on each other. *A new kind of file for a blocker*:
parking and successors already say everything it needs. *No limit on blockers per cycle*: one cycle could keep
generating work and never be built; one, then a person.

### D-234 — Three levels, each doing one job: a cycle, a wave that carries cycles, a series that carries waves

**Governs:** §10.6

**Amends D-205 and D-206**, whose runs built every cycle one after another on the run's branch, **D-187**, whose
`sdlc build --run` started the build playbook for a whole run, and **D-232**, whose series held a fix inside its wave.

**Decision.** **A cycle** carries one intent to a verdict. **A wave** carries a set of independent cycles to its own
branch, `wave/<id>`: it picks them (D-236), plans each that needs it in a process of its own and a worktree of its own,
builds each on `cycle/<id>/build-unattended` taken from the wave's latest with `/sdlc:build <id> --unattended --no-pr`,
merges each that passes, sorts what does not (D-235), and writes one record. It never knows whether a person or a series
started it, and hands back the same record either way. **A series** carries waves: it starts each from the series'
latest and hands it its list as the pool, waits for it to close, merges it into `series/<id>` and tests the result,
copies what it carried into its own record, and starts the next until a wave takes nothing; then one pull request. It
never picks, orders or reads a cycle. **The binary drives both** -- `sdlc wave run`, `sdlc series run` -- and **does every
merge**, one at a time on its own thread under a lock every process on the machine shares, running the whole suite --
`dotnet build`, then `dotnet test --report-trx` -- on the merged commit. A conflict is abandoned and named; a red suite
undoes the merge; records alone are merged without a suite. A green merge keeps its **merge evidence** -- the commit and
that run -- in the run's folder, and **the run's pull-request check reads it** whenever it holds every built cycle's
recorded head, and the last cycle's run otherwise. When a series' branch did not move while a wave ran, merging the
wave lands the tree the wave's last merge was tested on, and that run is kept as the series'. Before its pull request,
a run that fell behind its integration branch takes it in the same way; one that conflicts opens nothing and waits
for a person (D-227).

**Why.** One branch meant one cycle at a time, every conflict at the end against the last cycle, and no way to leave
one cycle out without leaving everything. An agent cannot drive a run: a series is hours of builds, and no host lets one
shell call last that long. And a series that planned and built its waves itself held cycle logic twice, once in the
series and once in the wave. Built side by side, two cycles can each pass and fail together, so the suite on the merged
result is the one run that holds both.

**Rejected.** *Cycles merging straight into the series branch*: it saved one suite run per wave, which the reuse rule
saves anyway, and it made a wave in a series behave differently from a wave on its own. *Collapsing series into wave*:
a wave would have to hold dependencies, and a series' readable waves would be lost. *Host subagents for parallel work*:
not every host has them, and they share their parent's session. *Rebasing cycles onto the run*: it rewrites the commits
the evidence names. *Resolving a conflict in the binary*: which side wins is a person's (D-86).

### D-233 — A run loses at most the step it was on: each step committed, each wave pushed, and a stop never reads as a finish

**Governs:** §10.6

**Decision.** Six small changes, each closing a way a real series lost more than the step it stopped on:

- **Each step is committed** as it finishes: `to-plan` after every document, round and refine; `build` after the code,
  the evidence, the verdict and each remediation. A stop costs the step in hand.
- **A build starts at the step `sdlc status` names**: evidence with no verdict goes straight to verify, a blocked
  verdict to remediate. Committed work is never built again.
- **Each wave is pushed** once its commit is made, so a lost worktree or machine loses nothing a wave finished.
- **Every process the binary starts is given `CLAUDE_CODE_PRINT_BG_WAIT_CEILING_MS=0`**, Claude Code's own setting,
  so a long evidence run in the background is never stopped at ten minutes. **`sdlc series run` reads the series'
  record when its process exits**, and exits non-zero when the last wave is not recorded built, whatever the process
  said.
- **The brief panel shows the shape**, departures included, and `to-plan` counts a document done only with no blocker
  and no shape problem. `sdlc round verdict` refuses a verify with a section it does not carry.
- **`sdlc series start` prints what its process may run**, and what only this machine allows, before anything is spent.

**Why.** A real series lost its first run to the ten-minute background limit, which killed a twenty-minute evidence run
and exited 0; its next run hit the usage limit with a wave's planning uncommitted; and two of its cycles were refused
by the pull-request check after they were built, for a plan departure that named no decision and a verify section the
check does not allow. Both of those checks existed; the loop that should have met them never printed the first, and
nothing wrote the second where it was written. The goal a person set: a run that stops loses at most the step it was
on, never a cycle or a wave.

**Rejected.** *Pinning a series to the release it started on*: a series that meets a framework bug is fixed by moving
to the release that fixes it, and a pin would strand it. The binary already hands every command to the release the
solution pins, and a run's process loads that release's own skills. *Refusing to start a series when this machine
allows a command `build_tools` does not name*: a machine allows many things no build needs, and nothing declares what
an evidence script runs, so the binary can show the difference and not judge it. *Committing once per wave, as
before*: the wave's planning is hours of rounds, and a usage limit lands wherever it lands.

### D-232 — A series fixes a test that comes and goes itself, first in the wave it stopped, and says so in its report

**Governs:** §10.6

**Amends D-231**, whose list took nothing added once a series started, and **D-216**, whose fix in a cycle of its own
was always a person's to open.

**Decision.** Under `approval: none`, when a build in a series hands back a cycle not finished because a test failed
that its change did not cause (D-216), the series runs `sdlc series fix --test <name> --results <file> --holds <ids>`.
The binary accepts it only on evidence: the failing run's results show the test failing, and a cycle's recorded
evidence in the working copy shows it passing. Accepted, it writes the fix as a successor that succeeds the cycle the
test passed in, puts it first in the open wave and first on the list, keeps the failing run's results in the series'
folder, and records the fix in `series.json` with the cycles it holds. The wave is handed back with the fix first;
each held cycle reads *waits on its fix* until the fix passes, then is built again — a blocked one remediated — and
reads *held: its fix did not pass* if the fix stops, which ends the wave as any stopped cycle does. A held cycle that
was recorded again on top of the fix and is still blocked keeps its verdict. **Bounded:** one fix a wave, never a
second for one test, never under `approval: required`, and a fix is not counted against the wave size. `sdlc series
status` and the run's report carry an *Added by the series* section: each fix, the test, where it passed and failed,
and what it held.

**Why.** A real series under `approval: none` stopped mid-wave on a test whose body check matched a random trace id
about once in 140 runs: it had passed twice on the pipeline's platform and failed the third time. The solution's own
decision, and D-216, said the fault is fixed in a cycle of its own before more evidence is recorded, and every
remaining build in the wave recorded evidence through that suite, so the series could only stop and ask a person to
open a cycle whose content the evidence already dictated. A series under `approval: none` exists so nobody has to be
in the loop; the person wanted the deviation explained in the report, not a stop. The fix's substance is the test and
its two runs, which the binary can check, so writing it needs no judgement the build had not already made.

**Rejected.** *Letting the series add any successor it finds necessary*: it is exactly the mid-run membership D-231
closed, and a series could then grow without bound. Only a fault that stops the wave's evidence, shown by a run, is
added. *Detecting the flake by running the suite again at the same commit*: it is the rerun D-216 forbids, and a run
that happens to pass would be taken as evidence. A recorded pass and a run's failure are already two runs.
*A person editing the series to insert an approved cycle, or editing which cycles depend on which*: it keeps a person
in the loop for a fix whose content is fixed by the evidence, and editing dependencies would change planning
documents the rounds hash. Under `approval: required` that is still the way, because nothing unapproved is built there.
*Counting the fix against the wave size*: it would push a planned item out of a wave it was already in, to be lost
from the series if no later wave had room.

### D-231 — A series takes only from its list, frozen when it starts; its waves still take what is ready

**Governs:** §10.6

**Amends D-205**, whose series took whatever was ready against its branch at each wave.

**Decision.** `sdlc series start` works out the series' list in its worktree and commits it in `series.json`: every
item the series could reach — ready against its branch, or waiting only on items the list holds before it — in
order, each placed in the first wave its predecessors allow that has room, up to the wave limit times the wave size.
What waits on work the series does not carry, and what its waves cannot hold, is left out and counted. It prints the
list beside what the series will do. `sdlc series wave` takes only items on the list, or cycles they became: what is
ready then, at most the wave size, so the wave beside each item is a forecast and the waves taken are the record. A
cycle its planning parks stays the series' and is taken back by a later wave once it is ready. The series finishes at
its wave limit, with its list taken, or with nothing on it ready. A series whose list was never frozen has it frozen
as its first wave is taken; one that has taken a wave without one takes whatever is ready, as before. `sdlc series
status` shows the list, the wave each item was taken in, and which of each cycle's steps -- intent, spec, plan,
verified build -- its own files show done, worked out on every read and never stored.

**Why.** A series' membership was decided one wave at a time, so nobody could see what it would take on before it
spent anything, a successor written mid-run could join it, and a cycle its planning parked was counted as taken and
never taken again. Continuing a stopped series (D-230) wants the same thing a person reviewing one wants: a fixed list
to read progress against. The cycles' own files already say how far each got, so the list holds membership only.

**Rejected.** *Freezing the waves as well as the items*: what a wave can take depends on what the wave before passed,
so a fixed assignment breaks the first time planning parks a cycle or a verification blocks one. *Storing a checklist
of steps ticked as each finishes*: it is a second record of what the cycle's files already show, wrong whenever a stop
falls between doing a step and ticking it, and an assertion where the framework advances only on evidence. *A plan of
every wave written at the start*: the same forecast as freezing the waves, with more to go stale. *Having a person
approve the list before the series runs*: under `approval: none` nobody reads plans before code, and a list is less
than a plan; printing it is enough, and the waves limit still caps the spend.

### D-230 — A series that stops partway is continued: the wave it stopped in is finished before the next is taken

**Governs:** §10.6

**Amends D-205**, whose record said what each wave took but not whether it was done.

**Decision.** Each wave in `series.json` carries `done`, the time `sdlc series wave --done` recorded it built, and the
series playbook runs that once every item of the wave has an outcome or has stopped with its reason, before it
commits the wave. `sdlc series wave` reads the last wave first: **not recorded built, with an item still to start,
plan or build** — a successor no cycle was opened for, a parked cycle ready and not yet taken back, a cycle with no
plan or no verification — it hands that wave back, each item with what is left of it, and takes nothing new. It does
so before the wave limit is asked, so a series that stopped in its last wave finishes it too. A last wave with
nothing left is recorded done as the next is taken, so a series that stopped between building and recording loses
nothing and runs nothing twice. A person continues a stopped series with `/sdlc:series <id>`, which runs `sdlc series
run` in its worktree again. A record written before the key existed reads every wave as not recorded built, which
matters only for its last.

**Why.** A series stopped mid-wave — the usage limit D-228 describes, a closed session, a killed process — had no way
back. Running it again took a new wave: the stopped one counted against the limit, its items were listed as taken so
no later wave took them again, a successor whose cycle was never opened was lost from the series for good, and a
stop in the last wave went straight to the pull request with that wave unbuilt. `to-plan` and `build` already pick
up a cycle from where it stopped; what was missing was the series knowing which wave it was in.

**Rejected.** *Working out whether a wave is done from its items' states alone*: a cycle whose loop could not settle
stays planned, so the series would hand the same wave back after every pass and never end. *A token per run, a wave
taken by an earlier run being one to finish*: it rests on an environment variable surviving into every shell the
agent opens, and a person running the playbook's commands by hand would carry none. *Re-taking the stopped wave's
items into a new wave*: it spends a wave of the limit on work already counted, and loses the numbering the report
reads by.

### D-229 — Only the records of work in progress skip a pull request's build; what a person wrote, or a cycle's folder removed, is tested before it merges

**Governs:** §13

**Amends D-193**, which skipped the build and the tests on every pull request that changed nothing outside `.sdlc/`.

**Decision.** `sdlc admission` answers `true` only when every path a pull request changes is in a cycle's folder,
a successor or a series' folder, and no cycle's file is deleted: a plan, a slicing with its successors, an admission,
a successor reviewed, a series' record. A started successor's file may go, as it does in the pull request that opens
its cycle. Anything else under `.sdlc/` — `decisions.md`, `constraints.md`, `areas.md`, `techstack.md`, `solution.md`,
`theme.json`, a harvest's own records — or a cycle's file deleted, as a harvest's close does, answers `false`, and the
pipeline builds and tests it. The chain judges every one as before. What a branch brought up to date takes the merge
on, nothing built, is unchanged: everything under `.sdlc/` (D-227).

**Why.** D-193 accepted that a solution test reading a record would be skipped on such a pull request and named by
the integration branch's merge build one step later. It happened: a governed solution's harvest close — 23 cycles'
folders removed, decisions superseded and reworded — passed its pull request with the build and the tests skipped, and
its merge to the integration branch failed two of the solution's own tests, one reading a superseded decision's
wording and one counting on the cycles' review records being tracked. One step later was a red integration branch,
after a person had approved the merge. The pull requests the skip exists for — a plan's paperwork, a slicing, a
successor — are frequent and touch only work in progress, which no test reads; a harvest's close is rare, and is the
one that changes what a solution has every reason to test.

**Rejected.** *Dropping the skip*: the plan and successor pull requests it was made for would pay a full run again,
ten minutes of end-to-end tests for files nothing reads. *A rule that a solution's tests do not read `.sdlc/`*: a
solution testing its own decision record is reasonable, as D-193 already allowed for its documents. *A key in
`solution.md` switching the skip off*: one more setting, which helps only the team that already knows the failure.
*Listing what to build rather than what to skip*: a new record the framework adds later would then be skipped
unseen; listing what may be skipped fails safe, to a build.

### D-228 — A series' wave takes a few items, three unless a person says, and a series runs them one after another

**Governs:** §10.6

**Amends D-205**, whose wave took everything ready against the series branch.

**Decision.** `sdlc series start --waves <n> [--wave-size <n>]` records how many items one wave may take beside its
wave limit, 3 when no size is named, and refuses a size below one. `sdlc series wave` takes no more than that: parked
cycles first under `approval: none`, since each was planned once already, approved cycles first under `approval:
required`, then successors. What is ready past the size stays ready for a later wave, and the wave says how many wait.
A record written before the key existed reads as the default, so a series already running takes its next wave at
three. The waves times the wave size is the most a series can take on, and both numbers are the person's.

**A series runs its items one after another, in its own process, never handed to subagents or background tasks at
once.** `series` says so for every skill it runs, `to-plan` for every cycle it takes, and `sdlc series wave` prints it
under each wave.

**Why.** A real series under `approval: none` took its first wave from a backlog of twenty-five ready successors, and
its process opened every cycle and handed them to planning agents running at once. Eleven minutes later it had spent
about six million weighted tokens — four and a half in orchestration, each agent rebuilding the same 100–180k of
context, one and a third in reader panels — reached the person's usage limit, and stopped with five cycles partly
planned, two of them to a plan, twenty untouched and nothing built. Planning the whole wave would have cost about
fifteen million before a line was built. The wave limit bounded how many waves, not what one wave could take, so the
spend a series could reach was the backlog's size, which nobody chose. Run at once, the items cost no less in total
and the whole spend lands inside one usage window; a limit reached mid-wave leaves every item half done, where one at
a time leaves the finished ones finished.

**Rejected.** *Requiring the size, as the wave limit is required*: a small default is safe to leave unsaid, and one
more number asked at every start is one more decision the person did not want. *Capping the whole series' items
rather than each wave's*: a wave is planned and built before the next, so the wave is what one stretch of spend and
one failure can reach. *Taking successors before parked cycles*: a parked cycle's plan exists already and waits only
on code that has now landed. *Leaving parallelism to the agent and capping only the size*: the size bounds the total;
the timing is what met the usage window, and nothing in the skill had told the agent which way to run.

### D-227 — No pull request is opened from a branch that has not taken its target's latest, fetched rather than assumed

**Governs:** §10.3

**Amends D-86:** a build whose target moved while it ran is brought up to date before its pull request opens, rather
than at merge; a conflict is still a person's, and the factory still never resolves one.

**Decision.** `sdlc up-to-date [--base <branch>]` fetches the target from origin — the integration branch unless
`--base` names another, a release branch for a cycle carrying a fix to one — by an explicit refspec, so a clone
following one branch alone still learns its head. It exits 0 when what is checked out holds that head, and refuses
otherwise, saying how many commits behind, whether a merge would be clean or where it stops, and how to bring the
branch up to date. It refuses a target it could not fetch as well, since nothing was compared.

- **Every pull request the skills open asks it first**, on the branch pushed: `pr` in every form — a plan, a
  slicing, a sandbox's admission, a verified build, a draft, a run, and an update to one already open — and
  `close-cycle` before a harvest's close; `sdlc upgrade apply` asks the same before it pushes a move. First, because a merge it asks for changes what `pr-ready`, the gate and
  `verify-chain` then read.
- **A branch of records alone** — everything it changes under `.sdlc/` (D-193) — takes the
  merge and is asked again. Nothing was built, so nothing is judged again; the chain check that follows reads the
  merged branch. A merge that stops on a conflict is aborted and handed back: a conflict in a record is a person's.
- **A branch of built code** is handed back, because the merge changes the code its verification judged and that
  verification goes with it. `remediate`, through `resolve-conflict`, merges, builds, records fresh evidence and
  verifies again in a fresh process, and that verdict is the one judged against the new base. **Unattended** — the
  build's process, a run, a series — it does so only when the merge is clean, then asks for the pull request again;
  a merge that stops on a conflict opens nothing, and the report names the files. On a run's branch it is the run's
  last cycle that is remediated: its fresh run is the one the run's check reads (D-206).
- **Merge, never rebase**: the branch may already be pushed, and the pull request is squashed when it lands, so a
  merge rewrites nothing (D-197).

**Why.** A person asked for a check that nothing is pushed for review from a branch that has not pulled the latest,
when records were starting to be written by more than one branch at once: a record two branches each add to, merged
by the platform's text merge, can count one thing twice or lose a line, and nobody sees the merge that did it. D-86
left a stale base to the pull request's re-check, which judges the merge only after a reviewer has started on a diff
that is not the one that will land, and a record merged clean by text passes that check while being wrong. The local
copy of the target is as old as the last fetch, so a check that did not fetch would pass exactly when it mattered.

**Rejected.** *Folding the check into `pr-ready`, `admit` or `verify-chain`.* Each answers for some forms of pull
request and not others, and none fetches; one command every form asks is one place, and a check that writes nothing
but a fetch. *Refusing only when a merge would conflict*: a clean text merge of a record is the case that miscounts.
*Merging built code without verifying again*: the verdict would describe code that no longer exists. *Rebasing*:
it rewrites a pushed branch, and the squash makes a merge free. *Leaving `sdlc upgrade apply` out*, as made from the
integration branch's head: it is made from whatever is checked out, which a person's clone can hold stale, so it asks
too before it pushes, and a move found behind is made again from the latest rather than merged. *Passing when the
fetch fails*: offline is when a stale copy is likeliest, and a pull request needs the remote anyway.

### D-226 — A perspective does not re-raise what a decision settles, and two rules forbid the miss beside the one they named

**Governs:** §6.5, §7.5, §7.6

**Revisits D-90, D-127 and D-151.** **Supersedes `CON_02` and `CON_21`** with `CON_28` and `CON_29`. The old entries
stay on the page verbatim, so the findings that cited them stay readable.

**Decision.**

- **A perspective's reader is told that a standing decision settles what it states.** Where the method would ask
  what a decision answers, the reader raises nothing; where the document departs from the decision or goes past
  what it settles, the suggestion names the decision's id; and a suggestion that the solution should settle
  something is raised only while no decision does. The perspective prompt says it once, for every perspective.
  Security's method names the case that showed it: who may start work that reaches the main branch, what review
  stands in for approval under `approval: none`, and what an unattended identity may do, are the solution's to
  settle once, in its decisions.
- **`CON_28`** is `CON_02` with the silent guess beside the stated one: an intent may not leave a wanted outcome its
  spec cannot test without choosing a measure or a reading the intent leaves unsaid, unless an open question or an
  unconfirmed assumption records that it is unsettled.
- **`CON_29`** is `CON_21` with the other way a proof misses: it may not assert exact words a person is shown — a
  message, a label, a heading, a title — where its criterion does not fix those words. Still judged per criterion.

**Why.** One governed solution's harvest of 23 cycles found the security reader raising, in every cycle, who may
open a cycle and what the factory's identity may do, under `approval: none`. Its readers are already handed the
decisions (D-151), and a solution can settle exactly this in one — the pull request is the review, the platform's
permissions bound the identity — but nothing told a perspective that a decision closes a question rather than being
one more thing to read. Every cycle paid a suggestion and a disposition for it. Saying so in the prompt every
perspective shares fixes it for every perspective and every settled question, rather than one at a time.

The same harvest found three cycles' rules readers raising "the spec will have to guess" — a threshold "clearly
shorter" never set, a scope left between two readings — as suggestions resting on no rule, one standing six rounds
at the spec that settled what the intent had left open. `CON_02`'s title asked for unknowns as open questions;
its `Forbids` named only the guess stated as fact, and a reader judges the rule's words (D-176). And seven cycles
found proofs asserting a sentence the criterion never fixed. Such a proof is not weak in the sense D-127 bounded —
it reaches its criterion — but it fails a build that meets the criterion in other words, so the build writes the
test's sentence and the plan has settled user-facing wording nobody approved at the spec. Each is a change to
what is forbidden, so §7.4 makes each a new rule.

**Why neither reopens D-127.** D-127 removed the rules that blocked on what a reader could imagine, because for any
test there is a defect it would miss and the loop never ended. Both new halves are read off the documents: an
outcome with no measure and no open question recording it, a literal in a proof that its criterion does not hold.
Neither asks a reader to imagine; each forbids something a person can point at, and each rule's `Why` keeps D-127's
line — what a reader can imagine left open, or imagine fooling a proof, is a suggestion.

**Rejected.** *A place of its own to record that the security question is settled*, which the harvest asked for.
The decisions record is that place; what was missing was the reader honouring it. *A rule in each perspective
forbidding the question once settled.* A perspective's rules are what it may block on (D-175); this is about what
it should not raise at all. *Showing a perspective the harvest's ignored and declined concerns too.* That is the
reconciler's to match (D-221), and a perspective reader stays blind to the record
by design (D-108). *Revising `CON_02` and `CON_21` in place.* Each widens what is illegal, and a revision that does
that loses the old rule for real (§7.4). *A rule of its own for pinned wording*, as the harvest proposed. It is a
question about one proof and its criterion, judged per criterion with the rest of proof adequacy; a second rule
judged over the same rows would split one answer between two readers' rows. *Forbidding every literal a proof
asserts that the criterion lacks.* A proof may assert an identifier the plan chose or a value the criterion implies;
the harm is wording a person reads, which the spec is where a person approves.

### D-225 — A harvest is read by groups and counted by ids: an abandoned cycle's suggestions in one answer, a plan's shape whole, a note's cycles named

**Governs:** §3.4, §15

**Amends D-204:** a note's `Cycles:` line is required, and holds cycle ids or `all`. **Amends D-189:** a plan's
shape is one passage. **Extends D-153:** a covered line may answer an abandoned cycle's suggestions together.

**Decision.**

- **An abandoned cycle's open suggestions go to its successor in one answer.** A `## Covered` line
  `- <cycle>/*: successor:<slug> — <how>` answers every open suggestion of that cycle. `harvest record` refuses it
  for a cycle of the sitting that is not abandoned, and when anything but a successor answers it. The report says
  how many each abandoned cycle holds, and the reviewer counts the line as answering them.
- **The summary stays a few lines however large the sitting.** Past eight themes to an answer, `sdlc harvest summary`
  shows the eight largest and counts the rest on one line; `--all` shows every one. The suggestions skill aims for no
  more than eight themes to a section.
- **A plan's shape is one passage**, its bullets kept, in `harvest decisions`. An intent's fixed decisions are still
  one passage a bullet.
- **A bound on one piece of work is not a fixed decision.** The intent skill writes *not in this piece* into the
  outcome it limits, and a bound every slice of a slicing shares into one slice, or into the solution's decisions
  when it reaches past the slicing — never word for word into each.
- **A note names the cycles whose record shows it.** `Cycles:` is required, by id or `all`; a line of prose there is
  refused. The export counts the distinct cycle ids a note names and sends no count when it names none, rather than
  one. `framework-harvest` heads a surface with the most cycles any one note names, never their sum, and says it is
  a most.
- **`framework-harvest` handed a solution's own `framework-harvest.json`** says so and names
  `sdlc harvest framework --out <file>`.

**Why.** One governed solution's sitting over 23 cycles. Its decisions reading held 600 passages, 497 of them
fragments of plan shapes — 305 for the first six cycles alone — so an approach two plans shared read as forty bullets
and never as one choice. Its suggestions sitting held 2,869 open suggestions in 235 answer groups, which the summary
printed one line each; an abandoned cycle's had to be answered one by one though its successor replanned the work.
15 of the later cycles' 95 fixed decisions were scope statements, and three batched intents repeated the same five
word for word, each one a passage for the harvest. And its framework notes misled the reading they were for: twelve
notes from the suggestions sitting named no cycles and were each stamped with all 23, one note's cycles were the words
*all 23 of this sitting* and counted as 1, and the reading summed them into "48 cycles" for a surface of a 23-cycle
solution. The first attempt to read it at all handed the tool the solution's file rather than an export, and got a
JSON conversion error.

**Rejected.** *Counting an abandoned cycle's suggestions as answered by abandoning it*: a suggestion may still be
worth taking further, and naming the successor is what says which work carries it. *Allowing `<cycle>/*` for a passed
cycle*: its suggestions were raised against code that shipped, and each is still a question about that code.
*Capping themes in the file*: the themes are the sitting's choice and recording reads every line; the cap is in what
a person is shown. *A plan's shape split by sub-heading*: plans carry none, and a reader compares approaches whole.
*An intent section for scope*: the spec's `Out of scope` already names what an intent did not ask for, and a section
would be one more shape every stage reads. *Keeping the sitting as a note's default cycles*: the default is what
stamped notes about one cycle with twenty-three. *Recounting notes already recorded*: the ledger is the binary's
record of what a sitting answered and is never rewritten; a note recorded before this release keeps its cycles, and
exports what its ids give. *Deduplicating cycles across notes in the reading*: an export carries counts, not ids, by
design (D-204).

### D-224 — A build names what it was refused and what it may run, a grant may be one command line, nobody queuing a run can skip its tests, and a retired command is found where only a person can change it

**Governs:** §8.3, §10.1, §13, §15.2

**Amends D-202**, whose `build_tools` held bare command names alone, **and D-196**, whose skip of a promotion's tests
the Azure DevOps pipeline read from a variable anybody queuing a run could set. **Extends D-148 and D-191**, whose
renamed commands the binary answers: the list it answers from is read by `doctor` too.

**Decision.**

1. **A build says what it was refused.** The build's and the series' own processes answer in the host's JSON format,
   and `sdlc build` and `sdlc series run` print the hand-back it carries, then each tool use the host refused, as
   `tool: command`, once each, under *no test failed for it*, with the `build_tools` entry that would grant it. An
   answer that is not that object is printed as written and refuses nothing.
2. **A build says what it may run before it starts.** It names what `build_tools` granted, and each shell rule this
   machine's own host settings add beyond every build's tools and that grant -- the user's settings and the
   worktree's local file, both this machine's alone -- because a build here may use them and the factory is refused
   them. `doctor` says the same as a sound check.
3. **A grant may be one command line.** A `build_tools` entry is a bare command name, as before, or a command line
   that starts with one: `docker build`, `pwsh -File scripts/evidence.ps1`. A line is allowed as itself and with more
   words after it, and nothing else. Its later words may hold an option, a value or a relative path; a wildcard, a
   quote, a variable, a redirection, `..` or a second command fails the document as before.
4. **What skips the tests is set by a step, never by whoever queues the run.** The Azure DevOps verify pipeline
   declares `admission`, `promotion` and `tested` as `false`, which Azure Pipelines does not let a run override at
   queue time, and each step sets exactly `true` or `false`. On GitHub the skip is already a step's output. Both
   templates say the skip passes over the tests and their publishing, never the build or the chain, and never a
   team's own step, which carries no condition on them when it must run on every pull request. The `pipeline`
   guidance says a team's own skip takes the same shape.
5. **A retired command is found where only a person can change it.** The commands a release renamed are one list in
   the binary, which answers them; `doctor` reads every file only a person writes outside a cycle for a command in
   backticks on that list, and names its line and what to write instead. The constraints draft names no command:
   `.sdlc/README.md`, which every upgrade rewrites, names the ones it used to.

**Why.** One governed solution's harvest, over 23 cycles, handed the framework four notes on these surfaces. A build
stopped by a refused tool looked the same as a failing test: the output never named the command, and nothing said
which tools were in effect, so an allowance in a person's own settings let builds pass on a grant that was broken
and would fail in the factory. A grant was the tool whole -- a shell, a container runtime -- when the need was one
command. The verify pipeline's skip had no account of what stops a person queuing a run from setting it, and on
Azure DevOps nothing did: `tested`, `admission` and `promotion` were ordinary variables, so a value given at queue
time skipped the tests, the build or the chain. And a scaffolded constraints header still told people to run a
command two releases had renamed, which no upgrade could change because only a person writes that file.

**Rejected.**

- *Starting the build with the user's settings left out*, so a machine's allowance could not mask anything. Those
  settings also hold how a person signs in and which model they use, and a build that could not start for that is
  worse than one that says what it was given.
- *A refusal read from the build's own report.* The playbook already says to name it, and the note is that it did
  not; the host's record of what it refused is a fact the binary can read, where the report is a sentence.
- *A wildcard grant, `docker build *`, written by the person.* A wildcard is what `build_tools` refuses, because a
  person writing one cannot see what else it matches; the binary adds the one it means.
- *Output variables named by step on Azure DevOps.* A queue-time variable can be given a dotted name too; a
  variable the file declares cannot be given at all.
- *Rewriting the stale header on upgrade.* The file is a person's, and a tool that edits it once edits it again.
- *Flagging every command a person's file names that this release does not answer.* A typo or a stage typed at the
  binary is not something a release took away, and the binary answers a stage by naming its skill.

### D-223 — What a document cites by number points at something, and a suggestion in another's words is that one

**Governs:** §4.2, §6.1, §8.1.1, §15.2

**Extends D-139**, whose departure check already refused a `Departs from` naming a decision the record does not hold,
**and D-115**, whose ledger holds each concern once. **Leaves D-108 unchanged**: whether two statements in different
words are one concern is still the reconciler's judgement.

**Decision.**

- **A decision cited is a decision placed.** An intent, a spec or a plan citing a `DEC_nn` the solution's
  `decisions.md` does not hold — anywhere, not only on a departure line — is refused: `sdlc round prompt` composes no
  reader for it, `sdlc round` records no round of it, and `sdlc status` and `verify-chain` report it as a shape problem.
  A superseded decision is accepted, as a departure from one is; a fenced block quotes rather than cites; a record that
  does not parse is `sdlc decisions`' to report, not a reason to refuse the document.
- **A criterion cited is a criterion the spec has.** A spec, a plan or a verify citing a criterion by number the spec
  does not have — a plan's proof entry or row, a verify's adjudication, or prose such as *criterion 4* or *criteria
  2-4* — is refused the same way, and a spec numbering its criteria out of ascending order is too. A reference that
  names another cycle beside it — its id, a `successor:`, *another cycle* — is left alone.
- **Both hold only cycles opened on 0.58 or later**, so no document an approval already covers is refused for them.
- **A suggestion is something to read, once.** `round collect` sends back a reader that raised a finding with no
  statement, makes an empty gist no gist, and carries a suggestion in the same words — past spacing and case — as one
  earlier in the round, or as one the cycle's ledger holds, under that one's id, whatever the reconciler named.
  `sdlc round` refuses a new suggestion with no statement, an empty gist, or another's words.
- **A new working copy says what of this checkout's record it will not hold.** `sdlc branch <id> sandbox`, and a plan
  worktree, name each file only a person writes under `.sdlc/` whose text differs from the integration branch's they
  start from, and say to commit and push it first if it is meant to bind the work.

**Why.** One governed solution's harvest of 23 cycles found readers doing lookups. In six suggestions of one cycle
and three of two others, readers reported an intent or plan citing `DEC_25` or `DEC_30` while the record they were
handed held `DEC_01` to `DEC_15`. The cause was not stale readers: the person had placed decisions 16 to 44 in their
own checkout days earlier and committed them only at the harvest's close, while the cycles were planned in sandboxes
cut from the committed integration branch, as D-144 has them. The authors read the record in the person's checkout;
the readers read the sandbox's. Nothing said the two differed, and by the time the decisions were committed `DEC_25`
named a different choice. In three more cycles readers caught a criterion number left behind by a renumbering, and
criteria out of order. In two cycles of that solution a suggestion stood with an empty gist, and a verify suggestion
was recorded again word for word under a new id the next round because the reconciler missed its own ledger's entry —
each one an item a person had to answer twice. Every one of these is a lookup a reader paid a round to do.

**Rejected.** *Handing readers the person's record rather than the checkout's*: a cycle is judged by what its branch
holds, which is what reaches the pull request; a record nobody committed binds nothing yet. *Refusing a sandbox while
the record differs*: D-144 rejected refusing a cycle over work that cannot reach it, and what differs may be meant for
other work. *Recording on each round the decisions hash it handed readers*: it would say afterwards that the record
moved, where the refusal says it before a reader is paid. *Matching statements loosely — by gist, or by most words*: two
concerns phrased alike would merge, and D-108 has a distinct concern merged into another as the failure to avoid; only
the same words are a lookup. *Holding the framework's own `D-nn` ids too*: a solution's documents cite its own record,
and a framework decision is cited by a person reading this repository, not by a cycle's reader. *Applying the checks to
cycles in flight*: an approved plan citing a number would need a reopen to say what it already said.

### D-222 — A verdict says why a criterion is not met, bounds only met criteria in `## Open`, and reads a numbered diff; verify readers leave what no stage acts on

**Governs:** §4.3, §4.5, §6.5

**Amends D-120**, whose evidence check also reports a cited diff line where its quote is not, **D-130**, whose rewrite
in place also corrects those lines, **and D-90**, whose security perspective takes a build that fails on a vulnerable
package as its dependency audit.

**Decision.**

- **A Not met says which of two it is.** Each opens `Not met (contradicted).` when the evidence shows the criterion
  failing, or `Not met (unproven).` when it does not show it either way. Both block alike: unproven is still unmet.
  `sdlc round verdict` refuses one that says neither.
- **An entry under a verify's `## Open` names the met criterion it bounds**, as `Criterion 2: …`. `sdlc round verdict`
  refuses an entry naming no criterion, one the verdict does not adjudicate, or one it marks Not met. A section that
  says nothing is open, with no list, is left as it is.
- **A verify round reads the diff numbered.** Every verify reader, the adjudicator and the diff reader get each hunk
  line's number in a margin, the new file's for an added or unchanged line and the old file's for a removed one. The
  patch on disk is unchanged.
- **A citation whose quote is in the diff on other lines is listed, never refused.** `sdlc evidence check` reports it,
  the round's readers are handed the list and told it is not a finding, and an adjudication that rewrites in place is
  handed it to correct.
- **A verify reader raises a suggestion about the built change or its evidence, and nothing else.** Not how a Met is
  worded, and not whether the plan chose the right proof: the plan was approved with it. A Met claiming more than its
  quote shows still breaks `CON_22`. The rules reader and every perspective at verify are told so.
- **Every reader is told when the build is the dependency audit.** When `Directory.Build.props` sets `NuGetAudit` and
  treats warnings as errors, with no audit warning let through, the round's shared block says a passing build is the
  audit's clean result, and the security perspective asks for no scan beside it.

**Why.** One governed solution's harvest of 23 cycles found each of these standing in every cycle. One verdict marked
four criteria Not met on coverage gaps with no evidence the behaviour failed, and an unproven credentials criterion read
as a leak; remediate cannot tell code to fix from a proof to strengthen when both read alike. One verdict kept three
`## Open` entries the evidence settled or no criterion asked, and a reader stood on them for nine rounds: §4.3 said what
the section is for on a verify, and nothing read it. Readers' verify findings were again and again a line reference off
by one beside a quote that was right, because a unified diff never says which line is 41 and the adjudicator counted.
Verify readers raised the wording of Met lines resting on the plan's approved proof in every cycle, where a suggestion
can only become a successor (D-164) and no successor is about a verdict's words. And the security reader asked for a
vulnerable-package scan at every stage of every cycle while the scaffolded build (§11.4) already failed on one.

**Rejected.** *A third outcome per criterion, `Not proven`*: it changes the verify document's shape and every reader of
it, for a difference two words carry, and unproven must block as unmet does. *Refusing a verdict with a line slip*:
which file a sentence means is read from prose, a refusal resting on that reading costs a rerun of the largest prompt
the framework sends, and numbering the diff removes the cause; the list is enough for what remains. *A rule for what
`## Open` may hold on a verify*: which criterion an entry bounds is presence, which §7.2 routes to a check; whether the
evidence could settle it stays a reader's question. *Recording an audit result as evidence*: the build already ran it,
and a second file proves what a green build of those settings does. *Telling only the security perspective about the
audit*: the fact is about the build, and the shared block keeps the readers' prefix one.

### D-221 — A concern a harvest already answered, raised again, is recorded as recurring and counted, never asked again

**Governs:** §6.1, §6.5, §15

**Extends D-108 and D-115:** the reconciling reader is also shown the concerns the solution answered in its harvests,
and a finding of the round may restate another finding of the same round. **Extends D-153:** an ignored concern's
count toward the bar includes the cycles whose readers raised it again. **D-27 and D-49 are unchanged**: a blocker is
never set aside, and where a suggestion stands on a document is still not the author's to move.

**Decision.**

- **The reconciler is shown what the solution already answered**, one line each with a key: every concern a harvest
  ignored or watched, each reason a sitting declined suggestions for, each thing a sitting covered suggestions with,
  and every successor waiting. A key is the kind and eight hex digits of the line's text (`ignored:3fa1c2d0`), or
  `successor:<slug>`, so the same answer has the same key on every branch. Declines and covers are shown once per
  answer, not once per suggestion: the concern is what is matched, and the ids are the cycles' own.
- **A suggestion the reconciler names as restating one of them is recurring, not new.** `round collect` leaves it out of
  the round's findings and carries it in the draft; `sdlc round` records it in the cycle's own
  `findings/suggestions.json`, under `recurred`, with the key, the document and the round. It is not one of the cycle's
  suggestions, so the panel, `sdlc suggestions` and the next harvest never ask anybody to answer it. A blocker naming a
  key stays a new blocker.
- **No round writes `harvested.json`.** `sdlc harvest close` folds each closing cycle's `recurred` into the ledger's own
  `recurred` list, each (key, cycle, document, round) once, so folding a cycle twice, recording one draft twice, or a
  merge carrying one entry twice adds nothing, and every read drops a duplicate. A person's own `cycles` and `why` on
  a concern are never touched.
- **An ignored or watched concern counts its distinct cycles: those a person answered it for, and those whose readers
  raised it again**, folded or still in an open cycle. One ignored in two cycles and raised again in a third reaches the
  bar in the sitting that sees it, and is listed with how many of its cycles are a reader raising it again.
- **A finding may restate another of the same round.** One reader raising one gap three times, or two readers the same
  gap, is one finding: the reconciler names the duplicate, and the round keeps one — the blocker, when only one of the
  two blocks. Two blockers citing different rules are two blockers.
- **Unsure is still new** (D-108): a key or an id the reconciler is not sure of leaves the finding where it was.

**Why.** One governed solution's 23 cycles came to 2,869 open suggestions at one harvest. The readers raised about 40
suggestions a cycle each for maintainability, security and operability, and less than 2% of them ever blocked. Much of
it was the same concern in every cycle — an area proposal until a harvest placed one, the dependency audit every
verify, the wording of Met lines that rest on an approved proof — and the reconciler, shown only its own cycle's
suggestions, called each one new. Each then cost a disposition in the cycle and an answer in the harvest, though a
person had already answered it once. One spec's reader raised past F_1800 and one verify raised reduced motion three
times, because the reconciler matched against what stood before the round and never within it. The harvest ledger
already kept every answer a person gave; nothing read it during a round.

Recording the recurrence rather than suppressing it makes the repeat evidence: an ignored concern that keeps coming
back is what the bar of three is for, and until now only a sitting could feed that tally.

**Rejected.** *Telling the readers what was already answered*: they run blind by design (D-108), and a reader shown a
list judges the list. *Writing the recurrence into `harvested.json` from the round*: every cycle branch would write the
one file every other branch writes, and a merge would count one concern twice or lose one; the person asked for a
guardrail against exactly that. *Adding the reader's cycles to the concern's `cycles`*: what a person answered and
what readers kept noticing afterwards would read the same, and a later sitting could not tell which it was weighing.
*Matching the open suggestions of other live cycles too*: it catches the repeats before a first harvest, but it is a
second shared state across branches, and nothing yet shows the repeats it would catch are not the ones a harvest
answers once. *Keying by position in the ledger*: a sitting covering a watched concern removes it, and every key after
it would point at its neighbour.

### D-220 — A successor wanted and not now is held: nothing unattended starts it, and a person starting it lifts the hold

**Governs:** §3.4, §15

**Extends D-125**, whose readiness gains a fifth state, **and D-153**, whose taken-further answer may now be held.

**Decision.** A successor may carry `held: <yyyy-mm-dd>`, the day a person put it on hold. Where it would read
`waiting` or `ready` it reads `held` instead, so no wave and no series takes it, and `sdlc successors`, `sdlc backlog`
and the sitrep list it apart with that day. One that names nothing or waits on an abandoned cycle still reads
`unresolved` or `stuck`, because those need correcting either way. A person starting it with `intent --from
successor:<slug>` is what lifts the hold: it starts once what it waits on has merged, as a ready one does, and the file
goes with the hold on it. In a harvest, `[h]` beside a proposed successor accepts it and drafts it held; only a
successor can be held. A later suggestion raising the same concern is covered by the held successor, as by any other.

**Why.** A person asked, of two proposed successors, to put them on hold: not wanted yet. A harvest had two places for
them and both were wrong. Accepted, a successor comes ready and an unattended series builds it. Declined, the work
became one line of a sitting with nothing to start it from, read as decided against when it was not, and it came back
for an answer every time a reader raised the concern again — the opposite of waiting quietly.

**Rejected.** *A fifth answer to a suggestion, beside the four*: what is held is the work, and the work's place is the
successor file, which keeps its text and is started by name; a hold on the answer would still leave nothing to start.
*Decline worded "not yet"*: what the person met, and the reasons above. *Holding by a key the agent may not write*: a
successor is a planning file a pull request carries and a person reviews, as its `succeeds:` already is; a protected
file for one flag would be an eighth file only a person writes. *A date or a condition that lifts the hold by itself*:
nobody can say when "later" is, and a hold that lapses unseen is the unattended start it exists to prevent. *Holding
a parked cycle or one in flight*: a cycle is abandoned and its piece written as a successor; nothing has asked for more.

### D-219 — What the framework already holds is already recorded, in a harvest of a solution's decisions and rules

**Governs:** §8.1.1, §15

**Decision.** A harvest's *already recorded* answer may name the framework's own entry as well as the solution's: a
global or stack rule, a guidance entry, or a setting the solution has chosen. The decisions harvest proposes only what
the solution chose beyond it — a value the framework left open, or a narrower form of what it says. The completeness
reviewer is asked to name an *already recorded* whose entry does not in fact say it.

**Why.** One decisions harvest of 31 proposals carried nine that restated what the framework already decides — the
pipeline built from its template, an upgrade made as a plain pull request, a profile's stack rule, slicing an intent
with several outcomes. The skill's only *already recorded* answer named a `DEC_` entry, so an agent that found the
framework already settled a choice could only propose it again or invent a reason not to. A restated rule adds no
force, since the framework's binds every cycle, and leaves a second copy that drifts when the framework moves.

**Rejected.** *Proposing it and letting the person decline it*: it spends the person's attention on nine lines whose
answer is always the same. *A separate `## Covered` section, as the suggestions harvest has*: suggestions need one
because each is a reader's line with a concern to tally; a decision item needs only to say where it is settled, which
*already recorded* already does.

### D-218 — A check that reads the repository is seen to fail, and a step's settings stay off the template's command line

**Governs:** §6.6

**Decision.** Two pieces of guidance. A new entry, **repository-checks**, switched on by architecture and fitness
tests: a check that holds a property of the repository takes what it reads and returns each failure, and is run on
altered copies that must fail as well as on the repository. And a line in **pipeline**: a step's settings live where
its tool reads them by itself, so the step stays the template's — on .NET, coverage settings in `testconfig.json`.

**Why.** Six cycles of one governed solution wrote the same shape into their plans unprompted, because a check over a
repository that already holds the property passes whether it works or not: only a copy that must fail shows it can.
The same solution moved its coverage settings off the test command after the template's step and its own diverged,
and a probe found the settings file and the command-line option together refuse the run.

**Rejected.** *A rule that a check be shown to fail.* It forbids a test nobody could tell from a sound one without
running it on a copy, which is what the guidance asks anyway, and a plan that has a better way to show it should not
be blocked. *Shipping a `testconfig.json` in the scaffold*: a solution that needs no coverage settings would carry an
empty file, and the line in the pipeline guidance reaches the one that does when it touches the step.

### D-217 — Work done to find something out states its aim, and a build that misses it is abandoned with its code

**Governs:** §4.2, §15

**Decision.** When a request is to find out whether something can be done, the intent skill suggests a fixed
decision stating the aim the build must reach, and that a build missing it is abandoned with its code. It is marked
inferred like any other reading. Missing the aim is then an abandonment whose reason was agreed up front.

**Why.** D-167 set aside a spike type until a harvest showed it recurring. Two cycles of one governed solution have
now each written the same thing into their fixed decisions by hand, in the person's words: *if we are not able to do
that we can simply throw away the built code along with the intent*. Without it the code that missed is kept for a
later cycle to rework, which is the cost a spike exists to avoid.

**Rejected.** *A spike intent type*, still: both cases were met with a fixed decision and the abandonment that
already exists, so a type adds a field and a branch in every stage for what one line does. Revisit when a harvest
shows a stage treating such a cycle wrongly. *Waiting for a second solution*: the suggestion costs a marked line a
person can strike, and it changes no stage's behaviour.

### D-216 — A failure that comes and goes is fixed in a cycle of its own, and the pipeline's platform decides a pass

**Governs:** §4.5, §10.1

**Decision.** The build process never runs the suite again until a run misses a failure that comes and goes. If the
change caused it, it fixes the cause; if not, it hands back as not finished, naming the test and the runs, and the
fault is fixed in a cycle of its own before this one records evidence again. Where the machine running the build is
not the platform the pipeline tests on, a failure seen only there is not chased unless it reproduces on the
pipeline's, and the code is never changed to suit a platform the pipeline does not run.

**Why.** The implement skill already forbade a sleep or a retry in a test, because a flaky proof gets rerun until
green; it said nothing of rerunning the whole suite, which is the same thing one level up. A governed solution's
person fixed exactly this into an intent: a green run got that way hides a fault that can stop any cycle's evidence.
The same solution found that a cycle chasing failures on a desktop platform its pipeline never ran mostly found
problems only that platform had.

**Rejected.** *A constraint on the verify document.* The evidence records one run and cannot show the runs before
it, so a reader could not tell a rerun green from a first one; the rule has to bind the process that runs the suite.
*Requiring evidence from the pipeline's platform*: a person building on another machine without a factory could
then record no evidence at all, for a difference that matters only when the two disagree.

### D-215 — `doctor` is a skill too, for the one check the command cannot make

**Governs:** §15

**Decision.** A `doctor` skill runs `sdlc doctor`, shows what it prints verbatim, and adds one line: how many of
the plugin's skills the session running it has, against the number the command's `the skills` check expects. It is
single-responsibility and repairs nothing, as the command repairs nothing; where a count differs it names `upgrade`
and runs nothing.

**Why.** The command marks whether a host loaded the skills as *elsewhere*, because a binary cannot ask a host what
it loaded. An agent in the session can see what it was given, so the one check the command hands to somebody else
is answered by the skill without asking the person to run a host command. And a person in a session who thinks
something is broken reaches for a skill, not a shell: `status`, `constraints`, `theme` and `suggestions` already
wrap a command for the same reason.

**Rejected.**

- *Leaving it a command, by the rule that what a file listing can decide the binary owns.* The command still owns
  everything it decides; the skill adds only what the binary cannot see.
- *A skill that fixes what the doctor finds.* Several fixes are a person's alone — a protected file placed, a branch
  policy set — and the rest are steps with their own skills. A doctor that repaired would be a second, partial copy
  of each.

### D-214 — Readers run a few at a time, each run keeps a log, and one reader ending early fails only itself

**Governs:** §2.5, §15.2

**Decision.** Three changes to how the binary runs readers, for a round and a harvest alike:

- **A reader that ends before reading its whole prompt fails alone.** The prompt is piped in; a reader that exits
  early closes the pipe under the copy. That is now that reader's failure, carrying what it said on its way out,
  and the other readers carry on.
- **At most so many at once**, `SDLC_READERS` on the machine, 8 unless set: every reader of a round, never all of a
  harvest. The machine's rather than the solution's, because what can run at once is bounded by the account it runs
  on.
- **A log of every run**, `run.log` beside the prompts: a line when the run starts, when each reader starts and how
  it ended — its time, its answer's size, or its exit and the first line of what it said — and when the run ends,
  appended as it happens. A failed reader's own words go in full to `<reader>.err` beside its answer. With
  `SDLC_TRACE` set, each reader's host also writes its debug log to `<reader>.debug.log`.

The directory is the one the skill already passes, outside the repository, so the log is temporary by construction
and nothing is committed.

**Why.** A governed solution's first harvest started 68 readers at once, with prompts up to 960 KB. Twice the run
stopped with nothing but *The pipe is being closed.* and exit 3: one reader had exited early, the write to it threw,
and the throw took every reader still running with it — their answers left empty — while the reason that reader
gave was never read. Readers keep no session, so nothing else recorded it. A rerun did resume, taking 23 answers to
44, but nobody could say where it had stopped or why without watching the processes from outside.

**Rejected.**

- *Retrying a failed reader automatically.* A run starts only the readers with no answer, so running it again is
  the retry; one that retried by itself would spend tokens on a failure that is not transient and hide a limit
  being hit.
- *A progress document the agent keeps.* The agent cannot see inside the binary's readers, and `sdlc harvest`
  already says which aspects are left; it would be a second record that drifts from the first.
- *The cap in `solution.md`.* A team would share one number across accounts that differ.
- *Keeping each reader's session for the trace.* The host's debug log names an API error and a retry where a
  transcript does not, and it lands beside the prompt rather than in the host's own store.
- *A tracing framework such as OpenTelemetry.* It needs a collector nobody runs; a file beside the prompts needs
  nothing.

### D-213 — The release being moved to makes the move: the upgrade pipeline installs it and hands over to `sdlc upgrade apply`

**Governs:** §3.1, §9, §10.5

**Amends D-201**, whose pipeline ran every step of a move as a script the older release wrote, and which no local
command started.

**Decision.** The upgrade pipeline does three things and no more: settles the release asked for, installs it into the
tool manifest, and runs `dotnet sdlc upgrade apply --push` as it. Everything else a move is lives in the binary, so it
is always the release being moved to that makes it: adoption, `sdlc factory --keep` when there is a factory, what an
upgrade may carry staged and committed on `upgrade/sdlc-<release>`, that commit held to the upgrade check the pull
request will run, and, only when it holds, the branch pushed and the pull request opened with the platform's own
command line. A person may run the same command from the integration branch, where it moves the solution to the
release the machine runs; without `--push` it stops at the commit.

What a release changes that a later one must undo — a pipeline moved, a step a template stopped writing — is one
list the binary carries, each change with the release that made it. Each is read from the files rather than the
version, so a solution any number of releases behind, or moved partly by hand, takes what it still needs and a second
run takes nothing. A test holds every path the list touches to the paths an upgrade may carry.

**Up only.** A release older than the pin is refused, and the way back is reverting the upgrade's pull request, which
restores every file exactly as the older release wrote it.

**Why.** The pipeline was the one part of a move the older release wrote, so its faults outlived their fixes: a
governed solution's 0.51 pipeline could never open its pull request, 0.55.1 fixed the script, and the solution still
ran 0.51's until a person moved it by hand. With the work in the binary, a fix reaches a solution on its next move,
and the commit is checked by the same release, as the same code, that the pull request's check will run.

**Rejected.**

- *A down step for every up step.* It would need every older release's templates to write their files, which D-210
  rejected carrying, and it would be the least run code in the binary; a revert is exact and costs nothing.
- *Keeping the steps in the pipeline and fixing the script.* Every fix would still wait a manual move per solution.
- *The older release fetching and running the newer one itself.* That is the pipeline's job, done in three lines that
  have no reason to change; doing it in the binary would put the hand-over in the code that goes stale.
- *A solution's own code fixed in the same move.* It is a decision the release cannot make, and the upgrade check
  refuses it; whether an upgrade may carry one is a separate question.

### D-212 — A merge leaves out an older release's steps, and adoption merges the Azure DevOps chain check the same way

**Governs:** §9, §10.5

**Revises D-210**, whose merge carried every step the release wrote nothing of the same name for, and **amends
D-203**, whose chain check on Azure DevOps was printed when it lacked a step of the release's.

**Decision.** A merged pipeline leaves out two kinds of step rather than carrying them as the team's: one whose
name a release of the framework once wrote and a later one dropped or renamed, from a list the binary carries and
each such change adds to; and one that reads a parameter, `parameters.x` or `inputs.x`, the release no longer
declares. Each is named in the report as an older release's. A file that carries every step of the release keeps
being left alone only when nothing in it would be left out. An action or a task with no display name is the same
step at any version, so `checkout@v4` is replaced by `@v5` rather than carried beside it. The report also names
each section besides the pool where the release's replaced the file's. `sdlc init` merges the Azure DevOps chain
check the same way, so a version move writes both pipelines rather than printing one, and prints it only when it
cannot be merged, as a file with no steps cannot.

**Why.** D-210's first real move proved its gap: a governed solution's 0.51 to 0.55 factory carried 0.51's *build
the queue*, which read a parameter 0.55 had replaced, so the merged pipeline could not run, and the report's line
asking a person to check was the only thing between it and the factory. The same move printed the chain check's
new steps and left two of the solution's own tests failing until a person merged them by hand, which is the work
D-210 had just taken off the factory's file. With both, the move's two pipelines came out identical to the copies
a person had made by hand, comments aside.

**Rejected.**

- *Shipping every older release's template* (as D-210 rejected): the names alone tell an older release's step from
  the team's, at a few lines rather than every template ever written.
- *Leaving the parameter guard out and trusting the list.* A list is kept by people and misses one in time; a step
  reading a parameter nothing declares fails whoever wrote it, so dropping it loses nothing that ran.
- *Keeping the chain check printed.* It is the file every pull request runs, so a person merging it by hand at
  every release is the step most likely to be skipped, and the upgrade check refuses the move until it is done.

### D-211 — Taking an intent to plan is a *go*: the readings still marked are adopted, and named in the hand-back

**Governs:** §3.1, §6.4

**Revises D-200**, whose `to-plan` stopped a cycle on an intent that still carried a mark.

**Decision.** A person who starts `to-plan` on a cycle whose intent still marks a line `(inferred)` has said *go*.
The playbook runs `steer` with that answer, which drops each mark and changes nothing else, then runs the loop on the
intent as it would on any edited one. Its hand-back names every line it adopted, word for word, under *Adopted as
written, because you took it to plan*, and a person who reads one as wrong says so and `steer` carries it down. The
schema still refuses a mark, the chain still refuses one at the pull request, and an unattended run still leaves the
marks for its report: only who answers changes.

**Why.** The `intent` skill prints the file in full and asks about each mark in one turn; starting the next stage is
the person moving past that turn. One solution's version move showed the cost: a one-line test fix's intent carried
five marks, the person took it to plan, and the playbook stopped to ask them to type *go* to the same five lines they
had just been shown. A stop that only asks for the word the person already acted on is ceremony, and the cheapest
answer to it is to treat the action as the word.

**Rejected.**

- *Dropping the marks for a bug fix alone.* Every type's marks are shown the same way and answered the same way; a
  rule by type would ask the person to know which intents stop and which do not.
- *Keeping the stop and shortening its question.* It is still a turn spent on an answer already given.
- *Adopting the marks silently.* D-200's reason holds: a reading built on the record anchors hard, so every one the
  person did not answer line by line is put in front of them again where they will read it, the hand-back.

### D-210 — `sdlc factory --keep` merges the release's steps with the team's own, rather than rewriting

**Governs:** §9, §10.5

**Extends D-201**, whose `--keep` left a file alone only when it already carried every step the release writes.

**Decision.** With `--keep`, a factory pipeline that does not carry this release's steps is merged rather than
rewritten: written as the release writes it, with the team's pool put back in place of the release's, and every
step the release writes nothing of the same name for carried in after the release's step it followed. A step is the
release's when the release writes one with the same display name, or the same first line when it has none, in the
same step list, so an older release's version of it is replaced; two steps sharing a name match in order. The merge
must pass the upgrade check's own measure with the old file as its base, or the file is rewritten as before and the
pool named. The report begins *Merged*, names the pool and each step carried, and the upgrade pipeline's pull
request asks a person to check that none is an older release's step this one dropped.

**Why.** Most releases that touch the factory pipeline change one of its steps, so a file that carries every step
of the new release was rare and `--keep` rarely kept. A governed solution's 0.51 to 0.55 move rewrote the file and
dropped its own pool and two steps of its own, restored by hand from a committed copy. What the team added is
visible in the file; only what the release dropped cannot be told from it.

**Rejected.**

- *Keeping every section the team changed, not only the pool.* A release changes the timeout, the parameters and
  the triggers too; nothing in the file says whose a changed value is. The pool is the one section no release
  changes (D-201).
- *Matching steps by their text.* Every release that edits a script would carry its older version beside the new
  one.
- *Shipping the older releases' templates to tell their steps from the team's.* It would identify a dropped step,
  at the cost of the binary carrying every template it ever wrote; a step named in the report and checked once is
  cheaper.

### D-209 — A harvest answer may be *covered*, and every harvest step hands back its answers by theme with each id's text

**Governs:** §3.4, §15, §15.2

**Revises D-153**, whose three answers become four, and **extends D-194**: a covered concern leaves the tallies D-194
gave a reason to.

**Decision.**

- **A fourth answer, covered.** A suggestion that a rule in force, a standing decision, a successor or a file in
  the solution already handles is written under `## Covered` as `- <cycle>/<id>: <what covers it> — <how>`. `sdlc
  harvest record` checks every covered line before it records anything — the rule or decision exists in force, the
  successor exists, the path exists — and refuses the sitting when one names nothing real. A covered line may carry
  `Concern:` naming an ignored or watched concern, worded as the tally has it; that concern leaves the ignored and
  watch tallies, so it stops counting toward the bar. A concern at the bar may now be covered as well as taken
  further or declined. Covered answers are kept in the sitting, as declines are.
- **Themes.** Under `## Declined`, `## Covered` and `## Ignored` a sitting groups its lines under `### <theme>`
  headings of its own choosing. A theme changes nothing recorded.
- **One readable hand-back.** `sdlc harvest summary <proposal file>` prints what the file asks of a person: the
  proposals to mark, each answer counted by theme, and every rule, decision and successor the file names with its
  text, resolved from the constraints in force, `decisions.md` and `.sdlc/successors/`. Every harvest skill hands
  back through it, with at most two sentences of its own. `sdlc harvest --history` names its ids with their text
  too. The files the binary records keep the bare id, which is what it matches on.

**Why.** One suggestions sitting of a governed solution recorded 1,738 answers — 1,019 declined and 719 ignored —
and the person it was handed to could not read it: a line per decline, and the ignored answers never shown at all.
Most of the declines were concerns at the bar that a rule or a decision already handled; declining them was the
only answer left once ignoring was closed, and it was false, because nobody had decided against them. And a
hand-back that names `LOC_03` asks the person to look up what it says before they can agree. The counts and the
texts are the binary's so a group cannot claim more than it holds and nobody retypes a rule; the grouping is the
agent's, because whether two suggestions are the same worry is language.

**Rejected.**

- *Declining what is already covered.* A decline is somebody deciding against a thing, and is asked again; a
  decline that means *this is handled* misleads the next sitting and the decisions harvest that reads declines.
- *Counting the themes in the skill.* An agent's count is a claim; a group could hold more or fewer than it says,
  and a person approving a sitting by its counts would be approving a summary nobody checked.
- *A covered answer taken on trust.* A covered line naming a rule that was superseded, or a file that never
  existed, would close a concern with nothing behind it — the decline-as-ignore problem again, one word over.
- *Ids alone in the hand-back, the text a lookup away.* The person is asked to agree with what a rule says; making
  them fetch it is how a sitting gets approved unread.

### D-208 — A series is abandoned in one step, and its folder goes with its last cycle

**Governs:** §5.3, §16, §16.1

**Extends D-190**, whose completed cycles now include every cycle of a rejected series, **and D-192**, whose close
removes a series' folder.

**Decision.** `.sdlc/series/<id>/abandoned.md`, beside the series' record and written by a person — `sdlc draft
abandon --series <id>` prints it — abandons every cycle that exists only in the series, with one reason, and each
reads as abandoned by the series. It is the same protected file as a cycle's, so the hook already denies an agent
writing it. A series whose pull request closed without merging leaves its cycles on `series/<id>`: a harvest gathers
the series' folder and each of its cycles' folders from that branch, as it gathers an abandoned cycle's from its own,
so what was rejected can still be learned from. `sdlc harvest close` removes `.sdlc/series/<id>/` on the same
branch as the last of the cycles it abandoned.

- **Only what exists only in the series.** An approved cycle already on the integration branch stays as it stands,
  to be built again: the series took it, but a person approved it before the series and rejecting the series is
  not rejecting that plan. So a cycle is covered when the record lists it, it was opened no earlier than the series
  started, and — wherever git is asked — its folder is not on the integration branch. A harvest gathers only the
  cycles covered, never restoring the series' copy of one over the integration branch's, and `sdlc draft abandon
  --series` lists only those, naming the rest. A working copy without git reads the opening time alone: a cycle
  opened before the series started came from the integration branch.
- **Membership by successor is exact.** A successor item matches a cycle through its intent's `lead:` only while
  the record names no cycle for it, and only a cycle opened once that item's wave was taken: an older start of the
  same successor is not the one the series ran.

**Why.** A cycle whose verification passed and whose pull request never merged is never completed (D-190). A person
rejects a series as one decision, at its one pull request; without a series-wide abandonment every cycle in it
would sit unharvestable until somebody abandoned each by hand, which in practice nobody does, and the reason the
series was rejected — the most useful thing a harvest could read — would be written once or not at all.

**Rejected.**

- *Abandoning each cycle by hand.* A person's one decision written out a dozen times, each a chance to give up
  part way and leave the rest stuck.
- *The binary copying the person's abandonment into each cycle.* No tool writes a person's file (§5.3); a copy the
  binary made would be a protected file an agent's command produced.
- *Keeping a series' folder after its cycles close.* Its record says which cycles ran; with them closed it says
  nothing anybody reads.
- *Abandoning every cycle the record lists.* An approved cycle the series took from the integration branch would be
  stopped for good by a rejection aimed at the series, and a harvest restoring the series' copy of it over the
  integration branch's would overwrite the plan a person approved with work nobody accepted.

### D-207 — A run ends in one report, rendered by the binary at its own level, and it is the pull request's body

**Governs:** §10.3, §10.6, §16

**Builds on D-181**, whose cycle report a run's report holds per cycle.

**Decision.** `sdlc report --run`, on a run's branch, renders the one report a wave or a series ends on, never one
per cycle: a section per wave of a series with the waves forecast beside what ran, a short entry per cycle — its
outcome, its deviations, its choices, what was changed at a person's request and its concerns — what stopped and
which successors and parked cycles it held back, every intent line a series left marked `(inferred)` as confirmed
by nobody, and every rule, decision and successor it names with its text. The agent writes only a brief summary in
plain words above it — what was built and how it was reasoned — and may not restate or drop a deviation. It is the
pull request's body; a copy goes to the git-ignored `.sdlc/reports/`. A wave never prints cycle reports, and a
series never prints wave or cycle reports. A cycle's report is unchanged.

**Why.** A run of eight cycles with eight reports is a pull request nobody reads to the end, and the report is what
a person accepts by merging (D-181). The facts stay the binary's for D-181's reason — an agent's summary is where a
deviation quietly goes missing — and a series that asked nobody owes the reviewer the list of what it assumed.

**Rejected.**

- *A git-ignored file alone.* A reviewer on the platform never sees it, and the worktree it was written in goes
  away; the pull request is where the reviewer reads.
- *An agent-written report.* D-181: the binary renders deviations so none goes missing.
- *A report per level, nested.* A series report holding wave reports holding cycle reports repeats each fact two
  or three times, and the person reads the same deviation as many.

### D-206 — A predecessor is ready once it reaches the branch the work builds onto, and a run is verified as a whole

**Governs:** §3.4, §4.5, §10.3, §10.6, §13, §15.2, §16

**Amends D-125 and D-145**, whose readiness was a merge into the integration branch.

**Decision.**

- **Readiness against a branch.** A successor or a parked cycle is ready once what it waits on has its passing
  verify committed to the branch the work builds onto: the integration branch for a cycle or a wave, `series/<id>`
  for a series. `--onto <branch>` on `backlog`, `cycles --queued`, `unpark`, `lead show` and `successor start`
  judges against it; on a run's branch the binary takes it without being told. The waves are derived from
  `succeeds:` and `parked.md`, never written into a successor.
- **Evidence from the cycle before.** On a run's branch a cycle's evidence is measured from the previous cycle's
  recorded head on the same branch, not from the integration branch. **A cycle recorded again keeps its base** while
  that base is still behind what is checked out, and a cycle built after it is never taken as its base: remediating
  an earlier cycle of a run lands on top of the later ones, and measuring from their head would erase the earlier
  cycle's own change from its evidence.
- **A merge of the integration branch is not a cycle's change.** When the run merged the integration branch after a
  cycle's base, the cycle is measured from its base with that merge taken in — `git merge-tree --write-tree` of the
  base and where the branch now leaves the integration branch, which needs git 2.38 — and its evidence records both
  commits, `base.sha` and `merged.sha`, so every reader rebuilds the same patch, changed files and changed-line
  coverage. A merge that clashes with the work before it is refused: the cycle's change cannot be told apart from it.
- **The run is checked as a whole.** The pull-request check for `wave/<id>` or `series/<id>` runs the full chain for
  every cycle whose folder the pull request changes, with everything it changes, and then requires every test named
  in every built cycle's plan to have passed in the run's last recorded run. A pull request from a run's branch that
  changes no cycle's folder is refused. **Every change outside `.sdlc/` belongs to a verified cycle**: each path the
  pull request changes there is in some built cycle's recorded change, and nothing there changed after the last
  cycle's head but what a merge of the integration branch brought. A cycle committed and never recorded, or an
  abandoned one whose code stayed, is refused, naming the files; so is code in a run that built no cycle.
- **`(inferred)` marks** stay legal only in an intent a series' record lists, because a series asks nobody and its
  report lists each one.

**Why.** Inside a run nothing merges until the end, so readiness against the integration branch would make a
series one wave long. Measuring from the merge-base would credit or blame each cycle for every earlier cycle's
change, and its coverage and diff would be the run's rather than its own. And each cycle is verified once, before
the next is built on it: a later cycle can break an earlier one's criteria and nothing would read the earlier one
again.

**Rejected.**

- *Measuring every cycle from the merge-base.* Earlier cycles' code counted as later ones', in the diff the verify
  reads and the coverage it judges.
- *The pipeline's test step alone.* It runs the suite, but does not know which tests were a criterion's proof;
  a test a later cycle deleted or renamed would pass it silently.
- *Checking only the cycle the branch names.* A run's branch names no cycle, and checking the first would wave the
  rest through on its result.
- *Trusting each cycle's own chain to cover the code.* A cycle carrying only its paperwork is read from its own
  folder, so code nobody recorded passed every cycle's chain and the named-test check alike.
- *Recording the merged tree's id as the base.* A tree nothing references is never pushed and is pruned in time; two
  commits rebuild the same tree on any clone.
- *Wave numbers stored in each successor.* Stale the moment one is added or declined, and planning may park a
  cycle a wave later; the printout is a forecast, and the series report shows it beside what ran.

### D-205 — Three sizes of run: a cycle, a wave and a series, one playbook each, each ending in one pull request

**Governs:** §3, §3.3, §3.4, §10.1, §10.5, §10.6, §15, §15.2, §16

**Amends D-143**: the factory now runs a series branch, which D-143 rejected. **Amends D-144**: a series is one
worktree for every wave it runs. **Amends D-147**: `next` is renamed `wave`, and a wave now builds into one pull
request. **Leaves D-84's refusal to merge, D-137 and D-181 standing.**

**Decision.**

- **One skill per size, each a playbook** (D-186). A cycle is `/sdlc:build`. A wave is `/sdlc:wave`, renamed from
  `next` with no alias: every item ready now, planned in one sandbox, then built one after another on `wave/<id>`
  into one pull request; under `approval: required` it stops at the approvals first. A series is `/sdlc:series`:
  wave after wave into `series/<id>`, in one worktree, asking nobody, ending in one pull request.
- **A series follows the approval setting.** Under `approval: none` it suggests each successor's intent and keeps
  it without asking, plans every cycle with its full loop, and builds. Under `approval: required` it plans nothing
  and builds only approved cycles, in wave order, stopping where an unapproved one comes next; an approved cycle that
  was parked is taken back with `sdlc unpark <id> --onto series/<id>` once what it waits on is ready on the series
  branch, and its spec and plan are read again, as every unparked plan is (D-145): read unchanged, its approval
  stands and it is built; changed, it has lost its approval and stops until a person approves it again.
- **It stops at the number of waves a person set, or an empty backlog**, whichever comes first; `sdlc series start`
  refuses fewer than one. **A blocked verification stops only that cycle and the cycles that depend on it**; its
  siblings carry on and the report says what stopped.
- **Its record is the binary's.** `.sdlc/series/<id>/series.json` holds the wave limit, the approval setting, and
  what each wave took; `sdlc series start` and `sdlc series wave` write it, and the hook denies an agent writing it.
  Membership in a series lives there, never in a cycle's documents.
- **The factory runs only series.** Its pipeline's `cycle` input is replaced by `waves`; it runs `sdlc series start`
  and then `sdlc series run`, which starts the series' process the way `sdlc build` starts a build's — headless, its
  tools named, never with permission checks off (D-183, D-202).
- **Each cycle keeps its own folder, rounds, verification and commits.** A run is a grouping, never a merged record,
  which is what keeps it harvestable.

**Why.** A person who sliced a piece of work wanted it carried to completion without stopping at every wave, and a
pull request per cycle had become most of the review load for work a person would accept or reject as one piece.
D-143 rejected a series branch for two reasons, and under `approval: none` neither holds as stated: nobody reads a
plan before code there anyway (D-137), so planning ahead removes no guarantee the person relied on; and the stacked
unread code is accepted with the series as the unit of acceptance — one pull request, one decision, its report
naming what depends on what so the cost of rejecting part of it can be seen. Under `approval: required` the plan is
still read before code, so a series there builds only what was approved. A run nobody bounded is spend nobody
chose, which is why the number of waves is the person's.

**Rejected.**

- *One `next` skill with modes.* A series asks nobody and is what the factory runs; a wave stops to ask. One skill
  whose rules move with a flag is harder to read, and harder to refuse safely, than two.
- *Merging green pull requests automatically, so a series could cross real merges.* It overturns the pull request
  as the place a person accepts (D-181).
- *Stacking waves under `approval: required`.* A plan built before a person read it breaks the guarantee the
  setting exists for.
- *Wave numbers written into successor documents.* Stale once one is added or declined (D-206).
- *A `series:` key in each intent.* It changes the shape of a planning document the rounds hash, for a fact about
  the run rather than the intent.
- *The series' process with permission checks off, as the factory's build once ran.* A headless process is the one
  with nobody to notice; its tools are named, and a refusal is final (D-183).
- *An alias for `next`.* Two names for one skill is what D-187 removed for building; the changelog names the
  rename once.

### D-204 — A harvest keeps what it found about the framework, and prints what of it may leave the solution

**Governs:** §3.4, §15, §15.2

**Extends D-173**, whose framework gaps reached `## For the framework` and stopped there.

**Decision.** A harvest sitting has two outputs. Each note under `## For the framework` is one `### <surface> —
<statement>` heading — the surface a framework rule's id, `evidence`, or a kind and a name such as
`perspective:security` or `stage:verify` — with a `Kind:` of `cost`, `missing` or `defect`, optional `Cycles:` and
`Measure:` lines, and its evidence beneath on `>` lines. The statement is worded for somebody who has never seen the
solution. `sdlc harvest record` keeps each note in `.sdlc/framework-harvest.json`, written only by the binary and
denied to agents as the ledger is, with the releases its cycles' rounds recorded, and refuses the whole sitting when
a note has no surface or no kind. `sdlc harvest close` keeps three more things per closed cycle in the ledger: the
releases its rounds recorded, what each reader raised on each document — raised, ever blocking, cited, withdrawn —
and each document's weighted tokens. `sdlc harvest framework` prints what of both may leave the solution, and
`--out` writes it as JSON: the notes without their evidence, and the closed cycles' numbers without their ids, files,
commits, areas or the solution's own rules. It sends nothing. `harvest-constraints` gains the `missing` kind, for a
rule nothing about this solution shapes: proposed locally if the person wants it now, and noted for the framework
too. The report prints the release each cycle ran on.

**Why.** Reviewing one governed solution's first constraints sitting found its framework notes heading for nowhere:
the proposal file is in `.sdlc/reports/`, which git ignores; `harvest record` kept Watch, Ignored and Declined but not
`## For the framework`; and close deletes the cycles the evidence came from. Of its five accepted rules, three would
read the same in any solution — a check that cannot fail, a test pinned to wording nobody fixed — and the skill's
only framework answer was a rule's cost, so they became local rules. Its cycles ran on six releases and the oldest
recorded none, so a note about a loop since redesigned could not be told from one still live. And what a reader
raised and what a round cost lived only in the folders close deletes.

**Rejected.**

- *The notes in `harvested.json`.* It carries merge commits, file paths and the solution's own wording. What may be
  handed over has to be a thing a person can read whole and agree to, and a different audience on a different
  lifecycle is a different file.
- *Sending it.* An endpoint means accounts, abuse, storage and a privacy statement, for one adopting solution.
  Deferred until a second team adopts; the export's shape needs no change for it, because the release that wrote it
  says how to read it, so it carries no format version (D-160).
- *A free-text surface.* Notes from several solutions are read together by what they are about; a surface no reading
  can group is a note nobody aggregates.
- *Checking that a statement names nothing of the solution's.* No list of a solution's names exists to check against.
  The skill says how to word it, and the person reads every line before anything leaves.
- *A harvest of the framework run from this repository.* The framework does not run cycles on itself (D-42), and
  what it would read are solution files it cannot see. It reads the exports solutions hand over, with a tool that
  is not shipped.

### D-203 — The framework's Azure DevOps pipelines live in `.azuredevops/`, named as on GitHub

**Governs:** §9

**Amends D-40**, whose Azure DevOps row rested on `azure-pipelines.yml` being the path that platform looks for.

**Decision.** On Azure DevOps adoption writes the chain check to `.azuredevops/sdlc-verify.yml`, the upgrade
pipeline to `.azuredevops/sdlc-upgrade.yml`, and `sdlc factory` the factory's to `.azuredevops/sdlc-factory.yml`:
the names they have on GitHub, in the one folder Azure DevOps already reads for a repository. Nothing is a setting.

- **The chain check is written once and kept while it carries the release's steps**, judged as the upgrade check
  judges a pipeline: every step the release writes, in order, with the team's own beside them. One missing a step
  is printed for a person to bring up to date, as before, because a rewrite would drop the team's steps.
- **What an older release wrote at the root moves, unchanged**, the first time adoption or `sdlc factory` runs:
  `azure-pipelines.factory.yml` and `azure-pipelines.upgrade.yml` always, being framework-named, and
  `azure-pipelines.yml` only when adoption wrote it, which it tells by the note every release's template opens with
  and the chain step. A team's own CI there stays. The report names each move and says to point its pipeline in
  Azure DevOps at the new path; until then that pipeline fails to start.
- **The upgrade check accepts the move**: a root file deleted, its copy at the new path, and that copy judged
  against the base's root copy. A team's own `azure-pipelines.yml` deleted is refused.
- **`sdlc doctor` names a framework pipeline still at the root**, because an older release's upgrade pipeline
  commits only the paths it knew: a release taken through it leaves them there, and `sdlc init` run by hand moves
  them.

**Why.** Three framework files at the root of every Azure DevOps solution, beside the team's own. And the premise
D-40 printed the chain check on was wrong: an Azure DevOps pipeline runs from whatever path its definition names,
and `azure-pipelines.yml` is only the name it suggests. So a solution that already had CI got the chain check
printed rather than written, and was not governed until a person merged it into their own file by hand.

**Rejected.**

- *A setting naming the folder, defaulting to the root.* Every reader of the paths would resolve it first — adoption,
  the upgrade check, doctor, the upgrade checklist, the guidance — for a choice no solution needs. What was wanted
  was the files out of the root.
- *Keeping both places supported for a while.* The move breaks each pipeline definition until it is pointed at the
  new path, once, and the report says which. Two places for each file would be read by every reader for as long as
  any solution had not moved.
- *`.pipelines/` or `eng/pipelines/`.* Habits of some repositories, not the platform's; `.azuredevops/` pairs with
  `.github/`.
- *Rewriting the chain check on every run, as on GitHub.* On Azure DevOps a team's own steps already live in it, and
  an upgrade run unattended would drop them with the check passing.

### D-202 — The build's own process is allowed the skills its playbook runs, and the commands `build_tools` names

**Governs:** §8.3, §10.1

**Amends D-183 and D-187**, whose list of the build process's tools left out the skills its playbook runs.

**Decision.** `sdlc build` starts its process allowed three sets of tools, and nothing more.

1. **The skills the build playbook reaches**, itself or through `remediate`: `implement`, `verify`, `remediate`,
   `pr` and `resolve-conflict`. The suite holds that list to the skills table, transitively, so a skill a playbook
   starts running cannot be left off it.
2. **What every build needs**: `sdlc`, `git`, `dotnet`, `gh`, `az`, and the file tools.
3. **Each command `build_tools` names**, a key in `solution.md` holding bare command names: `build_tools: pwsh,
   docker`. Each is allowed as `Bash(<name> *)`, so a name with a space, a wildcard or a path is refused when the
   document is read, and a document that cannot be read starts no build.

The build playbook says what a headless process needs said: one plain command per shell call, no variable or brace
expansion, files through the file tools, and bash rather than PowerShell on Windows. A command a solution's own build
needs that is not on the list stops the cycle as not finished, naming the command.

**Why.** The list was written for the steps a build took before it was a playbook (D-183). When the playbook began
running other skills (D-187), the list was not moved with it, and the test held the arguments to the list rather
than the list to the playbook. One governed solution's build was refused `implement` twice and ended without a
report. It went through only once a person allowed the skills, PowerShell and Docker in their user-level settings,
which then applied to every project on the machine. The solution's evidence ran its suite in a Linux container,
through a script: a command the framework could not have known to allow. A rule in the checkout's own personal
settings never reached the build either, because the build works in a fresh worktree.

**Rejected.**

- *Starting the process with its permission checks off.* D-183 rejected it for the build, and nothing here changes
  why: a headless agent with every tool allowed is the one place nothing would stop a write to a protected file
  but the hook.
- *The solution's committed host settings as the place for extra tools.* That works on one host only, and every
  skill behaves the same on every host.
- *Running the solution's suite in the factory image from `sdlc evidence`.* That would remove the reason one
  solution wrote its own evidence script, but it makes the binary own a container runtime on a person's machine,
  for one solution's need. If a second solution writes the same script, that is the evidence for it.
- *Adoption writing an allow rule for `sdlc` into the host's shared settings.* D-40 has adoption own its hook
  entries in that file and nothing else. A person who wants their own session to run `sdlc build` without asking
  allows it in their own settings; the refusals guide says how.
- *Retrying the PowerShell tool.* In a headless process on Windows, a PowerShell call the list does not name fails
  its permission check with *the command line is too long*. That fault is the host's, and bash does the same work.

### D-201 — A solution takes a release by a run of its upgrade pipeline; a machine by the `upgrade` skill

**Governs:** §6.6, §9

**Amends D-170**, which rejected running the steps, and leaves D-131 as it is: a cycle keeps the release its branch
pins.

**Decision.** Three parts, one per thing that moves.

1. **The repository moves by a pipeline a person starts.** Adoption writes an upgrade pipeline on GitHub and Azure
   DevOps, framework-named and rewritten like the pull-request check. A run takes a release — the one named, or the
   newest on nuget.org — moves the pin, runs adoption and `sdlc factory --keep` as that release, stages only the paths an
   upgrade may carry, and opens the pull request into the integration branch, which the check reads as an upgrade
   (D-133). It is commands only, with no agent, and **never on a schedule**: a release is taken on purpose. No local
   command starts it. `sdlc upgrade` names it when the solution has one, and prints the steps by hand when not.
2. **This machine moves by the `upgrade` skill**: the global binary and the installed plugin, to one release, checked
   to agree. A skill rather than a command because a running binary cannot replace itself on Windows, and the plugin
   is installed by the host's own commands. It changes no repository.
3. **An agent needs no rebuild for a release.** Every run the generated pipelines start restores the release its
   branch pins, so the `sdlc` in an agent's image is a cache. What lives in the image is the solution's to move, and
   the **agent-image** guidance says how: the definition in the repository, a pipeline job for an agent it can
   reach, and for an agent that runs the jobs, a request file a watcher on the host acts on, a status file a later
   job checks, and a log per day that keeps two days.

**No credential is written into a repository.** The upgrade pipeline's token comes from the platform's secret store
— a GitHub App's, on GitHub, because a pull request opened with `GITHUB_TOKEN` starts no workflow.

**The agent is named on the platform, never in the file** (0.51). On Azure DevOps the job's pool is the pipeline
variable `SDLC_AGENT_POOL`, resolved when the run is queued, beside a `vmImage` that only a Microsoft-hosted pool
reads; on GitHub, `runs-on` takes the repository variable `SDLC_RUNNER`, or a GitHub-hosted runner when it is unset.
Azure DevOps has no fallback: a template expression, the one form that could default, cannot see a variable set on
the pipeline, so an unset variable fails the run by naming it. One governed solution's organization had no
Microsoft-hosted parallel job, so the pipeline as first written could not run there at all.

**Why.** Every move to a new release rediscovered the procedure. One governed solution's moves touched the pin,
adoption, the global tool, the plugin, two agent images and a machine reached over ssh, and the order that mattered —
the agent's image never ahead of the merged pin — lived in nobody's repository. D-170 printed the steps; a person
still ran six of them by hand, in a session that had to learn them again. The steps that touch the repository are all
the binary's, so a pipeline can run them and leave only the review to a person. The steps on the agent were never
needed for a release at all once the package was on nuget.org.

**Rejected.**

- *A schedule that opens the upgrade's pull request when a release appears.* Taking a release is a decision, as
  starting the factory is (D-143); a pull request nobody asked for is one to close.
- *A watcher on the agent that polls for the newest release.* It moves the agent out of step with the repository,
  which is the failure the order above existed to prevent.
- *Moving open cycles with the pin.* A cycle's plan was approved under its release's rules, its worktree may hold
  work nobody pushed, and a pipeline can only reach pushed branches. Whoever works a cycle moves it, or leaves it.
- *Dependabot or Renovate for the pin.* Either moves the manifest without running adoption, so the upgrade check
  refuses the pull request it opens.
- *One skill for the machine, the solution and the agents.* Three jobs with three places they run; a skill that did
  them all would be the playbook-and-stage mix D-186 split.
- *A template for the agent's rebuild now.* One solution's agent is the evidence; the guidance comes first, and a
  template once a second solution's agent says what is common.
- *Rewriting the factory's pipeline on every run* (0.50.0). The upgrade check lets a team's own steps through, but
  does not require them, so a run that dropped a team's own pool, its feed sign-in and its own steps opened a pull
  request the check passed and that broke the factory once merged. A governed solution's factory carried all three.
  `--keep` asks the check's own question of the file as its own base and rewrites only when it fails.
- *The pool typed into the file* (0.50). The check compares the file exactly and every run rewrites it, so the
  edit is refused at the pull request and lost on the next run.
- *The pool as a key in `solution.md`.* It works, but puts a team's infrastructure in a governed file and a step at
  adoption; the platform already holds the pool, its permissions and its agents.
- *A queue-time parameter, or a variable group.* A parameter is typed on every run, by hand, into a pipeline that
  opens pull requests; a group has to be named in the file, and a template cannot know a team's group.

### D-200 — An intent is suggested from the record and confirmed line by line; the interview is on request

**Governs:** §3.1, §6.4

**Decision.** Four parts.

1. **The default suggests.** `intent` reads the decisions, the constraints, `solution.md`, the declared stack, the
   code the request touches, the theme where it touches a page, and the other cycles open in the sandbox — not
   the history of completed ones — and writes `intent.md` at once. It is a living document: edited as the person
   answers, never started again, shown in full once and as changes after.
2. **Every guess is marked.** A line that is the agent's reading rather than the person's words or the record's
   ends `(inferred)`. A premise inside a lead — a cost, a harm, a cause, who is affected — is inferred unless this
   person said it. The mark comes off when the person confirms or corrects the line, or says *go*, which adopts every
   reading left as written; one answered *not sure* is recorded as unconfirmed, never as what they want. Fixed decisions are never suggested.
3. **One turn of questions, and only those that change the work.** Each mark, a departure from a recorded
   decision, a bounding word, and the perspectives — asked only when nothing on disk answers it and different
   plausible answers would change the outcomes or the scope.
4. **The interview is on request.** `--interview` runs D-95's interview; a new solution always gets it; and the
   skill offers it, rather than a thin draft, when the request is too thin to read a direction from.

**The schema refuses an intent that still carries a mark.** Whether a line was inferred is a judgement; that a
mark is still there is not, so it is a shape problem on the panel, `to-plan` stops that cycle, and the chain
refuses it at the pull request.

**Why.** One solution's recent interviews: the questions that earned their place each checked something specific
— a successor's premise that its data subscription was paid per call when it was flat-rate, a departure from a
recorded hosting decision, how changes land on the trunk. The type tables mostly drew answers that changed
nothing — *promotion is extra work*, *nothing else I know of*, *more preference than something not working*,
*only me, as developer*, *today there is no issue* — because they were asked in full where the lead or the record
already answered them. A session before the wave had asked eight questions and the interview began again. Six
recent intents took one or two reader rounds, so a shorter conversation is not an unchecked one. And the record
says much of where a person is heading: a suggestion built on it is worth more than a blank question.

**Rejected.**

- *Keeping the full interview as the default.* The evidence above: ceremony whose answers changed nothing, spent
  on the one person whose attention the framework most needs.
- *A suggestion with no marks.* A suggestion built on the record is more convincing than a question, so it
  anchors harder; a premise carried inside one reaches the spec as fact. This is the risk D-95 refused drafting
  for, and the marks are what answer it.
- *The marks only in chat.* The file would look settled before it was, and nothing mechanical could tell.
- *Keeping the draft in chat until confirmed.* A file the person can open, that survives a lost session, and that
  is edited rather than regenerated is worth more than the cleanliness of writing once.
- *Reading completed cycles for direction.* What they settled that still binds is in the decisions and the
  constraints; an old intent's reasoning is mostly stale.
- *`--interrogate` as the flag.* A person is interviewed; an artifact is interrogated. The word is the
  `interrogate` skill's and the readers' loop that `to-plan` runs on this same intent.
### D-198 — A trunk is a setting: the integration branch may be the default branch

**Governs:** §13

**Extends D-136**, whose default is two branches, **and D-195**, whose pipeline entry gains how a build reaches dev
and prod.

**Decision.** A solution whose `integration_branch` is the repository's default branch is a trunk, and is supported
as it stands. `sdlc branch-policy` asks the platform which branch is the default, the way `sdlc doctor` already does,
and on a trunk prints the integration branch's policy alone -- squash, the pipeline required -- with no promotion,
since every pull request into it is judged by the chain. When the platform cannot be asked it prints both policies
and says which a trunk skips. Nothing else changes: `init` does not create a branch that exists, `sdlc promotion`
never calls a pull request into the integration branch a promotion, and `doctor` already reads one branch. The
`pipeline` guidance says how a delivering branch reaches dev and prod: one pipeline of build, dev and prod stages,
prod behind an approval, the newest build replacing the one waiting, the approval's timeout left to the platform,
and reject kept for a build that must never ship, so a build nobody promoted ends cancelled or skipped, never red.

**Why.** The person moved this repository to a trunk (D-197) and wanted the same open to a governed solution as a
configuration rather than a habit. Read against the code, the setting already worked everywhere but one place:
`branch-policy` printed a squash-only and a merge-only policy for the same branch, which on GitHub leaves no merge
method at all. The delivery shape was the person's: a build that does not reach prod should not read as a failure.

**Rejected.** *A `trunk:` key in the solution document*: whether the integration branch is the default is a fact the
platform holds, and a second key could disagree with it. *Recognising a trunk by the name `main` or `master`*: the
default branch can be called anything, and doctor already asks. *An approval timeout in the guidance*: neither
platform can switch it off -- Azure DevOps defaults to 30 days, GitHub fails a job after 30 -- and a number the team
did not choose is one more thing to keep current. *Two pipelines as the default*: a second pipeline and picking the
build by hand, worth it only where somebody else owns prod, which the guidance names as the alternative.

### D-197 — This repository releases from main: every merge that ships is a numbered build a person approves or rejects

**Governs:** nothing in §1–18: it is how this repository builds, numbers and publishes its own releases, stated in
`AGENTS.md` under Releasing.

**Revises D-131 and D-135** where they say how the binary is published, **D-140** where it says which number a
person moves, **and D-136 for this repository only**: a governed solution's default policy, its integration branch
and `sdlc promotion` are unchanged.

**Decision.**

- **Trunk.** Feature branches are squashed into `main` by pull request. There is no `development`, no promotion
  and no preview.
- **Two workflows.** `ci.yml` builds and tests every pull request and every push to main, and holds no right to
  publish. `cd.yml` starts when `ci.yml` finishes green on a push to main that changes what ships, waits for a
  reviewer on the `nuget` environment, and, approved, pushes the package `ci.yml` tested and tags the commit.
  Rejected, nothing is published; the change stays on main and the next release carries it.
- **The version is `<major>.<minor>.<build>`.** The props and both manifests declare the line, `<major>.<minor>.0`.
  The build is how many commits main has taken, first parent only, since the line last moved, so the merge that
  moves it is `.0`. `ci.yml` stamps it into the binary and the packed manifests, and never commits it.
- **The major stays 0 while the framework is alpha.** No prerelease label marks it: a 0 says it, and NuGet treats
  a 0.x version as stable, so a plain `dotnet tool install` takes the newest.
- **The session-start check compares the line.** A plugin installed from the marketplace reads the repository's
  manifest, which says `.0`; a build apart within one line is not reported.

**Why.** The person wanted fewer steps between a merged change and a version a solution can pin, and alpha is
where the framework is: not yet hardened across several solutions and many cycles. Two branches, a hand-moved patch
in three files and a preview per version were the ceremony of a staged release the framework does not yet have
users for. A typed patch was also the most common thing a merge forgot. Splitting the workflows takes the
publishing rights out of the one a pull request's code runs in.

**What it costs.** A change is tried on a real cycle only after it is released, since a local build cannot open a
pull request (D-135); at 0.x that is a release like any other. Every approved release is permanent on nuget.org.
`cd.yml` runs as main has it, so a change to it cannot be tried before it merges. Within one line, a plugin
installed from the marketplace and a binary a build apart are not reported, though a build may add a command.

**Rejected.**

- *Alpha, preview and release channels, each build climbing them.* The ladder suits a framework with users waiting
  on stable releases; this one is alpha as a whole. Revisit when it leaves 0.x.
- *A branch per channel, merged forward without squashing.* Each merge is a new commit, so what a channel tested is
  not what the next one ships, and a branch shows only its tip where the tags show how far each build went.
- *A `-alpha` label on every build.* The 0 already says it, and a prerelease label hides every version from a plain
  install.
- *The run number as the build.* Pull requests spend it, a renamed workflow restarts it, and it says nothing about
  the commit; the count since the line moved is the same answer on every machine.
- *Promotion by pushing a tag.* A tag push runs the workflow as the tagged commit has it, and a tag pushed before a
  publish succeeds is a tag that lies.
- *Committing the build number back.* Main takes pull requests only, and a bot's commit per release would be one.

### D-196 — A promotion always builds, and skips the tests the integration branch already ran on exactly what it merges

**Governs:** §13

**Extends D-136**, whose promotion check gains a second question, **and D-88**, whose guarantee at `development` it
leans on.

**Decision.** On a promotion, both generated pipelines ask the platform for this pipeline's green runs on the source
branch and pipe the answer to `sdlc tested <source>`. It prints `true` only when the commit being built has exactly
the source tip's tree — the default branch holds no change of its own — and a green run of that tip is listed:
Azure DevOps' builds list or GitHub's workflow runs. Then the tests, and publishing their coverage and results, are
skipped. The build always runs. Anything else — a tree of its own, a run red, older or still going, a token that
cannot read the runs, an answer it cannot parse — prints `false`, and everything runs.

**Why.** A promotion re-ran a governed solution's full suite on the same tree its integration branch's merge build
had just passed: thirteen minutes that could find nothing new. The person wanted those minutes back, and the build
kept: every promotion ends in a published artifact, and the release must be built with its own version. Rebuilding
is the only honest way to get that version: a package built as a preview has the version compiled in, so renaming
it a release would ship binaries that report themselves as a preview.

**Why the binary decides and the pipeline fetches.** Every check lives in the binary, so the pipeline stays a thin
wrapper and the two platforms cannot drift apart in what they accept. The binary holds no token (D-136), so it is
handed the runs rather than fetching them, and it reads both platforms' shapes.

**Rejected.** *Skipping the build too*: no artifact, and a release built with a preview's version. *Promoting the
integration branch's artifact, re-versioned*: the version is compiled in. *Trusting the integration branch's last
build without comparing trees*: a hotfix on the default branch would merge untested. *An opt-in*: the person made it
the default, because the condition is exact — the same tree, already green.

### D-195 — Guidance: the framework's opinion, handed to a plan, overridden by the solution

**Governs:** §6.6

**Decision.** A guidance entry is a Markdown document naming the file patterns that switch it on. The framework's
are embedded in the binary; a solution's own are under `.sdlc/guidance/` and replace the framework's by name.
`sdlc guidance` lists them, `sdlc guidance show <name>` prints one, and `sdlc guidance <id>` prints in full the
entries a cycle's plan switches on by its declared files. The `plan` skill reads them after the decisions, the
rules and the code, follows an entry where nothing else has decided, and says why in a line where it departs. No
reader is handed guidance and nothing it says blocks. The first entry is the pipeline.

**Why.** A pull request carrying successors alone took a full governed solution's run, and nothing in the
framework had told whoever shaped that pipeline what a step costs or what a records-only pull request needs. The
framework had strong opinions about the stack (§11) and none about how to do things on it. The person's
principle: strongly opinionated defaults, which a solution's own specification always beats. And the line between
this and a perspective is theirs: a perspective is used to plan and to verify; guidance only guides planning, a
gentle push the solution can overwrite at any point.

**Why the framework does not own the pipeline.** Rows in the declared stack generating the pipeline file were
weighed: it would reverse D-40, which leaves an existing pipeline the team's. The person ruled it out — the
framework holds an opinion on how to build a pipeline, and that opinion never contradicts the solution's existing
pipeline, its decisions or its constraints.

**Rejected.** *An advisory perspective*: a perspective's promise is that it judges at verify, and one that does not
blurs every perspective. *A stack rule*: a rule blocks, and how many jobs a pipeline has is not worth blocking a
cycle over. *A guide for a person*: a guide is not what a planner reads, and the planner is who shapes the next
pipeline step. *Every entry handed to every plan*: tokens spent on advice about files the plan does not touch.
*The agent choosing entries by reading their titles*: a file listing decides it, so the binary does.

### D-194 — Every counted concern carries what it prevents and what it promotes

**Governs:** §15

**Extends D-153**, whose tally gains a reason, **and D-152**, whose ledger keeps it.

**Decision.** A concern the harvest ledger counts — watched below the bar, or ignored — carries one short reason
beside its gist and its cycles: what it prevents and what it promotes. The sitting that first records the concern
writes it as a `Why:` line under the concern's bullet; a later sitting leaves it out to keep the reason held, or
writes a sharper one, which replaces it. `sdlc harvest --history` and the harvest reports print it under the
concern. A ledger written before has none, and reads.

**Why.** The person asked whether the ledger kept why a suggestion was made. It kept a gist and a count. The
reasoning lived in the cycle's folder, and once the folder is deleted it is in git at the merge commit, which
nobody opens while weighing a concern at the bar. That moment is the one the count exists for.

**Accepted.** Concerns are still matched by wording, so two wordings of one concern count apart. The person took
that margin: each sitting's file is read before it is recorded, which is where a split is caught.

**Rejected.** *A reason per suggestion*: D-153 rejected a second copy of every suggestion's outcome, which drifts;
one reason per concern is a summary, not a copy. *Leaving it in git*: correct and unread. *A command merging two
concerns*: waits until a real split shows up.

### D-193 — A pull request that changes nothing outside `.sdlc/` is not built

**Governs:** §13

**Extends D-87 and D-125**, whose plan and slicing admissions become two cases of one rule.

**Decision.** `sdlc admission <branch> --base <branch>` answers `true` when every path a pull request changes is
under `.sdlc/`, whatever the branch, and the generated pipelines skip the build and the tests on it. Nothing
else moves: `verify-chain` still judges the pull request — the admission check for a plan, the harvest check for
records, successors and closed cycles, whose records and successors it parses — and refuses one the chain does
not admit. One path outside `.sdlc/`, and everything runs.

**Why.** A pull request carrying successors alone got a full governed solution's run: thirteen minutes, ten of
them end-to-end tests, for files no build reads. The pipeline already skipped the build for a plan; the
decision was the branch's shape rather than what the diff carried, so a harvest or a successor review fell
through to the full run.

**Accepted.** A solution test that reads a record is skipped on such a pull request. The integration branch
builds and tests on every merge, which names it one step later.

**Rejected.** *A second pipeline with path filters*: two required checks and a branch policy each to keep in
step, where one pipeline with the binary deciding keeps the decision in one place. *Skipping documents too*: a
solution's tests may read its documents, as this repository's do; `.sdlc/` is the one directory the framework
knows no build reads. *A new pipeline step for the records' format*: the harvest check already parses them.

### D-192 — A cycle closes once every aspect is answered, and its folder leaves through a pull request

**Governs:** §3.1, §5.3, §15, §15.2, §16

**Supersedes in part D-152:** a husk is no longer made by recording a sitting, and its deletion is no longer printed
for a person to run. **Keeps** what D-152 keeps for later reading: the merge commit, the files, the rules cited, the
areas proposed.

**Decision.** `sdlc harvest close` closes every completed cycle whose five aspects have all been answered, and only
those: it refuses while a draft is still beside its file, while nothing can close — naming each cycle and the
aspects it still needs — and anywhere but the integration branch, where the cycles merged and the drafts were
placed. It records each closed cycle in `.sdlc/harvested.json`, then on a new `harvest/<date>` branch commits the
removal of their folders with the ledger, the records the person placed and the successors written — a folder brought
in from a cycle's own branch is deleted from the working tree, and only what was kept from it is committed. It pushes
nothing. The `close-cycle` skill runs it, then pushes the branch and opens the pull request into the integration
branch a person merges; the check admits that pull request as a harvest when it carries only those files (D-152).
The ledger is `.sdlc/harvested.json` — renamed from `mined.json` with no fallback, because no solution had mined.

**Why.** A cycle's folder is the last place what it settled can be read. Deleting it while an aspect is unanswered
loses that aspect for good, so the close waits for all five, and because a ledger and a file listing decide it, the
binary decides it rather than a skill's reading. The deletion was a printed list of commands a person ran by hand —
a step that decided nothing — and a commit on a branch of its own keeps the same review with one step fewer.

**Rejected.** *Each aspect closing its part, the folder going with the last*: the same outcome, said in a way that
invites a folder deleted after four. *Deleting in place and committing to the integration branch*: everything else
reaches it through a pull request, and this would be the one write nobody reviewed. *Keeping the printed commands*:
a person running six lines of git is the step D-182 removes elsewhere. *Close as a skill's judgement*: whether every
aspect is answered is in the ledger, and a skill reading it could only be wrong.

### D-191 — Mining becomes a harvest: a playbook runs one skill per aspect, one at a time, and `propose` is retired

**Governs:** §8.1.1, §8.1.2, §15, §15.1, §15.2

**Supersedes in part D-104 and D-148:** the one ranked report becomes one report per aspect, and mining is renamed.
**Supersedes D-69's and D-70's commands:** `sdlc propose constraints` and `sdlc propose decisions` are a harvest's
aspects, and **D-71's** `sdlc propose theme` is what `sdlc theme` prints when there is no theme. **Amends D-112 and
D-153**: every item is still answered, now within its aspect.

**Decision.** The playbook `harvest` runs five single skills, each reading one aspect of the completed cycles and
writing one proposal file — `harvest-constraints` (`constraints.md`), `harvest-decisions` (`decisions.md`),
`harvest-suggestions` (each open suggestion taken further as a successor, declined, or ignored), `harvest-stack`
(`techstack.md`) and `harvest-areas` (`areas.md`) — then `close-cycle` (D-192). Each can be run alone. They run **one
at a time**: one aspect's report, the person's marks, its draft, review and record, then the next. Every hand-back is
short: the count, one line per proposal saying what and why, and what is needed from the person. The binary reads
an aspect with `sdlc harvest <aspect>`, prints the overview with `sdlc harvest`, and records an aspect answered for
the sitting's cycles with `sdlc harvest record <aspect> <file>`; a sitting never closes anything. The binary assigns
every item one owner — a finding to the constraints, a suggestion to the suggestions — and a skill that finds part
of an item belongs elsewhere hands that part to its owner. Framework notes are no aspect: any skill may raise one.
`propose` is retired. A rule a person has in mind is `sdlc constraints --new`, the empty entry at the next free id;
`theme` is a skill of its own. The old names are answered with the new ones.

**Why.** Two ways in read different sources by different rules: mining read finished cycles and gave decisions no
definition, `propose decisions` read approved cycles in flight, and only the second applied the decision tests. And
the one report was too much to sort through: a person marking rules, decisions, suggestions, stack rows and areas at
once does none of them with care. One skill per aspect keeps each readable and runnable alone, and the playbook keeps
the order in one place (D-186). *Harvest* says both halves of the act — gather what a cycle grew, then clear it —
where *mine* said only the first, and the close is now half the job.

**Rejected.** *Keeping `mine` with the per-aspect split inside it*: one skill holding five jobs is the shape D-186
splits. *Four aspects, the stack and the areas together*: one skill writing two files. *Three aspects, the stack and
the areas left out*: what the cycles settled about either would stop being proposed. *Keeping `propose` for the
theme alone*: a verb with one subject is a name nobody guesses. *Keeping the name `mine`*: it said nothing about
closing, and the rename was a one-time sweep.

### D-190 — A harvest reads only completed cycles: merged after a passing verify, or abandoned

**Governs:** §8.1.1, §15, §15.1

**Supersedes in part D-70:** a decision is read from completed cycles, not approved ones. **Supersedes in part D-111**:
nothing is harvested on a cycle's branch before its pull request merges. **Amends D-69 and D-150**: the rule counts and
the area replay read completed cycles, and closed ones from the ledger.

**Decision.** A cycle is **completed** when its verify passed and its folder is on the integration branch — its pull
request merged — or a person abandoned it, merged or not. A cycle stopped before any of it merged lives only on its own
`cycle/<id>/...` branch: `sdlc harvest` brings its folder into the working tree from there, untracked, among the
branches the clone knows, its own before the remote's; the close deletes it again, the ledger names that branch's last
commit, and `sdlc tidy` lists the branch once the ledger on the integration branch records it closed. A harvest reads completed cycles and nothing else:
a cycle in flight is read by no aspect and counts toward no rule, and one that passed verify and has not merged waits,
and the overview says so. An abandoned cycle gives selectively: its abandonment reason may become a decision, its
findings count toward rules, its suggestions may be taken further — and its plan's approach is never offered as a
decision, because that approach is what was abandoned.

**Why.** Since D-181 the pull request is where a person accepts a build. A cycle that passed verify and whose pull
request was closed or sent back was never accepted, and choices lifted from it would be choices a person refused. An
approval was the old provenance, and a cycle approved and still in flight has findings nobody has settled. Merged or
abandoned is the one moment a person has said the cycle is over. An abandonment needs no merge because writing it is
already that moment, and what a harvest keeps from the cycle reaches the integration branch through the harvest's own
pull request — its folder never needs to.

**Rejected.** *Passed verify*: sooner, and it records what a person may reject at the pull request. *Approved cycles,
as D-70 read*: a plan approved and then built differently, or abandoned after approval, is not settled. *Abandoned
cycles giving everything*: an abandoned approach would come back as a recommended choice. *Abandoned cycles giving
nothing*: the reason a person stopped is the clearest decision in the record, and dropping it invites the same
attempt again. *Harvesting on the cycle's branch before the merge (D-111)*: the merge is the acceptance it would be
reading ahead of. *An abandoned cycle merged before it is read*: a pull request carrying a folder only so the close
can delete it again — ceremony that decided nothing, for a cycle the person had already ended. *Reading it from
the branch in place, without bringing it in*: every reader reads the working tree, and a second way of reading would
be a second set of readers to keep in step.

### D-189 — A decision is a choice future cycles will meet again; a person's words qualify once, an agent's must recur

**Governs:** §8.1.1, §15

**Amends D-70**, which defined a decision's shape and not what qualifies, **and D-153**, whose declined suggestion is a
decline rather than a decision.

**Decision.** A decision is a choice that had a real alternative, that future cycles will meet again, whose reason is
not recoverable from the code, and that steers without forbidding: departing from it is declared, not blocked (CON_27).
Four tests, all of which must pass; the fourth sends a choice that forbids something to a rule or an architecture test,
the two being separate artifacts of one choice. **What qualifies as a candidate depends on who wrote it.** A person's own
words qualify once: an intent's fixed decision, an abandonment's reason, a reopen's reason, a declined deviation's note.
An agent's prose — a plan's shape and departures, what a plan finally did about an argued rule — qualifies only when the
same choice appears in two or more completed cycles, or when it departs from a standing decision. A fixed decision
marked unconfirmed is an assumption and is never a candidate; the binary leaves it out. Whether two passages are one
choice is a judgement about prose, so the binary hands them over side by side and the skill judges. **A declined
suggestion is a decline**: it stays in the sitting and never reaches `decisions.md`.

**Why.** The record had a shape and no definition: every paragraph of two sections was a candidate, and the tests lived
in one skill's text that the other way in never read. Most of a plan's shape is how one cycle was done, and recording
it costs every later reader attention for a choice nobody will meet again. Recurrence is what shows a choice reaches
past its cycle; a person who already decided needs no recurrence to prove it.

**Rejected.** *Three cycles for an agent's prose, as a rule needs*: a decision forbids nothing, so one recorded wrongly
costs less than a rule, and two cycles is enough to tell a default from a one-off. *The binary counting recurrence*: it
cannot tell whether two passages are one choice. *Declines in `decisions.md`*: a decline answers one proposal; nothing a
future cycle does meets it. *Every fixed decision, unconfirmed ones included*: a belief would become doctrine.

### D-188 — The loop leaves the stage skills: a playbook runs interrogate and refine, and a stage writes its document

**Governs:** §3, §6.4, §15, §15.1

**Reverses D-29.** **Amends D-142 and D-158:** `to-plan` runs the loops it used to ask each stage to run.

**Decision.** `intent`, `spec` and `plan` each write their document and nothing else. The interrogate → refine →
interrogate loop is the playbook's that drives them: `to-plan` runs the intent's loop when it is not clean, then `spec`
and its loop, then `plan` and its loop, and hands back once; `next` runs them through `to-plan`, and a correction
reaches them through `to-plan` too, which runs `steer` first and then the loop (D-186).
`intent` keeps the slicing and the interview, because turning a request into intents is one job. The exits are
unchanged (§6.4): clean, a reader reporting a conflict, or the oscillation counter calling it stuck (D-65).

**Why.** D-186 makes a stage a single-responsibility skill, and a skill that writes a document, judges it through
another skill and edits it through a third is three jobs and an orchestration. D-29 put the loop in the stage because
the stage that must reach a clean round seemed the one to run it — but every stage ran the same loop, so the same
orchestration was written three times and drifted three ways, and the person-facing playbook (`to-plan`) already
sequenced the stages around it.

**Rejected.** D-29's own objection, *a second way to invoke one loop*: there is still one way, the playbook's, and the
binary scripts the round (`sdlc round prompt`, `run`, `collect` — D-117, D-183), so the loop is a few lines of
orchestration that names the skills it runs rather than a second implementation of anything. *A loop skill of its
own*: an orchestration with no step a person says is a playbook nobody would call. *Leaving the loop in the stages and
the principle with an exception*: the exception would be the three most-used skills.

### D-187 — One name for building: *build it* is `/sdlc:build` and `sdlc build`; `implement` does the work; `batch-build` and `build-run` are gone

**Governs:** §3, §10.1, §10.3, §10.5, §14, §15, §15.1, §15.2, §16

**Amends D-178, D-183 and D-184:** `sdlc build-run <id>` is now `sdlc build [<id>]`, and the build's process runs
`/sdlc:build <id> --unattended`. **Supersedes D-22's and D-24's `batch-build`:** its work is the unattended build's.
**Amends D-84:** the factory runs `/sdlc:build --unattended`. **Amends the stage-name rule (§15.2):** `build` is the
one stage the binary runs rather than answers.

**Decision.**

| Say | Name | Kind | Does |
|---|---|---|---|
| *build it* | `/sdlc:build [<id>] [--unattended]` | playbook | in a person's session: checks the gate, runs `sdlc build [<id>]`, hands back what it prints. Unattended — its own process, and the factory — for the cycle named, or every queued cycle: `implement`, `verify`, `remediate` while it converges, the pull request, the report |
| — | `sdlc build [<id>]` | command | commits the placed approval, admits, opens the build's worktree, and starts `/sdlc:build <id> --unattended` there with its tools named. With no id, every queued cycle in one process started from the checkout, each in a worktree of its own; a plan only in a sandbox is queued only when named |
| — | `/sdlc:implement` | single | changes code and tests to do what it is handed — the plan, a verification's findings, or a person's instruction; records deviations and choices; builds, tests, commits, records the evidence |
| *fix it* | `/sdlc:remediate` | playbook | the name kept: a blocked verdict, an escalation with the person's instruction, or a passed cycle with a change asked for — `implement`, `verify`, again while it converges, the pull request updated, the report |

There is no `--pr`: a build always ends at a pull request when there is a remote. The skill count stays twenty-one.

A build of one cycle in a slicing starts from `slices/sandbox-<id>/plan`, so its pull request carries the siblings'
approved planning paperwork with its code. That is admission, not change — what `sdlc admit` composed is what the gate
let through — and nothing judges it as this change: the evidence patch and the declared-files comparison both leave
`.sdlc/` out. Merging it admits the siblings, as their admission's own pull request would have.

**Why.** Three things said *build* and did different jobs — the person's step, the command that started its process,
and the playbook inside it — so a person met a second word for one thing at every turn. One playbook named for the
step, one command sharing its name, and one single-responsibility skill for the work leave nothing to translate.
`remediate` stays because it is the word the framework and its record already use, and the step a person says, *fix
it*, is the hand-back's.

**Rejected.** *`/sdlc:fix` for remediate*: one fewer word to learn, against a name every guide, finding and decision
already uses; the person chose to keep it. *Keeping `batch-build` as the many-cycle form*: one cycle or every cycle is
whether an id is named, not a second skill. *An alias for the old names*: a second way in, and the release is the point
at which every solution moves to the new ones.

### D-186 — Skills are playbooks or single-responsibility skills

**Governs:** §3, §15

**Decision.** A skill's kind is decided by what it does, never by who starts it, and it is one kind or the other,
never both. A **single-responsibility skill** does one job — one kind of output: a document written, edited or
judged, the code changed, the pull request opened — and starts no other skill. A **playbook** composes: it runs
other skills, in order, and does no stage work of its own; it may run another playbook, and what runs what never
loops back. A person may start either kind, and a skill only ever run by another is always single. **A job that
grows a second output is split**: the second becomes a single skill of its own, and a playbook runs both. Playbooks:
`to-plan`, `build`, `remediate`, `next`. Single: `init`, `intent`, `spec`, `plan`, `steer`, `implement`,
`interrogate`, `refine`, `verify`, `resolve-conflict`, `pr`, `draft`, `status`, `constraints`, `suggestions`,
`propose`, `mine`. **A playbook writes a skill it runs in bold code** — **`verify`** — where it runs it; plain code
is a mention, such as a route or a hand-back's offer.

- **`steer`** writes a person's correction into the documents and hands back; checking them again is `to-plan`'s
  loop, from the highest document edited. `to-plan` takes a correction in words or suggestions by id and runs
  `steer` first, so steering stays a sentence (D-182).
- **`resolve-conflict`** brings the integration branch in and records fresh evidence, and pushes nothing; the fresh
  verify and the pull request's update are `remediate`'s, which has a fourth way in — a pull request that
  conflicts or went red after another merge — and runs `resolve-conflict` as its first pass (D-185).

Where it is held: this decision; the kinds in §15 and in `skills/README.md`, each skill's row; AGENTS.md, as how the
skills are written; and the suite, which holds that every skill declares a kind and a playbook runs at least one
skill, that a playbook's bold-code steps and its row name the same skills in both directions, that a single skill
writes no other skill in bold code, and that what runs what never loops back.

**Why.** A skill holding two contexts is read whole by an agent that needs half of it, and its halves drift: the build
skill carried a person's playbook and the build's own work in one file, and the stage skills each carried the same
loop. One job per skill keeps each the keeper of its responsibility, and a playbook that names what it runs rather than
restating it is the one place the order lives. Deciding the kind by who starts a skill mixed two questions: `steer`
and `resolve-conflict` were called playbooks because a person says them, while each did a job of its own and then
ran the checking after it — the two-job shape this rule removes.

**Rejected.** *A rule in `CONSTRAINTS.md`*: a constraint judges what a governed solution writes, and this is how the
framework's own skills are written. *The kind decided by who starts a skill* — a person's step a playbook, the rest
single: `intent`, `status` and `mine` are a person's steps and do one job, and `steer` did two under the playbook
name. *A test reading verbs* — "run `verify`" — *for whether a skill runs another*: the skills say it a dozen ways,
and the bold-code convention is one the playbooks already kept. *`steer` keeping the loop because a correction is one
sentence*: `to-plan` taking the correction keeps it one sentence without a second copy of the loop.

### D-185 — Remediation has three ways in: blocked, escalated with a person's instruction, and passed with a change asked for

**Governs:** §6.3, §14, §15.1, §15.2

**Amends D-161:** `sdlc evidence` retires a passed verdict too, with `--retire-pass`. **Amends D-179 and D-181:** the
escalation and the change they promise a person now have a way in.

**Amended by D-186:** a fourth way in — a pull request that conflicts with the integration branch, or went red after
another merge — whose first pass is `resolve-conflict` rather than `implement`.

**Decision.**

- **`sdlc cycles --here --for remediate`** finds a cycle that is `blocked`, `escalated`, or passed with its verdict
  not yet on the integration branch. Whether a pull request is open is the platform's to say and needs the network;
  a verdict the integration branch does not hold is the answer the binary can give offline, and it is the same
  answer until the merge.
- **`sdlc branch <id> remediate`** prints the path of a worktree on the cycle's build branch — the one its pull
  request is from — opening it from the local branch, or the remote's that a build elsewhere pushed, when absent.
  Remediation works there, so a person's own checkout is never switched and a push updates the same pull request.
- **`sdlc evidence <id> … --retire-pass`** records a new run over a `pass` when a person asked for a change.
  Without the flag a pass still refuses, so a stray re-recording cannot unseat a verdict.
- **The panel never names a step the build's queue refuses.** Blocked points at *fix it*; an escalation at *say
  what to do, then fix it*; evidence with no verdict — a build whose process stopped short — at the verification.

**Why.** The review after D-178 found the flow offering *fix it* on an escalation and *change X* at the pull
request, with nowhere for either to go: remediate found only blocked cycles, evidence refused over a pass, the
branch was checked out in the build's worktree where the person's checkout could not switch to it, and the panel
sent a blocked cycle to *build it*, which the queue holds back once a verdict exists.

**Rejected.** *Asking the platform whether the pull request is open.* It needs the platform's CLI signed in, and a
remediation offline would be refused for no reason. *Letting evidence retire any verdict.* A pass unseated by a
re-recording nobody asked for is the stale-verdict defect D-161 was careful not to reopen. *Sending everything
back through build it.* Its queue takes a cycle with no verdict, and that is right for the factory.

### D-184 — `build-run` commits the approval a person placed, admits the plan, and builds beside the repository

**Governs:** §3.1, §10.1, §15.1, §15.2

**Amended by D-187.** The command is `sdlc build [<id>]`, and the process it starts runs `/sdlc:build <id> --unattended`.

**Amends D-178:** how *build it* reaches the build and where it runs. **Amends D-144:** for *build it*, the binary runs
the admission it used to print.

**Decision.** `sdlc build-run <id>`, from the person's checkout:

1. **Commits the approval a person placed** in the sandbox when it is uncommitted — `git add` of the cycle's folder
   and a commit whose message names no protected file. The person placed it; the commit records their act and the
   binary writes no protected file. The pre-tool hook guards an agent's tool calls, and the agent's one call here
   is `sdlc build-run`.
2. **Admits the plan** when it is only in a sandbox and there is an integration branch, by the git commands `sdlc
   admit` composes, run by the binary. Nothing is pushed.
3. **Opens the build's worktree** beside the repository, `../<repository>.builds/<id>`, on `cycle/<id>/build-unattended`
   from where `sdlc branch <id> build-unattended` says it starts. One already open on the cycle's build branch is
   reused.
4. **Starts the build's own process there** (D-183), waits, and prints the report, or refuses: *the build's process
   cannot start* when there is no host to start, and *the build ended without a report* when it stopped before a
   verdict. It exits 0 on a pass and 1 on anything else.

**Why.** The review found the first *build it* refused: `sdlc admit` refuses uncommitted work in an approved
cycle's folder, the approval a person had just renamed into place was exactly that, and nothing committed it.
Asking the person to commit it is a step that decides nothing, which D-182 exists to remove. The worktree keeps
the person's checkout where it is, and is where remediation works afterwards (D-185).

**Rejected.** *Committing in the skill.* A second place the same act lives, typed by an agent, and a commit
message beside a protected file's name is one the hook refuses by its text. *Building in the sandbox.* It is
planned in and never merged; a build there would carry every sibling's scratch. *Pushing the admission first.*
Nothing about a person's own build needs the remote until the pull request opens.

### D-183 — The binary starts every process the chain runs, its tools named, never with permission checks off

**Governs:** §2.5, §12, §15.2

**Amended by D-187.** `build-run` is now `sdlc build`.

**Amends D-117, D-118 and D-163:** the binary starts the readers it writes prompts for. **Amends D-178:** the build
skill no longer launches the build's process.

**Decision.** No skill starts a process itself.

- **`sdlc round run`** starts every reader whose prompt `sdlc round prompt` wrote and that has no answer yet — the
  rules reader first and alone, then the rest — each from the round's directory, outside the checkout, with no
  tools and no MCP servers, its prompt piped in, marked as a reader, and its answer written beside its prompt. The
  verify adjudicator the same way. Running it again starts the reconciler once its prompt is written, and any reader
  that returned nothing.
- **`sdlc mine read` and `sdlc mine review`** write and start mining's readers the same way, each answering in prose.
- **The build's own process** (`sdlc build-run`, D-184) is started headless in its worktree with its tools named —
  `sdlc`, `git`, `dotnet`, `gh`, `az`, and the edit tools — never with the host's permission checks switched off,
  and never marked as a reader, because the mark would let a red build end its turn.
- A skill's `allowed-tools` then needs `sdlc`, `git`, the solution's build tool, the platform CLI where it pushes,
  and the edit tools: no `claude`, and no multi-line shell.

**Why.** A headless process cannot answer a permission prompt, and the launches the skills typed — a subshell
changing directory, starting readers in the background, waiting on them — were not commands a prefix rule could
approve. The factory got past that by switching the checks off inside a container it throws away; a person's own
machine is not that. The same launch typed per skill also differed between shells, and every host had to approve it
call by call. In the binary it is one implementation, tested with a fake process, the same on every host.

**Rejected.** *An allowlist on the skills' own launch lines.* The lines cannot be expressed as the prefix rules a
host approves. *Bypassing permission checks on a person's machine, as the factory does in its container.* That is
the line the build skill refused to cross, and it stays refused. *Keeping the launch in the skills with a variant
per host.* Three copies of one mechanism, which is the drift the binary exists to prevent.

### D-182 — The cycle a person walks is five steps: intent, plan, approve, build it, the pull request

**Governs:** §3, §10.3, §14, §15

**Supersedes in part D-158:** its seven steps become five, and its new session before the build is retired by
D-178. **Amends D-111:** mining is no longer asked before the push.

**Decision.** A person begins an intent, takes it to plan, approves under `approval: required`, says *build it*, and
reviews the pull request. Steering is a sentence at plan review and not a step; asking for a change after the build
is a sentence too. Every hand-back offers the next step in words, and the panel names that step — after the gate,
*build it*; after a passing build, the pull request; on an escalation, *fix it*. Mining is suggested after the
merge and never asked at the pull request.

**Why.** Of D-158's seven steps, three were mechanical hand-offs nobody decided anything at: fixing a blocked
verification, opening the pull request, and admitting a plan from its sandbox. Each was a moment a person could
stall a cycle by forgetting it, and none was a moment their judgement was needed. The two acts that are judgement
— approving the plan and accepting the result — stay, and everything between them is the binary's and the build's.

**Rejected.** *Keeping fix it and open the pull request as steps.* A step that asks nothing of a person is a place
the cycle waits. *Dropping the approval for teams that keep it.* The definition rests on a person approving the
exact text before code exists; `approval: none` already serves teams who choose otherwise.

### D-181 — The pull request is where a person accepts, and the report leads it

**Governs:** §1, §5.2, §6.3, §10.3, §15.2, §16

**Extended by D-207.** A wave or a series ends in one report, `sdlc report --run`, holding each cycle's facts; a cycle's report is unchanged.

**Revisits D-156:** deviations are no longer answered in the approval ledger before the pull request.

**Decision.** A build ends on a report — `sdlc report <id>`, rendered by the binary — of every deviation in force,
every choice the approved text left open (D-180), everything changed at the person's request, and the
verification's open suggestions as concerns, every reader's. It is the build's hand-back and the head of the pull
request's body. Merging the pull request accepts it. The pull-request check asks only that the deviations are
sound; `draft approval --accept/--decline` is retired, and a reopen is no longer refused for an unanswered
deviation — its draft answers every one, taking it in. A person asks for a change in words: remediate applies it,
writes their words onto the entry as a `Changed:` line, verifies, and pushes to the same pull request with the
report refreshed. **It does not act on a "no" that does not say what to do instead; it asks until it knows.** A
redo that still bends approved text is a new deviation with `Replaces:`. Entries in the ledger from before are read
as they were.

**Why.** The person's acceptance was split across two places: a file they renamed to answer each deviation, and the
merge that accepted the code. The file was a second gate on one decision, and a step that stalled the pull request
until somebody remembered it. The pull request is where accountability already lives (§18: the local approval is
not unforgeable), and it is where the person reads the diff the deviations describe. A report the binary renders
reads the same on every host, and an agent's summary is where a deviation quietly goes missing.

**Rejected.** *Answering deviations in a person's file before the pull request* — D-156's shape, for the reasons
above. *Accepting by silence before a pull request exists.* Nothing would record that anybody read them.
*Declining as a flag on a command.* A decline the build cannot act on is the failure; a sentence the agent asks
about until it can is what fixes it, which is why the rule is the skill's rather than a constraint.

### D-180 — A choice the approved text left open is recorded beside the deviations

**Governs:** §6.3, §15.2, §16

**Decision.** When the build or remediation makes a choice the intent, the decisions, the constraints and the plan
did not settle, and a reviewer would want to know it — a library, a pattern, a default, behaviour a user would
see — it records it in `deviations.md` as `Kind: choice`: what was chosen (`Deviation:`), what it was chosen
against (`Instead of:`), and why. It departs from no approved text, so it names no document and quotes nothing;
a choice that quotes is refused. A choice is never leave: the verify readers judge the change it describes like any
other, within the plan's purpose under `CON_25` and against the decisions under `CON_27`. It never circles, and
it leads the report beside the deviations.

**Why.** The decisions made without the person were the ones nobody saw. D-156 kept a choice the plan left open off
the deviations list on purpose — nothing was departed from — and so it went unrecorded, to be found in the diff
or never. Recording it costs one entry, and it is exactly what a person accepting a pull request should be told.

**Rejected.** *Making a choice a kind of deviation that gives leave.* Leave comes from approved text; a choice has
none behind it. *Recording every choice.* Names and formatting are noise that would bury the ones that matter.
*A separate file.* One list the report and the readers already read is one place to look.

### D-179 — When remediation stops converging, the build may take one different approach before it escalates

**Governs:** §3, §6.3, §15, §15.1

**Amends D-66 and D-159:** the first stop no longer escalates, and the every-fourth-pass check-in is gone.

**Decision.** Remediation goes round while each pass reduces what is still unmet. When a pass undoes earlier work
or two passes in a row reduce nothing, it may take a different approach than the approved text described, recorded
as a deviation, and the very next pass must reduce what is open. It escalates on the second stop, or when three
deviations bend the same approved text. A deviation may never change what *done* means — touch the intent, the
spec or a criterion, or weaken a test so it passes; a criterion narrowed by the build is a problem the pull-request
check refuses — and may never widen the cycle. The binary's budget reads the stops from the verify rounds and says
when one different approach is allowed; the every-fourth-pass check-in is dropped, because the build runs in a
process of its own with nobody to ask (D-178).

**Why.** Escalating on the first stop handed a person cycles that a different approach would have finished: the
stop says the approved approach is not converging, not that nothing will. Once is enough to tell those apart — a
second stop after a change of approach says the problem is not the approach. The limits keep the freedom from
becoming the inversion §2.4 forbids: what reacts to a failing test may change how, never what done means.

**Rejected.** *Escalating at once on a stall*, as D-66 did, for the reason above. *A fixed pass count* — D-66's
evidence stands: a hard three failed an honest cycle and let a stuck one spend all three. *Unlimited deviations
until it passes.* Without the second stop the loop has no end; the circle at three deviations on one place stays.
*Letting a deviation narrow a criterion*, as D-156 allowed with a person's signature: with acceptance moved to the
merge, nobody would sign the narrowing before the code relied on it.

### D-178 — Build it carries a cycle to its pull request, in a process of its own

**Governs:** §3, §10.3, §14, §15

**Amended by D-183 and D-184.** The skill no longer launches the process: `sdlc build-run` commits the placed
approval, admits the plan, opens the worktree and starts the process, its tools named.

**Amends D-24:** for one cycle, saying *build it* is the confirmation before the push. **Retires** D-158's new
session before the build.

**Decision.** `/sdlc:build` in a person's session checks the gate, admits the plan when it is only in a sandbox and
an integration branch exists — `sdlc admit` and the git command it prints, local, pushing nothing — and launches
the build in a fresh process: `batch-build <id> --pr --unattended`, the factory's path for one cycle, asking
nothing. That process implements, records evidence, verifies, remediates (D-179) and opens the pull request; with
no remote it stops at a verified local branch and says so. The skill hands back the report (D-181) and the link,
or the escalation with what is open. `sdlc cycles --queued <id>` finds a named cycle admitted only locally, and
`sdlc branch <id> build-unattended` starts from that admission while the integration branch does not hold the plan;
the unnamed queue, the factory's, still reads only the working copy and the remote.

**Why.** The build is the part that reads the code, and a session carried into it pays for the code on every
later turn (D-122) — which D-158 answered by asking the person to open a new session. A process of its own answers
it without asking anything, and it is the design's own principle: a builder that did not sit through the planning
conversation works only from what was written down, as the readers do (§2.5). One path for a person's cycle and the
factory's means one thing to get right.

**Rejected.** *Asking for a new session*, as D-158 did: session management is the person's least useful job.
*Building in the person's session.* Its cost was most of what one solution's cycles spent. *A separate unattended
path for one cycle.* Two paths drift; the factory's is already the tested one.

### D-176 — Three rules are superseded so each forbids what its reader already applies it to

**Governs:** §7.5, §7.7

**Revisits D-139, D-156 and D-97.** **Supersedes `CON_07.2`, `CON_05` and `CON_24`** with `CON_25`, `CON_26` and
`CON_27`. The old entries stay on the page verbatim, so the findings that cited them stay readable.

**Decision.**

- **`CON_25`** forbids a change neither the plan nor a deviation in force describes, *wherever it lands* — in a
  file the plan declared or one it did not — and a change doing what a widening deviation describes.
- **`CON_26`** is `CON_05` with its exception in its own words: a criterion another rule in force for the spec
  requires — a failure criterion `CON_17` or `CON_20` asks for — is supported by that rule and names it.
- **`CON_27`** is `CON_24` with the third place a departure is declared: at the change, a `decision` deviation in
  force — recorded by the build and not asked to change. Acceptance is the merge, after the verification that reads
  it (D-181), so a rule waiting on a person's acceptance would have blocked every one. Corrected in place before
  0.47.0 shipped, which is the only time a rule's words may move without a revision.
- **Two wording revisions ride with them**, what each forbids unchanged: `CON_12.2`'s Why cites `CON_22` where it
  cited the superseded `CON_08`, and `CON_10.3`'s calls the approval ledger one of the files only a person writes
  rather than the one.

**Why.** **A reader judges the rule's words, never the prompt or the skill around it.** A contradictions review of
the framework's own documents found each of these saying less than it was applied to. `CON_07.2` forbade creep
*within a declared file* while the diff reader's prompt said a file the plan did not list is not a finding and
D-156 blocked an undeclared one under it; read at its word, creep in a new file was unforbidden. `CON_05` had no
exception, and D-97 records it blocking failure logging that `CON_20` (D-99) now requires; only the spec skill said
which won, and the reader never sees the skill. `CON_24` named the intent and the plan as the places a departure is
declared, while D-156 and the diff prompt treat an accepted decision deviation as one. Each is a change to what is
forbidden, so §7.4 makes each a new rule rather than a revision.

**Rejected.** *Revising each in place.* Each widens or narrows what is illegal, and a revision that does that loses
the old rule for real (§7.4). *Leaving the rules and narrowing the prompts to match their words.* That reverses
D-139 and D-156, which were argued on real cycles; the rules were the part that lagged. *One rule for creep and
departures together.* They fail differently — doing more than the plan, and doing what a decision set aside — and
the remedies differ: take it out, or keep the decision.

### D-175 — A perspective blocks only on the rules its document lists as bullets

**Governs:** §6.5

**Revisits D-90 and D-99.**

**Decision.** A perspective's Rules section lists each rule its reader may block on as a bullet opening with the
rule's id, and the binary parses those ids: `Perspective.BlocksOn`. An id named in a sentence there is a reference.
A perspective's blocker stands only on a listed rule that is also in force for the document being read (D-174);
anything else is recorded as a suggestion under its name. Operability lists `CON_20` and so blocks at a spec and
nowhere else; security, maintainability and accessibility list none and block on nothing.

**Why.** The reader's answer was checked with a substring search of the section's prose. Maintainability's
section reads *"None of its own yet; `CON_07.2` already forbids…"*, so its reader could block on that rule at every
stage, and operability could block on `CON_20`, a spec's rule, at the intent, the plan and the verify — while
`perspectives.md` said a perspective with none of its own blocks on nothing.

**Rejected.** *A frontmatter key listing the ids.* A second place to keep in step with the prose a person reads,
which is the drift D-90 put the rules in the document to avoid. *Rewording the prose so no id appears in it.* The
next sentence naming a rule would reopen it; a parse does not depend on anybody remembering.

### D-177 — A finding carries its rule's own line, copied by the binary and held at record

**Governs:** §6.1, §19

**Decision.** Every new finding's citation carries the line of the rule it cites as the set its reader was handed
renders it — the current revision's. `sdlc round collect` puts that line in place of whatever the reader wrote
beside the id, including nothing. `sdlc round` refuses a draft whose new finding still quotes it otherwise, naming
the finding, the line it carries and the rule's own, and pointing at `sdlc constraints --for` and at collecting the
round again. Lines are compared after evening out whitespace, quotes and dashes, and nothing else. A finding the
ledger or the suggestion ledger already holds keeps the line it was recorded with, and a citation of a rule no
reader was handed is left to D-174.

**Why.** D-63 freezes the rule's line into the round so a cycle read months later shows the words it was judged
under, and the reader was told to copy it verbatim — with nothing checking that it had. A paraphrase there is the
second version of a rule the frozen copy exists to prevent, shown to the person at the gate as the rule. Since
D-101 the binary writes every round, so the check has a home on the write path, and the line is text the binary
already owns: copying it is D-162's *the binary copies what was decided* rather than a judgement.

**Rejected.** *Refusing the reader's answer at collect.* The reader chose the rule, which is the judgement; the
words beside it are the library's, so a rerun to retype them buys nothing. *Fuzzy matching.* A match forgiving a
changed word forgives exactly the paraphrase this exists to stop. *Re-checking recorded rounds against today's
library.* A revision since is not a misquote; the frozen line is the point (D-63). *A `doctor` report instead.* It
would find the drift after the round that carried it was approved.

### D-174 — A blocking finding cites a rule its reader was handed, or it does not block

**Governs:** §6.1

**Decision.** A blocker's citation is compared, by tier and number, with the rules in force for what its reader
judged: the document's own set for the rules reader, the change's for the diff reader, and for a perspective the
document's — with the change's too at a verification. `sdlc round collect` records a blocker citing anything else —
a superseded rule, another document's rule, an id nobody issued — as a suggestion, its statement saying which rule
it named and that the rule does not bind here. `sdlc round` refuses a draft whose new blocker still does, naming
the finding and pointing at `sdlc constraints --for`. A blocker the ledger already holds is never judged again, and
`verify-chain` does not apply it to rounds recorded before.

**Why.** The binary checked only that a citation looked like an id. A reader citing `CON_06` after `CON_21`
superseded it, or `CON_20` against a plan, stopped the cycle on a rule nobody could show it broke, contrary to §7
and §7.4 — and the person at the gate weighs a blocker by the rule it names.

**Rejected.** *Refusing the reader's answer at collect.* The observation may be sound, and a rerun to hear it again
buys nothing; a perspective's unlisted citation was already demoted for that reason. *Demoting at record time too.*
The draft there is the session's own, and a session moving what it recorded is not a reader's honest mistake.
*Re-judging recorded rounds.* A round read under an earlier library stands as it was read; changing its verdict
afterwards would move an approval's anchor.

### D-173 — A successor can say it is a gap in the framework, and mining hands it there

**Governs:** §3.4, §15

**Decision.** A successor may carry `framework:` and one line saying what in the framework fell short, when the
work exists because of a gap there rather than in the solution. `sdlc successors` shows the line, the mining
report lists every such successor under *Gaps in the framework*, and the mine skill writes each under
`## For the framework` for a person to carry to ai-sdlc. The remediate skill marks the successor a deviation
names when what could not be followed was the framework's gap. Nothing about it blocks.

**Why.** A governed solution filed two framework defects as its own successors — the adjudicator never handed the
coverage, and an ignore file dropping evidence. Both sat in the solution's backlog beside its real work, and the
framework heard of them only because somebody read the threads. Mining already has a place for what belongs to
the framework; nothing pointed a successor at it.

**Rejected.** *The key on deviations too.* A deviation's fields are pinned by the hash a person's approval
records, and a deviation that meets a framework gap already names the successor that carries the mark. *Telling
the agent in the skills and recording nothing.* Mining could not find them later. *A separate file for framework
gaps.* A gap is still work the solution may have to route around, and a successor is where that waits.

### D-172 — The plugin's copy of a hook steps aside where the solution's own runs

**Governs:** §9

**Amends D-40**, which kept both registrations and said to revisit them if a marker appeared.

**Decision.** The plugin's pre-tool and turn-end hooks pass `--source plugin`. Given it, `sdlc hook` reads the
host's configuration file in the solution holding the directory it runs in, and when that file runs the
framework's hook for the same event — the command adoption writes — it answers with silence and leaves the
settings copy to answer. Where the file is absent, unreadable or carries no such hook, the plugin's copy answers
as before, so a repository not yet adopted is still guarded. The session-start hook is the plugin's alone and
is unchanged.

**Why.** Claude Code merges identical hooks across settings files but never a plugin's with a settings file's,
so in every adopted solution with the plugin loaded each check ran twice. D-40 accepted that because both copies
were meant to answer with silence; the turn-end hook is not silent when it sends a turn back, and in one governed solution
every one of those messages appeared twice. Adoption still cannot tell whether the plugin is installed, so the
copy that can tell — the plugin's, by reading the solution — is the one that steps aside.

**Rejected.** *Adoption writing no Claude hooks and leaning on the plugin.* A solution opened without the plugin
would be ungoverned, which is what D-40 rejected. *The settings copy stepping aside instead.* It cannot tell
whether a plugin is loaded, and guessing wrong leaves nothing guarding. *Leaving it.* A refusal said twice reads
as two refusals. A pinned release older than this ignores the option, so against one the plugin's copy speaks
too, as before.

### D-171 — A suggestion id a merge recorded twice is renumbered by the binary

**Governs:** §6.1

**Amends D-162:** the duplicate-id refusal names `sdlc suggestions <id> --renumber` rather than asking for the
ledger to be edited by hand.

**Decision.** `sdlc suggestions <id> --renumber` reads the cycle's suggestions ledger, keeps the first suggestion
under each id in the order the file holds them, and gives each later one the next free number under its prefix.
It prints what moved and where each was first raised, and checks the result as every read of the ledger does.
Nothing else holds a suggestion's id (D-115), so the ledger is the one file it writes. The id format is
unchanged.

**Why.** Two branches of one cycle each number a new suggestion past the ledger they started from, and a merge
keeps both. The refusal then asked for the later one to be renumbered by hand in a file the hook keeps every
agent out of, so it fell to a person editing JSON, and in the one real case an agent renumbered at the
merge. Which id moves, and to what, is decided by the file alone, so by §15.2 the binary does it.

**Rejected.** *Ids that cannot collide* — derived from a suggestion's content, or carrying the branch. It fixes
the cause, but changes an id the reconciler, the prompts and the parsers all read, and makes it harder to say
aloud; D-162 weighed it already. *Renumbering silently on read.* A read that writes is a surprise, and a person
should see that two concerns shared a name before the merge lands.

### D-170 — `sdlc upgrade` prints everything that moves to take a release, in order, and runs nothing

**Governs:** §3.1, §9

**Amends D-131:** `upgrade` is the one command the global binary never hands on to the release a solution pins.

**Decision.** `sdlc upgrade [<release>]` prints one ordered checklist, with the release each piece is on now
and the commands that move it: this machine's tool; the installed plugin; the solution's pin, adoption and
`sdlc doctor` on a branch from the integration branch, into it by pull request (D-133), with `sdlc factory`
when the solution carries a factory pipeline; the factory's images; and every open cycle branch whose manifest
pins an older release, which keeps it until that branch takes the upgrade. Without a release it is the one this
machine runs. When this machine runs an older release than the target, the checklist is that one step and
asking again, because the release being moved to is the one that knows what it changed. A local build is no
release to move to, and is refused. It runs nothing, as `tidy` does.

**Why.** Upgrading one governed solution touched six places by hand, four times in four days: the solution's pin, the
global tool, the plugin, adoption, two agent images and the branches already in flight. Each had a page saying
how; none said which came first or which applied, and the person asked "what do we need to do". Every fact the
answer needs — the pin, this machine's release, whether a factory pipeline exists, what each cycle branch pins
and whether its work has merged — is on disk or in git, so by §15.2 the answer is the binary's.

**Why never handed on.** Inside a solution every command is answered by the pinned release (D-131), which is the
one being upgraded from: it would describe an upgrade to itself, or not know the command at all.

**Rejected.** *One upgrade guide.* Cheap, but it cannot say which steps apply to this solution or which cycles
are behind, so the person still works that out, which is what went wrong. *Running the steps.* An upgrade lands
by pull request and a person decides when, and two of the steps — the plugin and the images — are outside any
repository the binary can see. *Checking nuget.org for the newest release.* A network call in a command that
otherwise reads only the machine; the release is named, or is the one this machine runs.

### D-169 — A recorded run keeps how long it took, beside the evidence and out of every reader's prompt

**Governs:** §4.5

**Decision.** `sdlc evidence` reads each results file's run times and each test's duration, and writes
`timings.json` beside `tests.json`: the run's start and finish (the earliest start and the latest finish across
the results files), each file's span and count, and the 25 slowest tests, slowest first. It prints the wall time
and the five slowest after recording. The file is committed — the cycles directory's ignore file keeps it in —
so cycles can be compared after the results files are gone. **No reader is handed it, and the evidence hash
leaves it out.** A run whose results files carry no times leaves none, and removes one an earlier run left.

**Why.** One governed solution's suite reached two and a half hours and nobody could say where the time went. A session
spent two to three hours measuring it and wrote a baseline script by hand, while every results file the
framework had read and thrown away carried each test's duration and the run's start and finish.

**Why apart from the summary.** `tests.json` is in every verify reader's prompt. A duration on each test adds
about 25 KB per reader on that suite, and hands the readers durations D-167 keeps out of every proof:
a duration is a fact about the machine as much as about the change.

**Rejected.** *Each test's duration inside `tests.json`.* One file and the simplest change, at the cost above.
*Printing the durations when recording and keeping nothing.* Nothing to compare across cycles, and gone with
the terminal. *Every test's duration.* A suite of thousands commits a file of hundreds of kilobytes per cycle to
answer a question the slowest few answer; the results files hold the rest while the machine keeps them.

### D-168 — A proof that lives in code the change did not touch is handed to the verify

**Governs:** §4.5

**Amends D-124:** the patch is no longer the only working file the evidence rebuilds from its two commits.

**Decision.** `sdlc round prompt <id> verify` and `sdlc evidence check` write `proof-sources.txt` beside the
patch whenever a proof rests outside it, and remove it when none does. It holds, as `head.sha` holds them, the
block of each test the plan's proof names that the patch never mentions — found with `git grep` at that commit,
`.sdlc/` left out, and read from the line naming it to where its indentation closes, at most 300 lines, a cut
block saying so — and, whole, each file a proof entry names in backticks by a path that existed at `base.sha`,
which is how a plan points at a helper. A name found in more than three files, or in none, is listed rather
than guessed at. Every verify reader and the adjudicator is handed it, and a Met may quote from it as it
quotes from the patch. The evidence hash covers it as rebuilt; a cycle whose proofs all sit in the patch hashes
as before, and a round recorded before this is accepted under the reading it was recorded with. The cycles
directory's ignore file keeps it out of git.

**Why.** Verify reads the diff, so a proof living outside it was judged not shown however good it was. A real
cycle, `20261109_1844_59`, guarded behaviour the change must not break with a test the change never touched; its
Met could quote nothing, the reader blocked under `CON_22`, and the cycle spent about seven hours on a reopen, two
plan rounds and a 2.5-hour rerun. Another spent 4.7M tokens over three verify rounds on an assertion inside an
unchanged helper. Both proofs were sound. The evidence lacked the file that showed it.

**Why a block and not the file.** Run against `_59`, whole files came to nine files and 186 KB for every reader;
the blocks are 37 complete tests and 98 KB — a cycle whose proofs were mostly tests it never touched, which is the
honest size of letting the verify see them. It sits in the block every reader shares, which D-163 caches.

**Rejected.** *Flagging it at plan time*, so the author writes the assertion into the change. Deterministic and
cheap, but it makes an author duplicate a sound existing test to satisfy the reader, and misses the helper case,
where the test is in the patch and what it calls is not. *Telling plan authors to assert inside the change*, and
nothing more: the same duplication, as advice. *Handing over every file a proof's test lives in*, changed or not.
A changed file's new lines are in the patch already, and every proof's file whole in every verify reader's
prompt is the cost D-163 worked to take out of a round. *Parsing the test's method out of its file.* That is a
parser per language, and the framework names no language outside a profile; indentation closes a body in every
language a profile declares.

### D-167 — A criterion is shown by an assertion a test makes in the recorded run, not by a property of the run

**Governs:** §4.2, §7.5, §11.2

**Decision.** `CON_12` forbids two kinds of check rather than one: a criterion whose only check is a person
observing something, as before, and one whose check is a property of the recorded run itself rather than an
assertion a test in it makes — how long the whole run or suite took, whether a second run passes in another
mode, with another worker count or on another machine, whether repeated runs are free of flakes. **The line is
who could observe it.** A test that times one operation and asserts it is under two seconds, or runs the code
with two workers and asserts the result, is admissible: the test observes it, and its outcome is recorded. The
spec rules reader is told what the evidence is — one recorded run, each test's name and outcome, the
assertions in the diff, coverage and the build log — so it can block such a criterion at spec. The outcome is
not lost: it stays a wanted outcome in the intent, and the spec's `Out of scope` names who checks it outside the
cycle. The intent interview asks, of an outcome measured over a whole run, whether the person will judge it
themselves.

**Why.** Two cycles of one governed solution wrote "a full Linux run takes under 30 minutes, checked by start and finish
times" and "a run with two workers passes". Both specs passed review clean at round 1: neither criterion is a
person observing, so `CON_12` did not reach them. Only the plan's author found that the evidence records one
serial run of names and outcomes and could show neither. The person was asked four times across two sessions
and chose the same thing both times: take it out of the governed proof and judge it themselves. This encodes
that choice and moves its discovery to the stage that can act on it cheaply.

**Rejected.** *A trap in the spec skill only.* A patch, but a reader blocks only on a rule it can cite, so the
spec stage would still pass the criterion and the plan's author would still be the one to notice. *Recording
what these criteria need, so the evidence can show them* — run durations, or a second run. A duration depends
on the machine: the same code passes on the factory and fails on a laptop, which is a verdict about the
hardware rather than the change. A second run doubles the most expensive step in the cycle for a property a
person can read once. *A spike type for work judged by a measured outcome.* One cycle called itself a spike
and wrote keep-or-abandon into its fixed decisions by hand; one instance is not a pattern, and mining will show
whether it recurs.

### D-166 — A mining sitting may read some of the finished cycles, and records those alone

**Governs:** §15

**Amends D-152:** `sdlc mine record` makes husks of the cycles the proposal file's `## Cycles` lists, and no
others.

**Decision.** `sdlc mine --cycles <id>,<id>` limits a sitting to those finished cycles not mined yet: the
findings that rested on no rule, each cycle's record and the open suggestions are theirs alone, and the rule
counts stay the whole record's. The report prints a `## Cycles` section listing the sitting's cycles — every
finished one when nothing is named — which the skill copies into the proposal file as written. `sdlc mine
record` records the cycles it lists and leaves every other finished one for a later sitting; a file without
the section records every finished cycle, as before. Naming a cycle that is mined already, in flight, or
not there is refused.

**Why.** Mining one governed solution found 2,315 open suggestions across a record never mined, and a first sitting
that reads every finished cycle at once, one reader per cycle and document, would cost several million
tokens. `mine` had no way to take part of the history, so the first sitting was all or nothing.

**Rejected.** *A date, or the n oldest cycles.* The person chose to name them, which also lets a sitting
take related cycles together. *Limiting the rule counts too.* They are counts over the record, and a rule
cited in three cycles is at the bar however many of those this sitting reads. *`mine record --cycles` as
well.* Two places to name the same set would disagree; the proposal file is already what record reads, and
the report writes the list. *Reading the kept report for the list.* Nothing reads a report under `.sdlc/reports/`
back, by design: a stale one would be state a tool trusts. *A cap on suggestions per reader*, which the mining proposed beside
this. The person declined it: D-164 and D-163 took most of what suggestions cost, and a cap would decide
which concerns a reader may raise.

### D-165 — A verdict that concedes on evidence a round already judged goes to remediate without a round

**Governs:** §6

**Amends D-130:** a verdict rewritten in place to answer a blocker is interrogated again unless it now reads
`blocked` on the evidence the last round judged.

**Decision.** `sdlc round prompt <id> verify` refuses to write a round's prompts when `verify.md` reads
`blocked` and the evidence hash is the last verify round's, naming `/sdlc:remediate`. The adjudicator's prompt
and the reconciler's are still written. A verdict claiming a pass on that evidence is interrogated as before,
and the run remediate records changes the evidence, so it gets a full round.

**Why.** One real verify ran a round of every reader, about 1.1M tokens, four minutes after the one
before and on the same evidence. Between them the adjudicator had conceded the blocker — a criterion marked
Met on a helper whose body the evidence did not hold — so the verdict read blocked, and the round could only
confirm what the outcome already decided: the cycle went to remediate, and the blocker was answered by the next
run's evidence. A blocked outcome routes to remediate on the panel whatever a round finds, and remediate works
from the verdict's Not met criteria and the open blockers, neither of which the round could change: every
entry the concession did not touch was copied in place (D-130) and judged on that evidence already.

**Rejected.** *No round whenever the evidence is unchanged*, which the mining proposed. A verdict that answers
a blocker by standing by its claim, and still reads pass, is exactly what a round must judge; refusing it would
let a verdict argue itself past its readers. *Skipping it in the skill alone.* A deterministic condition belongs
to the binary, which refuses before anything is paid for; the skill says why.

### D-164 — A perspective reads a cycle's first verify round, and no later one

**Governs:** §6.5

**Amends D-90:** a perspective judges in a fresh reader at every interrogation but a verify's after the first.

**Decision.** A verify round runs the rules reader, the diff reader and every active perspective while the cycle
has no verify round recorded. Once it has one, a verify round runs the rules and diff readers alone, and
`round prompt` names the perspectives it leaves out. Intent, spec and plan rounds are unchanged.

**Why.** In six cycles of one governed solution the perspective readers at verify used about 4.2M tokens, 31% of every
reader's, and blocked nothing: every blocker at verify was the rules reader's or the diff reader's. A perspective's
suggestion at verify can only become a successor, since the cycle has been built, and the 82 they raised there each
cost the session a disposition. A later verify round re-reads a verdict moved to answer the rules or the diff
reader, so the perspectives' look at the built change and its evidence is taken in the first, once. D-163 had
already cut most of what each one cost; this removes the repeats and the suggestions they bring.

**Rejected.** *No perspective at verify.* It loses the one look each angle gets at the finished change, the
evidence questions §6.5 gives verify. *Only the perspectives whose area the diff touches.* A perspective has no
area to match, and building one is a design of its own for a reader that has not blocked. *The first round of
each run, rather than of the cycle.* A run after a remediate changes the code, but the change answers a rules or
diff finding, which those readers judge again; counting runs would bring the repeats back.

### D-163 — The block a round's readers share is handed over as the system prompt, one reader first, outside the checkout

**Governs:** §2.5, §12

**Amended by D-183.** The binary starts the readers too, as `sdlc round run`; no skill types the launch.

**Amends D-117:** `round prompt` writes the shared block once, as `shared.md`, and the rules reader's and each
perspective's prompt file holds only its own part. **Amends D-118:** those readers are started with
`--append-system-prompt-file shared.md`, the rules reader five seconds before the rest, and every reader is
started from its round's directory rather than from the checkout.

**Decision.** The block every reader of a round opens with — the stack file on a plan, the decisions, the document
above, the spec and the evidence on a verify, the document — goes to the host as the system prompt, and only what
the reader is asked is piped in. The rules reader starts first and the others five seconds later. The diff reader,
the reconciler and the adjudicator are composed apart from that block, so their prompts stay whole. A host with
no way to take a system prompt from a file pipes `shared.md` and the prompt in that order, which is the same bytes
one file held before. **Every reader — these, the reconciler, the adjudicator, `mine`'s — is started from a
directory outside the repository**, the round's own where it has one.

**Why.** Mining one governed solution's sessions found every reader writing about its whole prompt to the cache and reading
back 0.5–2k tokens. D-117 put the shared block first so a host could cache it, but caching is per marked point: the
host marks the end of the system prompt and the end of the message, and a prefix inside one piped message is never
an entry of its own. Measured on one real plan round, four readers, prompts of 40–60 KB sharing their first
36 KB, nothing collected:

| How the readers were started | Each perspective: written to the cache / read from it | Round |
|---|---|---|
| whole prompt piped, all at once (as before) | ~17,000 / 535 tokens | $0.66 |
| whole prompt piped, the rules reader 20 s first | ~15,300 / 2,197 | $0.63 |
| shared block as system prompt, all at once | ~17,000 / 544 | $0.67 |
| shared block as system prompt, the rules reader 5 s first | ~2,600 / 14,888 | $0.33 |

Neither change saves anything alone; together they halve the round. A verify round, whose shared evidence is larger,
should save more. The rules reader was run four times each way to see whether where the block sits changes the
judgement: every run cited the same rule on the same section, and the one blocker among them was about a criterion
the other arrangement raised as a suggestion, which is the variance a second reading already has.

Running the arrangement from the solution's checkout, as the skills did, showed each reader writing about 5,200
tokens more than the same run from an empty directory. A two-word prompt measured it: 8,231 tokens from the
checkout, 3,385 from the round's directory. The difference is what the host knows about the checkout — the
project's memory, the notes earlier sessions kept about the solution, and its git status and latest commit
messages. That is the author's context the fresh process exists to leave out (D-58), and every reader paid for it.

**Rejected.** *Staggering alone*, which the mining proposed: measured, it saves 1.7k tokens a reader. *Asking the
host for a cache point inside the message.* `claude -p` reads a piped prompt as one block, and the binary never
starts a reader (D-46). *Putting the constraints in the shared block too*, to cache the rules reader's part: a
perspective would be handed the rule set and judge differently (D-117). *A check in `round collect` that the reader
was handed `shared.md`.* Its own part is often most of a rules reader's prompt, so no token count tells the two
apart reliably; a skill from an older release driving this binary is what the session-start warning already says
(D-131), and the other way round the host refuses to start without the file. *Turning the memory off with a
setting.* It took 8,231 to about 5,000 and left the git status in; it is one host's switch, where starting
outside the checkout works on every host. *`--bare`*, which drops all of it: it takes only an API key, so a
person signed in to a subscription could not run a round.

### D-162 — The binary copies what a person or session decided, and says what has merged

**Governs:** §5.2, §6.1, §10.3, §15.2

**Amended by D-181.** `draft approval --accept/--decline` are retired: deviations are accepted by merging the pull
request they lead.

**Amends D-117:** `round collect` settles the earlier findings the session names. **Amends D-144:** `sdlc branch
<id> build` finds a plan on an admission branch, and in a sandbox only when there is nothing to admit it to.
**Amends D-156:** the deviation answers a person gives can be drafted in. **Amends D-77:** `draft solution` moves
the approval and the coverage floor as well as the standard.

**Decision.**

- **`round collect --answered <ids> --withdrawn <ids>`** copies each named finding from the ledger word for word,
  with only its disposition moved. Which disposition is still the session's (D-49), and anything unnamed stays open.
  It refuses an id not open on the document, one a reader raised again, and one named both ways.
- **`draft approval --accept <ids> --decline <ids> --note <why>`** drafts the person's answers to deviations in. One
  note covers every decline; any deviation not named stays unanswered; the rename is still the person's act.
- **`draft solution --approval required|none --coverage-floor <percent>`** moves those keys and says so.
- **The approval rename is printed with absolute paths**, once for bash and once for PowerShell, so it works from any
  directory and from the main checkout when the draft is in a worktree.
- **`sdlc branch <id> build` finds the plan on a slicing's admission branch.** A plan only in a sandbox is refused,
  naming `sdlc admit`, unless the solution has no integration branch, which is when admit itself says to build from
  the sandbox. The build skill switches branch before it asks the gate.
- **`sdlc tidy`** prints the removal of every worktree and local branch whose work has reached the integration
  branch: a plan branch once its plan is there, another cycle branch once its verification passes there, a slicing
  or a sandbox once every cycle it changed is, every branch of an abandoned cycle. It runs nothing, removes a worktree
  without `--force`, and leaves remote branches alone.
- **A status panel offers `sdlc tidy`, not a pull request, once the cycle's verification passes on the integration
  branch.**
- **A suggestion id recorded twice names where each was raised**, and the usual cause: two branches of one cycle each
  numbering past the ledger they started from.

**Why.** Mining one governed solution's sessions found agents doing by hand what is a lookup. To settle earlier findings
they wrote `settle.py` and `round.sh` scripts, which crashed, mismatched entries and were refused for retyping, and
one deleted findings with a filter the binary cannot tell from settling them. Placing approvals failed for the person:
"cannot stat" twice because the draft was in a sandbox worktree and the rename was relative to the root, a PowerShell
rename pasted into bash, and "give me the mv command" five or six times. An agent's `sed` left two `approval:` keys.
The person switched to `approval: none` the day after, which reads as tiredness with placing approvals rather than a
judgement against them. Building from an admission of several cycles needed a hand-made branch, while admit's own
refusal promised building from the sandbox worked. One cleanup removed twelve worktrees and fifteen branches by hand,
because after a squash merge git calls every branch unmerged. And the panel kept offering `/sdlc:pr` after the merge.

**Rejected.** *`round collect` writing every unraised finding with a blank disposition for the session to fill.* A
blank would need a refusal of its own, which changes how a round blocks, and silence keeping a finding open (D-49)
already covers what is left unnamed. *Building straight from a sandbox whenever its plan is there.* A sandbox is
planned in and never merged (D-144), so it would skip the admission and its pull request. *One rename line for both
shells.* The overwriting flag is `-f` in one and `-Force` in the other. *A repeated `--decline` with a note each.* The
command line keeps one value per option; a second reason is an edit to the note, which the person can make.
*Numbering suggestions per document so two branches cannot collide.* It changes an id other files parse, and the
collision has happened once; the refusal now says where both were raised and what to do.

### D-161 — The adjudicator reads the coverage, evidence git would drop breaks the chain, and a new run retires a blocked verdict

**Governs:** §4.5, §6

**Amended by D-185.** A pass is retired the same way with `--retire-pass`, when a person asked for a change to a
cycle that passed.

**Amends D-92:** the verify round's evidence hash covers the coverage summary too. **Amends D-32:** the
Azure DevOps pull-request path has run.

**Decision.**

- **Every verify reader, the adjudicator included, is handed `coverage.json`**, with the rates and the floors
  `verify-chain` holds them to worked out by the binary. A run that recorded none is said to have none. The
  verify round's evidence hash covers the file, because it can be recorded again without the test summary; a
  round recorded before is recomputed without it.
- **The cycles directory's ignore file keeps what the chain reads**: `!/*/evidence/tests.json`, `coverage.json`,
  `base.sha` and `head.sha`, which a deeper file's pattern does over the repository's own. **`verify-chain` checks
  that git commits the evidence**, and names the file and how to find the pattern when it does not.
- **`sdlc evidence` retires a blocked `verify.md`** once the run is recorded, and says so. Any other verdict still
  refuses the recording, and a refused recording leaves a blocked one where it was.
- **One fence around the whole of an adjudicator's answer is taken off.** Prose beside it is still refused.
- **A plan round's areas are checked before the readers run**, by `sdlc round prompt`, as well as when it is recorded.
- **`sdlc evidence check` searches every recorded file**, the test summary and the two commits included, and
  treats `coverage_floor` as the evidence's own name.
- **A status panel names at most two ready or stuck successors whichever cycle it is about** (D-125). Past two it
  names those its own cycle's merge brought and counts the rest.

**Why.** Mining one governed solution's last six cycles for the framework rather than the solution. Coverage: §4.5 said
`verify` reads the coverage, the prompt never carried it, and a cycle whose criterion was the whole-codebase rate
at or above the floor could meet it only by a deviation narrowing it. Its evidence said 91.9% against 80%. The same
solution's Visual Studio ignore file matched `coverage*.json`, so two cycles merged with no coverage committed: the
local check read the working tree and passed, and the pipeline's checkout had none. The blocked verdict: three
remediations deleted `verify.md` by hand, each told to by a refusal that came at the end of a 12 to 50 minute run.
The rest are smaller. A fenced verdict cost a rerun of the largest prompt the framework sends. Two plan rounds ran
the whole panel and were refused at record time for a listing. Every verdict listed its platform and its commits as
cited from nowhere. Seven unrelated successors stood on every panel.

**Why a blocked verdict, and only that one.** A new run under a blocked verdict is what remediation is: the verdict
asked for the fix the run measures, and the next verify replaces it. Under a pass, a new run is something else
(a conflict resolved, a rebuild), and refusing it is still what keeps a finished-looking verdict from citing gone
evidence. The findings rounds and git keep the retired one.

**Rejected.** *Narrowing the `sdlc init` refusal to a segment whose command is `sdlc`.* It refused pull-request
bodies and a search that only mentioned the words, but `bash -c "sdlc init"` is a segment whose command is `bash`.
The hook's rule is that a false refusal costs a rephrasing and a miss costs the guarantee, so the refusal now says
how to pass such text instead. *Refusing an ignored file in `sdlc evidence`.* By then the files are written, and the
chain is where the pull request is held. *A marker that quiets the turn-end hook while a test run is going.* The
host already lets the second turn end through. The message now says the run clears it.

### D-160 — No artifact declares a format version

**Governs:** §4.1, §5.2, §6.1

**Amends D-31:** the envelope is one key, `cycle`, and the `## Open` section. **Amends D-131:** the
release a round records is the only version a cycle's files carry.

**Decision.** Nothing writes `framework_version` any more: not the planning documents, not a verify, not
an approval or an abandonment, not a findings round, not `tests.json`. The schema stops requiring it. A file
written before 0.43.0 still carries it and is read as it stands: the schema accepts it as a retired key, an
approval or a summary ignores it, and a findings round keeps it so the round's hash still verifies. `sdlc
version` prints two numbers, the binary's and the plugin's.

**Why.** It was `1.0.0` on every file from the first cycle, and nothing read it. The schema checked that it
was present, and the ledger copied it forward. The format did move under it — rounds went from a file each
to one ledger per document (D-107), and a citation from a string to a line of its own (D-63) — and each time
the move was made readable by the binary and the number stayed put, so it never told a reader anything. On
one governed solution it was read as the framework's release, which is what the name says, and was never true; D-131
added `release` to a round because of exactly that misreading. A field that misleads the one person who reads
it, and that no code reads, is the decoration D-31 forbids in the body.

**Why a retired key rather than a rewrite.** An approval hashes the planning documents and a round anchors
them, so stripping the key from a finished cycle would unsign it. Tolerating one known key costs a line; a
migration over signed files is the thing D-93's rejected list already declined.

**Rejected.**

- *Making it real: renaming it `format_version`, moving it now, and refusing a format a reader does not know.*
  Every format change so far was absorbed by the binary reading both shapes, and that is how a person upgrades
  with cycles in flight. A refusal on a number would have stopped each of those upgrades for no reader's
  benefit.
- *Moving it with the release.* That is `release`, which a round already carries (D-131).
- *Keeping it and documenting it better.* The documentation was already right, in three places, and it was
  still read as the release.

### D-159 — A green build verifies itself, and remediation goes round on its own until it passes or needs a person

**Governs:** §6, §15

**Amended by D-178 and D-179.** The build goes on through remediation to the pull request in a process of its own,
with no check-in every fourth pass, and a stop allows one different approach before it escalates.

**Amends D-66:** the stop rules are unchanged; the loop is driven by `remediate` rather than by a person typing
each pass, and it checks in every fourth pass.

**Decision.**

- **`build` runs `verify` on a green build**, in the same hand-back. A red build still stops there.
- **`remediate` runs the loop**: a pass, its evidence, then `verify` — whose adjudicator is a fresh process, as
  ever (D-109) — then `sdlc pr-ready`. It goes on while the outcome is `blocked` and the passes are making
  progress, and stops on `pass` or `escalated`.
- **It checks in every fourth pass of a run**: what the passes closed, what is open, and whether to keep going,
  with a word that a new session is worth it. Nothing stops on the number.
- **A person still starts remediation.** `verify` closes on *fix it* and never remediates on its own; the step is
  the person's, and what it no longer asks of them is to come back between passes.

**Why.** Between a green build and its verify, and between a remediation pass and its re-verify, a person was
asked to decide something with one possible answer. Each pass cost two sessions and two commands, and what the
person added at those stops was *yes, go on*. The rule that decides whether to go on was already mechanical:
D-66's progress, regression and stall, read by `pr-ready`.

**Why it keeps the separation.** D-01 is about who judges, not who starts the judging. The verdict is written by
an adjudicator in a fresh process that never saw the build or the fix, from the evidence alone, and the session
that wrote the code starts it and reads what it returns, exactly as `batch-build` already did unattended. The
session never edits `verify.md`, and `refine` never runs on one.

**Why a check-in and not a ceiling.** D-66 rejected a ceiling as a number that gets argued about instead of the
rule that actually stops the loop, and accepted a tail risk: a loop that closes one finding while opening another
satisfies *strictly reduces* on alternate passes and never ends. While a person turned the crank, their patience
caught that. The check-in puts them back in front of a long loop without stopping one that is working.

**Rejected.** *Remediating automatically after a blocked verify* — the person chose remediation as a step of their
own, and a blocked verdict is the moment they may want to read it first. *A ceiling behind the check-in* — the
same argument D-66 lost. *Verifying in the remediating session* — the self-grading D-109 removed.

### D-158 — The cycle a person walks is seven steps, and every hand-back offers the next in words

**Governs:** §3, §14, §15

**Superseded in part by D-182 and D-178.** Five steps, and no hand-back names a new session: the build runs in a
process of its own.

**Amends D-122:** the new session is named once, before the build. **Amends D-142:** `batch-plan` is `to-plan`,
takes one cycle or every one, and picks a cycle up wherever its planning stopped.

**Decision.**

- **Seven steps are the cycle**: begin an intent, take it to plan, steer, approve, build (which verifies),
  remediate, and open the pull request. The guides and the cheat sheet walk those; the rest are run by them or
  come after a cycle, and are documented in the skills reference.
- **`to-plan` is the step after the intent**, for one cycle or every one the branch carries. `sdlc cycles --here
  --for to-plan` reads what is ready: an intent, a plan not yet clean, no standing approval. It finishes whichever
  loop is open, then the spec, then the plan, and hands back once.
- **The panel names the step a person takes.** Before the gate its next line is `to-plan`, with why — never
  `interrogate` or `refine`, which each stage runs inside its own loop (D-29).
- **Every hand-back closes with one plain offer** — *take it to plan*, *build it*, *fix it*, *open the pull
  request* — with the slash form beside it, so a person can carry on in a sentence on every host.
- **The agent drafts the approval** at the plan's hand-back, and gives the path and the rename. Drafting is not
  placing; the rename stays the person's (§5.3).
- **The new session is named once**, at that hand-back: the build reads the code and is worth starting clean, and
  the planning chain is short enough to stay where it started.

**Why.** One ordinary cycle cost about seven sessions and seven typed commands, with the panel pointing at the
loop's machinery and every stage asking for a new session. Most of the stops asked a person nothing, and the
commands were ones they had to look up. A process meant to facilitate read as ceremony, and the twenty-one skills
were more than anyone could hold in mind.

**Why not hide the internal skills.** Claude Code can keep a skill out of the slash menu, or out of the model's
reach, through frontmatter; the Agent Plugins hosts start every skill by matching a sentence and have no slash
form. Hiding them would make the experience differ by host because the skills differed, which is the one
difference this framework does not allow (D-46). The surface shrinks in what the guides walk and the hand-backs
offer, which every host reads alike.

**Rejected.** *Hiding skills by host-specific frontmatter*, above. *A new skill beside `batch-plan`* — two ways to
do one thing. *Renaming it `plan`* — it reads better, and collides with the single stage of that name. *Chaining
the intent into the plan* — the person deciding the intent is right is the human-in-the-loop point. *Naming a new
session at every stage* — D-122's reason holds for the build; at every stage it read as ceremony.

### D-157 — Above the solution's coverage floor the codebase need not hold its baseline, and a person moves the floor

**Governs:** §4.5, §8.3, §18

**Narrows D-103:** the changed-line floor is unchanged; the whole-codebase baseline binds only under a floor the
solution declares.

**Decision.**

- **`coverage_floor` in `solution.md`**, a whole percentage, 80% when absent. `verify-chain` passes the
  whole-codebase check when the rate is at or above it, or, under it, no lower than the baseline. A document that
  cannot be read is no floor, so "could not tell" reads as the stricter check.
- **The baseline follows the rate whenever the check holds.** `sdlc evidence` writes the new rate back at or
  above the floor as well as when it held the baseline, so the baseline is the last rate a merged cycle
  recorded, not the highest one ever reached. Under the floor it still only rises.
- **The floor is read as it stands**, by `verify-chain` from the working tree and by `sdlc evidence` when it
  records, as the approval is. Only a person writes the file, so a cycle cannot lower the bar it is held to,
  and a person lowering it answers a fall without the evidence being recorded again.
- **The wording says the baseline is not a target.** The refusal names the floor and the baseline, says the
  baseline is the last recorded rate, and says to find what fell before writing tests for it — naming a change
  in how coverage is measured, which moves every figure at once — and that the floor is a person's to move.
  The build skill says the same, and says never to report the baseline as something the build is aiming for.

**Why.** A real cycle, `20261110_2348_02`, passed every test and was refused for coverage for most of a day.
Its baseline was 98.9%: about twenty uncovered lines in 1,920, and D-103 allowed no slack below it, so the
better the codebase had been covered the less room a cycle had. The cycle was the first to start two web hosts
in one test process, under which the coverage tool's default dynamic mode dropped counts: 71.1% on a branch
whose static measurement was 90.6%, against `development`'s 91.2% static. No test could close a gap in how the
figure was measured, the baseline was read at the base commit so the cycle could not move it, and nothing let a
person move it either. The agent spent six hours and several two-hour runs chasing it, the refusal's own wording
— *"something stopped running code it ran before"* — pointing it at missing tests, and the person was shown 98.9%
so often they asked who had set the target. Nobody had.

**Why a floor and not a tolerance.** A tolerance below the highest rate still leaves a high codebase the least
room, and still refuses any change to how coverage is measured. A floor says where the codebase stops needing
the ratchet, which is the question a team can answer.

**Why the ratchet stays under the floor.** That is where D-103's reason for it lives: an adopted solution
climbing from a low rate, where a deleted or weakened test is the risk. Above the floor a deleted test is still
in the diff the verify readers judge; the arithmetic no longer catches it, and that is the trade.

**Why 80%.** It sits under what a well-covered solution measures and over where an adopted one starts, so the
first is not refused for drifting a point and the second keeps its ratchet while it climbs. Below the floor
nothing changes, so no solution is refused on the upgrade that would have passed before.

**Rejected.**

- *A per-cycle acceptance of a coverage fall, as a deviation.* A deviation is defined by the approved text it
  quotes (D-156), and a coverage figure quotes none; a new kind would blur what a deviation is. A new entry in
  `approval.md` would be per-cycle and exact, at the cost of a new ledger shape. The floor is already a person's
  signature, in a file only a person writes, and lowering it for one cycle and raising it after is two renames.
- *A fixed floor replacing the baseline.* What the person first asked for, and what D-103 rejected for an adopted
  solution: one at 40% would be refused every cycle until somebody paid down a backlog no cycle made.
- *A tolerance on the baseline.* See above.
- *Letting a cycle re-measure the baseline when it changes how coverage is measured.* A cycle would lower the bar
  it is measured against. A person may re-measure the integration branch in a pull request of its own.
- *Reading an absent key as no floor, as D-53 has every other added key keep the old behaviour.* The old
  behaviour is the defect. Nothing passes under the old behaviour that fails under this one, so no solution is
  surprised by a refusal.

### D-156 — A build that cannot follow the approved text records a deviation, and a person signs each one


**Governs:** §5.2, §6.3, §6.4, §10.3

**Revisited by D-181.** Deviations are accepted by merging the pull request they lead, not answered in the ledger
first; a change the person asks for is a `Changed:` line on the entry. **And by D-179:** a criterion deviation is
no longer the build's to make. The ledger's `deviations` value stays for a reopen's taking-in.

**Amended by D-176.** The undeclared deviation it blocks is a finding under `CON_25`, which forbids it in any file,
and a `decision` deviation in force is a declared departure under `CON_27`.

**Amended by D-162**, then **retired by D-181.** `draft approval --accept` and `--decline --note` drafted the person's answers in;
deviations are now accepted at the pull request, and a change is asked for in words.

**Amended by D-180.** A choice the plan left open is recorded beside the deviations, as a `choice`: it departs from
no approved text, so it is never leave and never a deviation in force.

**Narrows D-19:** a reopen is for a plan wrong about *what* the cycle delivers; a build that has to change *how*,
or narrow a criterion, deviates instead. **Extends D-65** to deviations, **D-66**'s escalation, and **D-123**: an
accepted deviation travels with the code. **Keeps D-27:** nothing is waived.

**Decision.**

- **A deviation replaces the approved text a blocker was measured against, and a person signs the replacement.**
  Build and remediate record one in the cycle's `deviations.md` when the approved text cannot be followed —
  a file the plan did not declare, a step that cannot be done, a test that has to change, a criterion no finite
  proof meets, a decision the work cannot keep. Verify never records one: it verifies.
- **It is defined by what it quotes.** Each quotes, word for word, the approved text it departs from, and the
  quote decides its kind: `plan` and `proof` quote `plan.md`, `criterion` quotes `spec.md` and may only narrow
  — what it drops becomes a successor once accepted — and `decision` quotes `decisions.md`. Nothing quoted means
  nothing deviated from, so a choice the plan left open is never one. It never touches the intent, never widens,
  and never takes a file another open cycle claims. The binary checks the quote, the kind and the claim.
- **Every verify reader reads them.** One in force replaces the text it quotes; a declined one replaces nothing.
  A change departing from the plan with no deviation in force describing it is an undeclared deviation, blocked
  under `CON_07.2`.
- **The person answers each one with the same drafter.** On an approved cycle with unanswered deviations,
  `sdlc draft approval <id>` drafts a `deviations` entry listing each with its hash, `accepted: false` and
  `note: ""`. True accepts; false with a note declines, the note its reason; false with none is not reviewed.
  The entry sits beside the approval and never stands in its place, so the gate still reads the approval's hashes.
  Under `approval: none` every deviation is accepted and the pull request is the review.
- **A decline means redo.** Remediate redoes that part from the note, and a second attempt names the one it
  replaces. A reopen stays a separate act, refused until every deviation is answered: it folds the accepted ones
  into the amended plan and gives the declined ones as its reason. Answers from before the approval that stands
  are history, kept for mining and checked no more.
- **The pull request waits on them.** The check refuses a deviation that is unsound or unanswered, and a declined
  one the latest verify predates.
- **The third circle escalates.** Three deviations bending the same approved text while the verification still
  blocks is the loop going round (D-65's halt), and the cycle escalates to a person. It is not a cap.
- **Mining counts them** per cycle, and tallies the rules their blockers named.

**Why.** The latest reopen in one governed solution came after every fix in 0.36–0.39, and its reason ended *"Nothing in the
intent or the spec changes."* The build had needed one undeclared file and done four things the plan did not
describe, and the reopen existed only to make the plan say so: re-interrogation, a fresh approval and a plan-only
pull request, with no decision in any of it. Of eleven reopens on record, four were the build learning how the
platform or the code really behaves. A deviation keeps the build moving unattended, writes down where it bent
the approved text, and asks the person once, before the merge — near the loop rather than in it.

**Rejected.**

- *Letting a blocker through when it points at a cycle that will answer it.* A waiver with an IOU: code would
  merge carrying a claim the record knows is false (D-27).
- *Stopping at every blocker to ask the person for a remedy.* More interruption than the reopens it replaced;
  remediate already fixes most verify blockers alone.
- *A `--deviations` flag on the drafter, or Y/N marks.* The drafter already reads where the cycle stands, and a
  true or false is the easiest thing in YAML to edit by hand.
- *Checkboxes in the ledger's body.* The body is free text the binary has never read; the answers belong in the
  frontmatter beside the hashes that hold them.
- *An eighth file only a person writes.* The signature is already protected where every other one is; the
  deviations themselves need no protection, because each answer holds the hash of the text it answered.
- *An amended-plan pull request per accepted deviation.* D-123 sends a reopen back by its own pull request
  because the approval on the integration branch is withdrawn; a deviation withdraws nothing.
- *A threshold on how many deviations a cycle may record.* A number picked by judgement; the quote rule keeps
  the list to bends of approved text, and mining reads the count as a signal.

### D-155 — The solution's agent file points at the list of files only a person writes, and holds no copy of it

**Governs:** §9

**Narrows §9's account of `AGENTS.md`**, which already keeps out anything that goes stale.

**Decision.** The `AGENTS.md` adoption writes says that some files are a person's to write and every agent write to
them is denied, that `.sdlc/README.md` lists them, and that the denial names the `sdlc` command that prints what
belongs in one. It names no count and lists no file.

**Why.** Adoption writes `AGENTS.md` once, and an upgrade may not touch it (D-133), so whatever it says is fixed at
the release that adopted. One governed solution's said six files after 0.39.0 made it seven, and only a cycle could correct
it. `.sdlc/README.md` is rewritten by every release and held to the hook's list by the suite, so it is right
wherever the agent file points at it. Nothing is lost at the moment of a write: the denial already names the
command for the file it refused.

**Rejected.**

- *Letting an upgrade rewrite the paragraph in `AGENTS.md`.* It would need a region of the team's file marked as
  the framework's, merged in update mode and compared by the upgrade check: machinery to keep a copy current,
  where pointing at the original leaves nothing to keep.
- *Keeping the list for an agent to read up front.* An agent learns the list before it tries a write either way,
  from the README the file points at; the copy only ever adds a way to be wrong.

### D-154 — Outside a pipeline's steps, an upgrade takes each section from the base or the release on its own

**Governs:** §9

**Amends D-133**, whose pipeline comparison took everything outside the step lists from one side, whole.

**Decision.** The upgrade check compares what lies outside a pipeline's step lists as **sections**: a key and every
line under it. A key with a step list beneath it is a container, whose own line is one section and whose keys are
sections in turn, so a job's pool is a section and the job around it another. Each section must be what this
release writes or what the base had, absent counting as a value on either side, so a section the release added
may be left out and one it dropped may be kept. With no base copy, outside the steps is still the release's whole.
The refusal names the section. `sdlc doctor`, where it tells a person to run `sdlc factory`, first names a pool of
the file's own that the rewrite would replace, and says to put it back with any step of the team's own.

**Why.** 0.38's factory dropped its schedule and gained a parameter. One governed solution's factory runs on its own pool,
whose agents carry the browsers, so no file passed: the release's frame moved its pool to a hosted agent and the
base's kept the schedule. D-133 had already rejected comparing a pipeline as text for this reason and given the
steps their own rule; the frame was left whole and met the same case one release later. Doctor's remedy, run
`sdlc factory` and commit, would have removed the pool and the feed sign-in without a word.

**What it lets through.** A team may keep a section the release meant to change, the old schedule beside the new
parameter. That is the team's own frame carried over, as a step of its own is, and doctor still names a factory on
a schedule a problem.

**Rejected.**

- *Declaring the factory's pool in the solution, for `sdlc factory` to write.* Right for the pool, and silent on
  the next section a team changes.
- *Letting the pool alone differ.* The same rule as sections, with a list of which keys count to keep current.
- *Naming every step of the file's own in doctor's remedy.* Without the base, an older release's step looks like
  a team's, and doctor would tell a person to keep the Operate step D-143 removed.

### D-153 — Mining answers a suggestion by taking it further, declining it, or ignoring it, and only an ignored one is tallied

**Governs:** §15

**Revised by D-209.** A fourth answer, covered, names the rule, decision, successor or file that already handles a suggestion, checked when recorded, and a covered concern leaves the tally.

**Extends D-152**, whose ledger gains the tally, **and D-112**, whose accounting for every item now covers the
open suggestions. **Leaves D-115 standing**: what became of a suggestion inside a cycle is still read from where
a person wrote it.

**Decision.** `sdlc mine` lists the open suggestions of every finished cycle not yet mined, as `<cycle>/<id>`,
and the concerns earlier sittings ignored with the cycles each was ignored in. Mining answers each suggestion
one of three ways. **Taken further**, it becomes a successor and lives on as that file and then a cycle.
**Declined**, it is a decision a person stands behind, written under `## Declined` with its reason and kept in
the sitting. **Ignored** — nothing to do and nothing to decide — it is written under `## Ignored` as its concern
and the cycles it was ignored in, and `sdlc mine record` adds that to the ledger's `ignored` tally: no reason, no
decision, and nothing `sdlc suggestions` shows as declined. The tally is by concern, not id, since the same
concern has a new id in every cycle; the skill words an ignored suggestion as the report's earlier gist when it
is one, so the count grows. **A concern ignored in three cycles is at the bar**: the report and the recorded
sitting say so, and the next sitting proposes it, takes it further, or declines it. The bar is the skill's to
keep; nothing refuses.

**Why.** The person wanted declining kept for what was actually decided against, and a way to let a suggestion
go without recording it as a decision. Declined suggestions keep their reason and successors keep their text,
so an ignored one was the only answer that left nothing once its folder was deleted — and a concern ignored
once per cycle, its folder gone each time, would never be seen to recur.

**Rejected.**

- *Recording nothing for an ignored suggestion.* A concern ignored cycle after cycle would never reach the bar.
- *Keeping the cycle folders so the counts survive.* D-152 weighed it; the folders were 21 MB four cycles in,
  and the same concern still needs matching by gist across cycles.
- *A record of every suggestion's outcome in the ledger.* A decline and a successor already live somewhere; a
  second copy is one to drift.
- *An ignore counted as a watched concern.* Watch holds what mining saw in the findings; mixing the two would
  hide which concerns were let go and which were noticed.
- *A bare `## Declined` line as an ignore.* Declining and ignoring would share a section and differ by a reason
  somebody forgot to write.

### D-152 — A mined cycle is a husk: the ledger keeps what later mining needs, and a person deletes its folder

**Governs:** §3.1, §5.3, §15

**Amended by D-166.** A sitting may be limited to named cycles, and only those become husks.

**Extends D-104 and D-112** — mining answers every item, now with `successor`, `watch` and `declined` among the
answers — **D-146**, whose recorded abandonment is mined like any other cycle, **D-125 and D-145**, whose readiness
reads the ledger, and **D-69**, whose three-cycle count reads it too. **Leaves D-45 standing**: a husk leaves only
through a pull request, and the one the check admits without a cycle is mining's.

**Decision.** Once the person has renamed a sitting's drafts into place, `sdlc mine record <file>` records it in
`.sdlc/mined.json`, a file the binary writes and the hook denies to every agent, as it does a findings round. Each
cycle that is **finished** — its verify passed, or a person abandoned it — and **merged** — its folder is on the
integration branch — becomes a **husk**, recorded with the last commit there that touched its folder, the files its
plan declared and its change touched, every rule its findings cited, the areas its plan proposed, its rounds,
reopens and verdicts. The sitting records what the person accepted, the suggestions declined with why under `##
Declined`, and the concerns watched below the bar under `## Watch`, each with the cycles it was seen in. It
refuses while a draft is still beside its file, and **deletes nothing**: it prints the deletion of the husks'
folders, on a branch of their own, for the person to run. A cycle mined on its own branch before its pull request
is not merged yet, and is mined again at the next sitting. A suggestion worth doing becomes a successor of the cycle
it came from, its outcome and why copied in, since that cycle's folder is about to go. **What reads a cycle's folder
reads the ledger once it is gone**: a rule's count toward three cycles, the area replay and its proposals, and
whether a successor or a parked cycle waiting on it is ready. The husk is deleted outright — no stub.

**Why.** The person wanted cycles consumed rather than kept forever: the context they hold lives in git history,
not in the working tree, and one governed solution's cycles directory had reached 21 MB four cycles in, 19 MB of it one
cycle's rounds. The argument for keeping them was that later mining reads them; the ledger keeps exactly what it
reads, and the merge commit recovers the rest.

**Rejected.**

- *Keeping cycles for their context.* The context is in git; the ledger says where.
- *A stub left in the folder* — the approval and a summary. A file that exists to be skimmed and ignored.
- *Mining one cycle at a time.* The three-cycle bar cannot be seen from inside one cycle.
- *Deleting before the merge.* The pull request would carry no governed cycle (D-45).
- *The binary deleting the folder.* Deleting is a person's act, as throwing a sandbox away is (D-146).
- *Trusting git alone for the counts.* A count read from history on every run is slow and reads branches nobody
  merged; the ledger holds what merged.
- *Leaving a husk's deletion to an ordinary cycle's pull request.* It would carry another cycle's folder, which
  only that cycle's pull request may.

### D-151 — A reader gets every headline, and in full only the entries in the areas its stage touches

**Governs:** §6.5, §15

**Extends D-139**, which handed every stage the decision record whole; **leaves D-58 unchanged**: what a reader
judges is still decided by the binary's prompt, not the reader.

**Decision.** Where a solution has areas (D-150), each stage's view of the decisions and of this solution's own
rules is narrowed. **The intent and the spec touch no area**, because the intent is the product owner's,
business-led, and the spec QA's; **the plan touches the areas its declared files fall in**, and the build reads the
same; **a verification touches the areas of the files the change actually touched**. An entry with no area, or one
in an area the stage touches, reaches it in full — `Instead of` for a reader, every clause for an author — and every
other entry is rendered by its headline. **A solution rule is narrowed only from the plan on**: before it no file is
declared, so a rule applying to specs and tagged with an area would never reach a spec in full. The framework's
global rules and the stack rules are never narrowed. **It fails open**: no areas, an entry naming no area, an entry
whose areas are all undefined or cover no file — each reaches every reader in full. An author asks for one entry
with `sdlc decisions show` or `sdlc constraints show`; a reader, which runs with no tools, is told to raise a finding
naming the entry if the document reaches one anyway. `sdlc decisions --for <stage> --cycle <id>` and `sdlc
constraints --for <stage> --cycle <id>` give the same view to an author.

**Why.** The person wanted readers handed what they need rather than everything, and the record to stay worth
reading as mining makes it grow; and decided the intent stays business-led and names no area, with the plan the
first place areas are known. Readers judging against only what they are shown is the risk, and was accepted with
every headline as the safety net: no reader is unaware an entry exists.

**Rejected.**

- *Full bodies for every reader, narrowing only authors.* Safer, and saves little of what readers cost; the person
  chose to narrow readers.
- *Narrowing rules at the intent and spec.* Would quietly drop a spec rule tagged with an area.
- *The intent naming its areas.* The intent is the business case; the plan is the first technical document.
- *Telling a reader to run `sdlc decisions show`.* It has no tools.

### D-150 — Areas: a person's file of names for sets of files, carried by rules and decisions, named by plans

**Governs:** §5.3, §8, §15

**Extends D-104** — mining drafts a fourth file — **and D-115** — the suggestions ledger holds a kind no reader
raises.

**Decision.** `.sdlc/areas.md` is the **seventh file only a person writes**: each area a heading, a `Files:` line of
globs and an `Is:` line. A glob is small enough to predict — `*` within a folder, `**` across folders, a glob with no
slash matches a file name anywhere, one ending `/` is everything under it. A decision or a solution rule carries
the names of the areas it applies to on an `Areas:` line; the globs live only in the area file, and which files and
entries an area covers is worked out by `sdlc areas` and never stored. **A solution starts with none, and none
narrows nothing.** **Names come from the plan**: a plan of a cycle opened since this release has an `## Areas`
section, and its round refuses a declared file that is in no defined area, not listed under `- new <name>:`, and not
listed under `- none:`. Each proposed name is recorded in the suggestions ledger as an area suggestion, raised by the
plan rather than a reader; one the plan stops naming is withdrawn; `steer` never takes one in, and a `taking in`
line naming one accepts nothing. **Mining proposes an area once three cycles' plans name it** — one is an instance,
two a coincidence, three a pattern — and the report replays every plan against each area so a proposal can be
judged on whether it would ever narrow anything. `sdlc draft mining` takes `## Areas` headings — `add`, `rename`,
`merge … into`, `remove`, `files`, `tag` — and writes `areas.draft.md`, carrying a rename, merge or remove onto every
entry naming the area, and refusing a draft in which an entry names an area nobody defines. An area may be removed,
unlike a rule or a decision: nothing cites an area's name, and its entries become global. **An area whose globs
cover no file stops every round** until it is fixed, because its entries would otherwise quietly reach nobody in
full. The perspectives' unread `areas:` field became `switches-on:` (D-148), so "area" has this one meaning.

**Why.** Mining makes the record grow, and every reader was handed all of it. The person wanted entries scoped so a
reader gets what it needs, chose tags over a single category, then file globs over a taxonomy, a file of its own
drafted and renamed into place, names built up from the cycles rather than seeded at adoption, and three cycles as
the bar for a new one.

**Rejected.**

- *A single category per entry.* An outbox rule belongs to persistence and to messaging.
- *A fixed framework taxonomy* — backend, database, infrastructure, frontend. Somebody files every entry by judgement,
  and a misfiled rule is a silent hole in the gate.
- *Free-form tags with no vocabulary.* `db`, `database` and `persistence` drift apart and hide entries silently.
- *Areas chosen by the model.* One left out is a reader gone blind; areas are worked out from files.
- *The vocabulary in `techstack.md`.* Considered first; what areas exist is not a stack choice.
- *A directory of decisions per area.* An entry in two areas is copied or misfiled, every rename moves entries
  between files, and the globs are restated beside rules and decisions alike. `sdlc decisions --area` is the
  per-area view.
- *A third file mapping entries to areas.* A second copy of what the entries carry.
- *Ids behind area names, or aliases.* A second name to keep in step with the first.
- *Seeding areas at adoption.* Empty is safe, and names drawn from evidence beat names guessed on day one.
- *Taking an area suggestion in through `steer`.* An area is not an outcome (D-128), and changing what readers see
  mid-cycle is what mining was placed outside the cycle to avoid (D-104).

### D-149 — An entry's title is its headline, and a title and each clause have a word budget

**Governs:** §8, §15

**Extends D-104 and D-70.** Mining's drafter gains a check; a decision is still never reworded in place.

**Decision.** A recorded decision's or solution rule's title takes at most **15 words** and each clause at most
**60** (`From` is provenance and is not counted). `sdlc draft mining` refuses a draft that would place a new or
reworded entry over either, naming the entry and its overrun. An entry already on the page is never refused:
`sdlc decisions` names it, `sdlc mine` lists it under *Over the word budget*, and mining proposes a `reword` for a
rule or a `supersede` with the shorter wording for a decision. `sdlc decisions show <id>` prints one entry in full,
standing or superseded.

**Why.** The person found the decision record already hard to read four cycles in: one solution's
`decisions.md` held 15 entries in 17.5 KB, its first entry about 350 words with a 30-word title. Mining more out
of cycles makes the record grow, and the next change hands each reader every headline but only some bodies, so a
title is what most readers get of most entries. It is already there as the entry's heading; it only has to be
kept short. Counting words is the binary's; whether shorter wording still says what was decided is the person's.

**Rejected.**

- *A separate summary field.* A second statement of the same choice, to drift from the first.
- *Refusing an existing entry over budget.* The file is a person's; refusing what they placed refuses the record.
- *Budgets enforced at every read.* A reader's round would fail on the record's shape, which is not its subject.

### D-148 — Reading the record across cycles is mining, and converging is only a document's rounds settling

**Governs:** §10.3, §13, §15

**Renames D-104, D-111 and D-112's convergence**; what each decided stands. **Corrects D-70's wording, dated
2026-11-08:** D-70 says a decision is "captured rather than mined" and uses *mined* for a rule earned from the
findings. *Mining* now names the whole act of reading cycles for what they settled, rules and decisions alike;
D-70's distinction between earning a rule backward and capturing a decision forward stands under those words.

**Decision.** The cross-cycle act is **mining**: `/sdlc:mine` is a skill of its own, `sdlc mine` prints the
report `sdlc propose convergence` printed, and `sdlc draft mining <file>` writes the drafts `sdlc draft
convergence` wrote. *Converge* keeps one meaning, a document's rounds settling — a round raising nothing new.
The old commands are answered for one release with the name each now has, exiting as a usage error, the way a
stage typed at the binary is answered with its skill.

**Why.** The person found one word doing two jobs: stages say a loop "converges" when its rounds stop raising
anything, and `propose convergence` read every cycle at once. Thirty-five files used one sense or the other, and
a person reading "converge" could not tell whether a cycle's rounds or the solution's records were meant. Mining
is also about to end in something proposing never did — a cycle folder deleted once everything in it has an
answer — which is more than a subject of `propose`, so it is a skill of its own rather than a fourth subject.

**Rejected.**

- *Renaming the rounds' sense instead.* Every stage, the oscillation guard and the status panel use it, and it is
  the ordinary meaning of the word.
- *Keeping it under `propose`, as `propose mining`.* "Propose" says the act ends in proposals; mining ends with a
  person deleting what was mined.
- *Removing the old commands outright.* What somebody types from memory should get them there for a release.
- *Rewriting D-70.* A commit citing it should still mean what it meant (D-73).

### D-147 — `next` pulls the backlog's ready wave into one sandbox and plans it, locally, stopping at the approvals

**Governs:** §3.4, §15

**Amended by D-205.** `next` is `wave`, with no alias, and a wave now builds what it planned into one pull request; under `approval: required` it still stops at the approvals first. A series repeats it across waves.

**Revisits D-125's *nothing starts a successor on its own*.** A person still starts it — by asking for the next
wave — and the skill then starts every one that is ready, rather than the person naming each. **Not D-79's
rejected `sdlc next`**, which would have been a second answer to "what state is adoption in" beside `doctor`; this
is a skill that does the next wave's work.

**Decision.** `/sdlc:next` takes no id. It reads `sdlc backlog`, and for everything ready now: opens one sandbox for
the wave (D-144); starts each ready successor through the intent skill's `--from successor:<slug>` interview; takes
back each ready parked cycle with `sdlc unpark` and interrogates its spec and plan again against what merged
(D-145); then runs `batch-plan` over the new intents, whose park check may park one behind a sibling — the next
wave forming. It hands back once, with the backlog still to come, and stops at the approvals. With nothing ready,
it shows the backlog and the queue and stops. **It runs locally; the factory never runs it** (D-143).

**Why.** The person wanted a loop that carries work to completion while keeping them informed and taking every
decision that is theirs: what to build, whether a plan is right, when to merge. Between those, the steps are
mechanical — which successors are ready, which parked plans may come back, what to plan — and a person doing them
by hand meets the cost D-17 names. Merging stays the person's, so each wave crosses one merge, which is where the
person is.

**Rejected.**

- *Running it in the factory.* Writing an intent is an interview and a plan is read before code; D-143.
- *A command rather than a skill.* Starting a successor is an interview and reading a plan again is a round: both
  need language. What a listing decides — the backlog, readiness, the park check — is already the binary's.
- *Starting each ready item in its own sandbox.* A wave is planned together for the reason D-144 gives: one
  session, one `batch-plan`, one admission.
- *Unparking without reading the plan again.* Rounds hash documents, not the base; the code the plan assumed now
  exists, and only a reader can say whether the plan still fits it (D-145).

### D-146 — A sandbox thrown away keeps what is worth recording, and a stopped cycle reaches the integration branch as a record

**Governs:** §5.3, §15.2

**Extends D-144 and D-87.** D-144 deletes a cycle the work was cut away from when nothing of it was pushed; the
admission check (D-87) admitted planning paperwork and nothing a stop wrote, so an abandonment had no way onto
the integration branch short of the full chain, which it could never pass.

**Decision.**

- **`sdlc discard`, in a sandbox, says what throwing it away would lose**, cycle by cycle: *empty* — no intent, or
  one no round judged and no decision fixed; *can go* — judged and nothing argued; *worth recording* — a fixed
  decision, or a reader raised something; *recorded* — a person's abandonment is there. It deletes nothing, and
  prints the removal, for the person to run, only once nothing worth recording is unrecorded.
- **A stopped cycle is a record, and admission takes it.** An abandoned cycle's folder rides with `sdlc admit` —
  alone when nothing in the sandbox is approved — and the check admits it as the record of what was argued and
  stopped: no approval and no proof are asked, because nothing is ever built from it. A path outside its folder
  still runs the full chain.

**Why.** The person who adopted this wanted cycles that are only scratch to go without ceremony, and cycles that
argued something to stay as evidence for later automated decisions: `propose` and `decisions` read the record, and
a cycle deleted from a sandbox is one they never see. The first cut is a file listing, so the binary makes it;
the abandonment that records the rest stays a person's file (§5.3).

**Rejected.**

- *Recording every cycle.* An abandonment for a scratch intent records a choice nobody made, and buries the ones
  somebody did.
- *Deleting every cycle a person throws away.* What was argued is the material later proposals are built from.
- *The model alone deciding what is worth keeping.* Whether a decision was fixed or a reader raised something is
  on disk; a judgement is needed only past that, and it is the person's when they read the review.
- *Leaving abandonments off the integration branch.* Then the record exists only in a folder about to be removed.

### D-145 — A plan needing another's unbuilt code is parked with its spec and plan kept, and the backlog is a view of the parked and the successors

**Governs:** §3.1, §3.4, §10.1, §15.2

**Amended by D-206.** A parked cycle comes back once what it waits on reached the branch the work builds onto, and `sdlc backlog --onto` judges against that branch.

**Extends D-125.** D-125 compares the plans of one slicing at admission, refuses a plan needing a sibling's
unmerged code, and keeps what waits as a successor: an outcome and a why, never a plan. **Leaves D-86 unchanged:**
two plans naming one file still meet at merge, reported and not serialised.

**Decision.**

- **The claim check runs at the plan.** `sdlc park <id>`, run by the plan skill once a round is clean, compares the
  plan with every plan not yet built — the cycles beside it in a sandbox, and those admitted and waiting for a build
  — by D-125's comparison.
- **A dependency parks the cycle.** A file only another plan creates writes `parked.md` in the cycle's folder: what
  it waits on, the commit it was planned against, and why. The cycle keeps its id, spec and plan; it may be
  approved and admitted; and the build queue holds it back, naming what it waits on.
- **It comes back by `sdlc unpark`**, once everything it waits on has merged into the integration branch with a
  passing verify — ready meaning what a successor's ready means, worked out by the same reader. Its spec and plan
  are then interrogated again against the code that merged; a round that changes nothing leaves its approval
  standing, and one that changes the plan sends it back to the person.
- **The backlog is a view, `sdlc backlog`**: every successor and every parked cycle, grouped in the waves they come
  ready in — ready now, after one more merge, and so on — with the stuck and the unresolved apart. Nothing stores
  it.
- **`parked.md` travels with a plan** through admission, as planning paperwork.

**Why.** The person who adopted this would not throw away planned work to redo it later: a spec and plan are paid
for in rounds. A successor is right for a piece never planned; a piece the slicing cut wrong was planned, and
discarding that plan to write it again from an outcome spends the rounds twice. **The risk parking carries is
drift**: the plan was written before the code it needs existed, and rounds hash documents, not the base. Unparking
is where that is answered, by reading the plan again against what merged rather than trusting it.

**Rejected.**

- *Demoting the cycle to a successor, discarding its spec and plan.* Simpler, and the cost the person declined.
- *A `backlog.md`.* One file edited from many sandboxes conflicts, and a stored readiness is stale the moment
  something merges (D-115's reasoning).
- *Refusing approval of a parked cycle.* An approval covers the bytes of three documents; if the re-reading
  changes nothing they still match, and a person who read the plan should not have to sign it twice.
- *The gate refusing a parked cycle.* The build queue is what picks work, and it holds a parked cycle back with
  the reason; a person building one by hand is told by the backlog and the queue, and the gate stays about the
  documents.
- *Serialising cycles that merely share a file.* D-86: a conflict is met at merge, where a person is.

### D-144 — Work is planned in a sandbox, one worktree holding every cycle it turns into, and only what is approved leaves it

**Governs:** §3.1, §15.2

**Amended by D-205.** A series is one worktree, on `series/<id>`, for every wave it runs; a wave is built on `wave/<id>`, opened from its sandbox.

**Amended by D-162.** `sdlc branch <id> build` finds a plan on a slicing's admission branch, and refuses one only in a sandbox, naming `sdlc admit`, unless there is no integration branch to admit it to.

**Revisits D-105 and D-94; extends D-125.** D-105 gave each cycle a worktree and a plan branch of its own from its
first question, and left D-94's refusal of uncommitted work in `sdlc new` because the person's checkout was still
where the id was claimed. D-125 composes `slices/<slug>/plan` from siblings' plan branches. **Leaves D-83 and D-87
unchanged:** what reaches the integration branch is still an admitted plan, by a reviewed pull request, checked by
the diff it carries.

**Decision.**

- **A sandbox.** `sdlc branch <id> sandbox` prints the worktree for `sandbox/<id>`, beside the repository in
  `../<repository>.sandboxes/<id>`, from the integration branch, named for the work's first cycle. Every cycle the
  work turns into — a slicing's pieces, an intent cut in two (D-141) — is opened **inside** it by `sdlc new`, on
  the same branch and in the same folder. The intent skill opens one by default; a person who asks for one
  working copy still gets the switch to `cycle/<id>/plan`.
- **An id is claimed where every worktree looks.** `sdlc new` claims it in git's shared directory as well as in
  the cycle's folder, so two sandboxes opening a cycle in the same second collide, where two folders' claims
  would each have won.
- **The refusal of uncommitted work moves to the switch.** `sdlc new` no longer refuses it; `sdlc branch <id>
  plan` without a worktree does, naming the files and offering a sandbox, because that is the only step that
  carries them. A sandbox starts from what the integration branch committed, so a placed file left uncommitted
  is missing from it rather than ridden into it.
- **Only what is approved leaves.** `sdlc admit`, in a sandbox, composes an admission branch beside it from the
  integration branch: each cycle the gate lets through, its folder as the sandbox committed it, and every
  successor the sandbox wrote — on `cycle/<id>/plan` for one, `slices/sandbox-<id>/plan` for several. Those are
  branches the pull-request check already admits, so a sandbox adds no new admission. A cycle still being planned
  stays and goes later. `/sdlc:pr --plan`, given no id in a sandbox, runs it and names every cycle it takes before
  asking to push — the one place `pr` goes without an id (D-142), because the set is what the person approved.

**Why.** One problem usually becomes several intents, and with a worktree and a branch per intent from the first
question, a person reviewing their intents together had them in as many folders, sessions and plan pull requests.
The sandbox is D-105's isolation at the grain the work arrives in: the person's checkout is never switched, and
nothing uncommitted rides anywhere, while the cycles of one piece of work sit where one session and
`batch-plan` see them all. Admission composed from the sandbox, rather than a pull request of the sandbox itself,
is what lets one cycle leave while its sibling is still being argued over.

**Rejected.**

- *A pull request of `sandbox/<id>` itself.* Everything in it would have to be approved before any of it could be
  admitted, and the check would need a new kind of branch to read.
- *Keeping a worktree and plan branch per cycle and grouping them afterwards.* What D-105 built, and the ceremony
  this removes: several folders and sessions for one piece of work.
- *Keeping the uncommitted refusal in `sdlc new`.* Its reason was the switch, which a sandbox does not make; it
  would refuse a cycle over work that cannot reach it.
- *Composing admission from the working copy.* What is admitted must be what the sandbox committed, so an
  uncommitted change in an approved cycle refuses instead.
- *Naming the admission branch `sandbox/<id>/admit`.* A branch and a branch beneath it cannot coexist in git.

### D-143 — A person starts the factory, which builds the cycle that unlocks the most first, and does nothing but build

**Governs:** §3.3, §10.5

**Amended by D-205.** The factory runs one series a person starts, with a `waves` input in place of `cycle`: under `approval: none` it plans and builds wave after wave into `series/<id>`, and under `approval: required` it builds approved cycles in wave order. The series branch this entry rejected is allowed there, with the series as the unit of acceptance.

**Revisits D-84 and D-89.** D-84 made the factory `batch-build --pr` on a schedule, with the schedule as the
one-time confirmation of spend, and D-89 ran Operate as a scheduled run inside it. **Leaves D-84's four things
and its refusal to merge unchanged.**

**Decision.**

- **No schedule.** The pipeline `sdlc factory` writes is started by a person — GitHub's `workflow_dispatch`,
  Azure DevOps' `trigger: none` — and the run is the confirmation D-24 asks for, made each time.
- **One optional input, `cycle`.** A run started for one cycle builds that one alone; the binary checks it is
  queued before the agent reads it, and the run stops with why when it is not. Empty builds every queued cycle.
  `batch-build` takes the same one id.
- **The queue is ordered by what each cycle unlocks**: the cycle the most successors wait on — directly, or
  behind another successor — first, then oldest. A run that stops on its time limit has built what starts the
  most moving, and the queue names the successors beside each cycle.
- **It builds and nothing more.** It never writes an intent or a plan, and Operate leaves the pipeline: `sdlc
  operate` is a command a person runs.

**Why.** The person who adopted this wanted the factory narrow: planning is a person's work with a model, read
before code exists, and a verify is read to check the work did what it said. Unattended authoring is given up on
purpose, because it is where AI-assisted work most often goes unreviewed. With that settled, a schedule only ever
started runs nobody chose at the moment: idle ones with nothing queued, and ones that built what a person was
still reconsidering. **A series of dependent cycles crosses a merge each step, and merging is a person's** (D-84),
so a run can only ever finish the cycles that are ready; the next run is the person's to start once their merges
made more ready.

**Rejected.**

- *A factory branch every cycle squashes into, so dependent cycles build unattended in series.* It runs past the
  merge only by stacking unread code, and reopens D-84's *a cycle is the unit of review and of rejection*:
  rejecting one would cost every cycle built on it. Picking cycles out of such a branch needs their dependencies,
  which the declared ones give and the undeclared ones do not.
- *The factory writing intents and plans ahead of a person*, bounded by a setting capped by the approval setting.
  Intents and plans are the person's work, and reading the plan before code is the guarantee.
- *Keeping the schedule beside the manual start.* A run nobody started is spend nobody chose.
- *Operate in its own scheduled pipeline.* Weighed and set aside by the person: it is a command, run when wanted.
- *Several ids as the input.* A skill takes one cycle at most (D-142); a run for everything is the empty input.

### D-142 — A skill takes one cycle id at most, and the binary names the cycle when it is given none

**Governs:** §15, §15.1

**Decision.** Every stage skill that acts on one cycle — `spec`, `plan`, `build`, `verify`, `remediate`,
`interrogate`, `refine`, `steer`, `status` — takes its cycle id as optional, and never more than one. Without
it the skill asks `sdlc cycles --here [--for <step>]`, which reads the cycles this working copy **carries** —
on a cycle's own branch that cycle, anywhere else every cycle not yet on the integration branch, never an
abandoned one — and those ready for the step. **Exactly one is the cycle: it prints the id alone and exits 0.
Several, or none, it lists and exits 1, and the skill asks the person which.** Nothing picks among several.
`draft approval` and `pr` keep the id required: one is what a person signs, the other touches the remote.

**And several cycles go to plan in one run.** `batch-plan` takes no id: every cycle this working copy carries that
is ready for a spec or a plan gets its spec, then its plan, each through its own stage's skill and loop, one cycle
at a time. It hands back once — one line per cycle, every plan panel, and one question about every open
suggestion across them — and stops at the plan. A cycle that cannot go on stops alone and the rest carry on.
**It runs in the person's session**, chosen over a fresh session per cycle so that a question only the person
can answer is asked rather than turned into a halt; the cost is the growing context D-122 measured, and the
hand-back says the approvals are worth a fresh session.

**Why.** Several cycles in one working copy is about to be ordinary — a slicing, a re-cut intent, and the
sandboxes that follow — and typing a timestamp id for each stage is the ceremony that makes a person reach for
the wrong one. One resolver in the binary means every skill reads "which cycle" the same way, from the same
record; a skill that worked it out by listing folders would come out differently each run, and the cycle a
skill writes into is not a guess.

**Rejected.**

- *Skills taking several ids.* A stage is one cycle's: its rounds, its hand-back and its refusals are about
  one. Doing several is a batch skill's job, which takes none and calls the single-cycle skill once per cycle.
- *Picking the newest when several are ready.* The newest is the likeliest and still a guess, and a spec
  written into the wrong cycle costs that cycle's rounds to undo.
- *Each skill listing the folders itself.* Nine readings of one question, which drift.
- *Making the id optional for `draft approval` and `pr`.* Both are acts a person should name the cycle for.
- *`batch-plan` running each cycle's stages in a headless session of its own.* Cheaper by the margin D-122
  measured, and weighed; the person chose to keep the run able to ask rather than halt.
- *`batch-plan` asking about suggestions at every stage, as a single stage does.* Two questions per cycle is the
  ceremony the batch exists to remove; one at the end costs a round where a suggestion would have been cheaper
  taken in at the spec, and the hand-back says so.

### D-141 — An intent with no spec may be changed in the person's words and cut again

**Governs:** §3.1, §3.2, §15.1

**Revisits D-17 and D-125.** D-17 gave `steer` an intent **and** a spec, and D-97 let finding ids through with an
intent alone; a correction in words with only an intent was refused, sent to `refine`, which applies findings and
nothing else. D-125 sliced work once, before any cycle opened. **Leaves D-128 unchanged:** a suggestion still only
sharpens.

**Decision.**

- **`steer` takes an intent alone with a correction in words.** Before the spec, the correction may change *what*
  as well as *how* — add, drop or reword a wanted outcome, move a line into or out of `Must not change` — written
  in the section it belongs to, not as a fixed decision. The problem may be reworded and never replaced: a
  different problem is a different intent. Once a spec exists, steering is what it was.
- **`intent --reslice <id>...` cuts intents already written**, while none has a spec: one id to split it, several
  to join or re-cut them. It is §3.1's slicing run again over what the intents hold, accepted once by the person.
  The first id keeps its cycle and becomes the first piece, its intent edited down and its rounds kept; each
  further piece opens as a cycle or waits as a successor; a cycle the cut empties is removed when its branch was
  never pushed, and recommended for abandonment when it was, or when its rounds hold a choice worth keeping.

**Why.** Reading the intent the interview produced is where a person finds out what it got wrong, or that it is
two things. Both paths were missing, so the remedy was a hand edit to a governed document, or abandoning a cycle
to open two — the cost D-17 names, a correct path so expensive that the change leaves the system. **The guard both
rules were standing for is downstream derivation**: a spec built on an intent that then moved. Nothing derives
from an intent with no spec, and once one exists `steer` carries a change down and `--reslice` refuses, so the
guard is kept where it does work and dropped where it did none.

**Rejected.**

- *A `split` skill.* D-25's reasons stand: cutting is a scoping decision, and slicing already makes it with the
  person accepting. A second skill would be a second place the rules of a cut live.
- *Re-slicing a cycle with a spec, regenerating what derived from it.* It throws away the rounds a spec and plan
  cost, and `steer` already carries a change down without doing that.
- *Opening the re-cut pieces as new cycles and abandoning the original.* The original's rounds and fixed decisions
  are the record of what was argued; keeping the id keeps them, and an abandonment for a cycle that was only cut
  in two records nothing anybody stopped.
- *Letting the intent skill run again on an existing intent.* D-18: a stage skill that can overwrite its artifact
  is the mode people type by accident.

### D-140 — The minor moves when a solution's cycles can behave differently; the patch moves for everything else that ships

**Governs:** nothing in §1–18: it is how this repository numbers its own releases, stated in `AGENTS.md` under
Releasing.

**Revised by D-197:** the third number is the build, counted by the pipeline, and nobody moves it; the minor and
the major are as below.

**Decision.** The release is `major.minor.patch`, and every change that ships moves one of them (D-131). **The
patch** moves for a change that leaves an existing solution's cycles behaving as they did: a fix, a new command
or option, wording, a shipped document. **The minor** moves, and the patch returns to 0, for a change that can
make an existing solution's cycle block where it passed before, or that changes what a person or a stage must
write: a rule added, superseded or newly enforced, a reader added to a round, a file's shape or a protected file
changed, a command removed. A planned milestone moves it too. **The major** stays 0 until the framework promises
compatibility between releases. In doubt, the minor.

**Why.** A solution pins a release (D-131), and the number is what its team reads before moving the pin. Until
this, the minor moved by roadmap and the patch for everything else, so 0.36.11, which superseded a constraint
and added a reader that blocks, carried the same kind of number as a column widened in `sdlc doctor`. A team
moving from 0.36.10 to 0.36.11 had no way to know a round could now refuse what it accepted, short of reading
every commit. The minor is the one signal that costs nothing to read.

**What it costs.** The judgement is a person's at merge time, and the pipeline does not hold it: whether a
change can make a cycle block is not something a diff shows. A wrong patch is caught, if at all, in review.

**Rejected.**

- *Strict semantic versioning with a 1.0 now.* It promises compatibility the framework does not yet keep: the
  rules are still moving every few releases, and a major per break would spend numbers that mean nothing.
- *Checking it in the pipeline, for instance a minor whenever `CONSTRAINTS.md` changes.* A constraint's wording
  can move without changing what blocks, and a reader can be added without touching that file. The check would
  be wrong in both directions.
- *The minor by roadmap alone.* That is what was done, and it is how 0.36.11 came to be a patch.

### D-139 — The decisions run through the whole cycle, a departure is declared where it arises, and the change is read against both

**Governs:** §4.2, §7.5, §8.1.1, §15.2

**Superseded in part by D-176.** `CON_24` gave way to `CON_27`, which names a decision deviation in force as a
third place a departure is declared, and the diff reader's creep rule is now `CON_25`. What stands: the decisions
as standing criteria, a departure declared once where it arises, and the change read against both.

**Decision.** A solution's recorded decisions are standing criteria every cycle inherits, as it inherits the
constraints. Five parts:

- **Every stage that writes reads them.** The intent interview reads `sdlc decisions` before it asks anything,
  does not re-ask what is settled, and says at once, in a sentence or two, when the person asks for what a
  decision set aside — then asks whether to keep the decision or depart. The spec, the plan and the build read
  them too. A departure the build discovers is not made in code: it stops and hands back, and the route is
  `steer`.
- **Every reader that judges is handed them.** `sdlc round prompt` puts the standing decisions in the block every
  reader of an intent, a spec, a plan and a verify shares, in short form: id, statement and `Instead of`. Until
  now no reader was handed the record at all, so `CON_19` could fire only on a plan that admitted its own
  departure.
- **`CON_24` supersedes `CON_19`.** A departure is declared once, where it arises — an outcome in the intent's
  `Fixed decisions`, with who and why; an approach in the plan's `Shape and departures`, with what the decision
  would have cost — and every later stage relies on it. It blocks only on an actual contradiction of an
  `Instead of` with no declaration at or above it; a decision that merely seems relevant is a suggestion.
- **A departure is one marked line**, `- Departs from DEC_nn (the decision in brief): what this cycle does
  instead`, which the binary parses. The shape check refuses one naming a decision the record does not hold.
  The approval draft lists departures first and apart from the plan's other choices, `sdlc status` names them
  beside the gate, the pull request carries them, and `propose decisions` offers each one an approved cycle
  declared as a supersede of the decision it departed from.
- **The verify round gains a diff reader**, beside the rules reader and the perspectives. It is handed the
  intent, the plan, the decisions and `diff.patch` — not the spec, the test summary or the build log — and every
  rule whose subject is the diff: `CON_07.2`, `CON_11` and `CON_24`. It judges scope by purpose, never by the
  plan's file list, which stays a signal. Its findings are the verify round's, so `remediate` works them.

**Why.** Two of the record's promises were not kept. The plan's reader was never handed the record, so the rule
that was meant to catch a silent departure could only catch an announced one; and nothing read the change
against the record, so a build could take what a decision set aside wherever the plan was silent — and plans
are silent about most of what decisions are about: error handling, logging, time, naming. Judging only the change
would have been the opposite mistake: holding the build to something no earlier stage was told about. A
departure is cheapest where it arises — one question to the person who wants it, at the intent — and dearest
where it is found late: an approved spec unsettled at the plan, or code to undo. `CON_07.2` was in the same
state: its subject is the diff, and no reader was ever handed a diff rule, because `Applies to` is matched by
the artifact's name and nothing judged the diff by name. The same reader holds both.

**Why one rule across four stages rather than three.** The principle is the point — declared once, relied on
after — and a person should read it once. Three rules would state it only to someone who read all three. The
cost is moving every citation of `CON_19`, which D-72 counted against a different merger.

**Why a reader of its own rather than the adjudicator.** The adjudicator's job is narrow and exacting — quote
the assertion, judge the criterion — in the largest prompt of the cycle, and its output is a criterion table
with no place for a finding about scope. A separate reader runs in parallel, is handed a third of what the
adjudicator is, and leaves the adjudicator as it was. It costs one more prompt per verify round, carrying the
plan and the diff.

**What it does not do.** It does not select which decisions a reader is handed: every standing entry goes, in
short form, about a hundred tokens each. Past a hundred standing entries the cost is attention rather than
context, and `sdlc doctor` says so. Selecting by the paths a decision covers is the remedy, deferred because it
changes the shape of a person's file and no solution is near the line. **Evidence on the loops is partial**: in
the cycles still in one governed solution's history the plan rule raised at most one blocker per cycle, and the long plan
loops were proof adequacy — cases the spec never listed, which D-132 answered. This decision is for correctness,
and its narrow trigger is so it adds no loops of its own.

**Rejected.**

- *Checking only at the plan* — what shipped, and the plan's reader was not even handed the record.
- *Checking only the change* — judging the build against something no earlier stage was told about.
- *The decisions check inside the adjudicator* — above.
- *Three rules, keeping `CON_19`* — above.
- *Copying the decisions into each document* — a copy goes stale, which is why constraints are rendered fresh
  and never copied (`CON_09`). A document cites a decision by id when it relies on one or departs from it.
- *A mechanical check of the change against the record* — whether a hunk contradicts a paragraph is a judgement
  about language, D-72's own argument.
- *Letting the plan choose which decisions a reader is handed* — the decision the plan's author did not think of
  is the one that slips.
- *Holding the diff to the plan's file list* — the list is the author's best guess before the code existed, and
  a reader blocking on it would make a loop out of every guess.

### D-138 — `sdlc settings` shows how a solution is set to run, and the settings stay where they live

**Governs:** §8.3, §15.2

**Decision.** `sdlc settings` prints every value that shapes how a solution runs, each with where it came from
and how it is changed: the `solution.md` keys, declared or defaulted; what this machine's environment overrides
(`SDLC_CONSTRAINTS` always, `SDLC_DEV_BUILD` when set); and the values this release fixes, each with the decision
that fixes it. For the rules, the stack and the decisions it prints one line naming the command that shows them.
It writes nothing, and exits 1 when `solution.md` cannot be read, printing its values as unknown.

**Why.** Asked how many settings the framework has and whether to consolidate them into one file, the inventory
found about fifty things that change behaviour, spread across `solution.md`, `techstack.md`, the environment, the
options and constants in code. Most are not settings. What a team could not do was see the ones that are, and an
absent key reads as nothing rather than as the default it is. `approval` (D-137) is the first key whose absent
value a reviewer has to know.

**Why the decisions are a pointer.** They run to hundreds of entries in a solution that has been governed for a
while. They have a view of their own, `sdlc decisions`, and a second rendering is a second thing to keep in step.

**Rejected.**

- *One settings file.* Protection is per path (D-09): a file holding values only a person may change beside ones an
  agent may change needs a per-key hook rule, the first conditional one, which D-56 rejected as where a bypass
  would live. And each file says one kind of thing.
- *`sdlc config`, or `sdlc parameters`.* `config` reads as writable. *Parameters* are already what a command or skill
  takes on one invocation, the opposite of a value that persists.
- *`sdlc solution`.* The view carries the machine's overrides and the release's fixed values, neither of which is the
  solution, and it would sit beside `draft solution`, which writes.
- *A `--set` option.* A second writer on a file a person writes.
- *Expanding the rules, the stack or the decisions inline.* Each is owned by its own command.
- *Making the fixed values settable.* The bounds argued in D-65, D-66 and D-103 would stop meaning anything at the
  number a team would raise them to.

### D-137 — A solution may declare that no approval is required, and the gate keeps every other check

**Governs:** §5.1, §5.2, §8.3, §10.5

**Extends D-53:** a new `solution.md` key, absent reading as the gate behaved before. **Leaves D-27 unchanged:** no
blocking finding becomes waivable. **Narrows D-107** under `approval: none`: with no approval, nothing anchors a
findings ledger but git history and the pull request.

**Decision.**

- **The key.** `solution.md` carries `approval: required | none`. Absent reads as `required`, and so does a
  document that cannot be read: "could not tell" must never read as the permissive answer. `init` and
  `sdlc draft solution` always write the key. A new adopter gets `required` and is told how to change it, not
  asked.
- **What `none` changes.** With no `approval.md`, the gate asks for no ledger and raises none of the refusals
  that read one. It keeps every other: each planning document exists and was interrogated, its rounds can be read,
  no blocker is open, and each document is what its latest round judged (D-101). A round that recorded no subject
  is refused under `none`, because no person read the bytes instead.
- **An approval placed anyway is honoured in full.** A refusal, a request for changes or a reopen stops the build
  as it would under `required`. The setting removes a requirement; it never ignores a decision a person made.
- **Every surface says so.** The gate's verdict, `verify-chain` in place of its caveat about an approval, the status
  panel, the cycles list, the sitrep and `sdlc draft approval` each say no person approved. `propose decisions` reads
  a cycle the gate admits by declaration, since a person still places every decision.

**Why.** Teams adopt at different levels of ceremony, and the person wanted users able to switch the gate on or off
and use the framework as they are comfortable. Removing the approval for everyone was weighed on 2026-11-03 and set
aside; a setting keeps the default and the claim while letting a team choose, in a file only a person writes, so the
choice is the team's and never the agent's. The plan's pull request is still reviewed by a code owner (D-83).

**What it costs.** Nobody reads the plan before code is written. And D-107 anchors each findings ledger in the
approval *because* no agent can write the approval; under `none` an agent could rewrite a ledger and recompute every
hash, and nothing local would notice.

**Rejected.**

- *Removing the plan approval altogether* (2026-11-03). Every solution loses the one look before code exists.
- *Defaulting to `none`.* The framework's first claim becomes a setting most adopters never switch on, and every
  solution adopted before the key would change behaviour silently.
- *Asking at `init`.* One more question in an interview built to ask one, at the moment a team knows least about
  what the gate costs.
- *A per-cycle switch.* It would live in a file the cycle's agent writes.
- *An environment variable or an option.* One machine or one invocation would run under rules the repository does
  not state.
- *`none` switching off the whole gate.* It would waive open blockers, which D-27 forbids.
- *A third value, `on-merge`, making the plan pull request's merge the approval.* Under `none` that pull request is
  already a code owner's review, so it would be a check on a check.
- *A record of the hashes the binary writes at build time.* A second ledger an agent can write proves nothing the
  round does not, and needs a command to write it.

### D-136 — Pull requests only, into both branches, with nobody bypassing, is the default

**Governs:** §10.4, §13, §15.2

**Revises D-88**, which left main's branch policy wholly to the team and rejected `init` writing a step for
it. **Extends D-106**, which had `doctor` read the integration branch's policy alone.

**Decision.**

- **The default policy, on GitHub and Azure DevOps.** Nothing reaches the integration branch or the default
  branch except by pull request, nobody is listed to bypass that, and the pipeline that runs the chain is a
  required check on both. Into the integration branch a pull request is squashed; into the default branch it is
  merged with a merge commit, never a fast-forward or a rebase. No approval is required. A team may change any
  of it.
- **Only the integration branch or a `release/*` branch promotes.** `sdlc promotion <source> --base <target>`
  decides it: a pull request into the integration branch or a release branch is not a promotion and the chain
  judges it; one into any other branch is a promotion, allowed from those two and refused from anything else.
  Both generated pipelines run it in the `verify` job and skip `verify-chain` on a promotion, which has no
  cycle. It is decided by the target rather than by naming the default branch, which an Azure DevOps pipeline
  cannot read and which may be `main` or `master`.
- **Printed, not applied.** `sdlc branch-policy` prints the platform's commands: on GitHub two rulesets, written
  as JSON under `.sdlc/reports/branch-policy/` and created with `gh api`; on Azure DevOps a merge strategy policy
  and a build validation policy per branch, created with `az repos policy`, and the one screen where no group
  may hold a bypass permission, which the CLI cannot set. A person runs them as an administrator.
- **Reviewers are asked for, on both branches alike.** `--approvals <n>` is how many approvals a pull request
  needs. `--owner <who>` is who must give one, whatever the count: on GitHub a code owner review and the one
  `CODEOWNERS` line to commit, which GitHub reads from the branch merged into, so changing who must approve
  is itself reviewed; on Azure DevOps, which has no such file, a required reviewer policy. `--self-approve`
  lets an author stand in for an approval: on Azure DevOps the author's vote counts; GitHub never counts it,
  so it is a named team allowed to bypass the rules on a pull request and never on a push, and refused without
  that team rather than pretended. That bypass is the one exception to nobody bypassing, a person asks for it
  by name, and it also lets a member merge past the required check, which GitHub does not separate.
- **`doctor` reads it back.** It asks for the default branch, holds it to the same required check as the
  integration branch, and reports how each branch merges against the default. A required check missing on
  either branch is a problem, as D-106 has it. A merge method other than the default is reported and never a
  problem, because it is the team's to choose.

**Why.** The person asked for squash into `development`, merge commits into main, pull requests only into
both, and nobody bypassing, as the default for every repository that adopts the framework, and for this one.
Squash makes a cycle one commit on the integration branch. A merge commit into main keeps `development` an
ancestor of it, so the next promotion carries only what is new; squashing or rebasing would give the same
work new hashes on main, and every later promotion would show it again, which D-88 already rejected.

**Why D-88's refusal no longer holds.** It kept the framework out of main because promotion is where a team's
release practice lives. That practice is untouched: when to promote, from which release branch, after what
sign-off, is still the team's. What is set is how the bytes get there, as a default a team can change, and
the one thing the default branch had no check for at all, a pull request from a branch no chain judged.

**Why `release/*` too.** D-88 promotes through release branches and fixes a release on one. A rule admitting
only `development` would refuse both.

**Why nobody bypasses, and its limit.** A bypass list is a standing exception to the one non-bypassable layer
(§2.1). An administrator can still edit or switch off the policy itself on either platform; nothing a
repository holds can prevent that, and the guides say so.

**Why no approval.** Neither platform lets a person approve their own pull request, so one required approval
would stop every solo solution from merging anything. The local approval is the gate (§5.1); reviewers stay
the organisation's (D-84).

**Why printed.** The binary holds no token and changes nothing on the remote; `pr` is the only stage that
touches it, through the platform's own CLI. Setting a policy needs an administrator, and a policy applied
without the person seeing it is a setting nobody chose.

**Why squash is safe for a cycle.** Nothing checks a merged cycle (D-124), and every question asked of the
integration branch about a cycle — whether its plan is there, whether its build is — reads files, not commits.

**Rejected.**

- *`init` applying the policy itself.* The binary would write to the remote with whatever credentials the CLI
  holds. Printed, the person sees and runs each command.
- *Promotion from `development` only.* Refuses D-88's release branches and every fix made on one.
- *A separate pipeline, or a separate required check, for the default branch.* Two checks to require, two
  things for `doctor` to find, and on Azure DevOps a second pipeline to register. One `verify` job decides.
- *Treating a different merge method as a problem.* The default is where a solution starts, not a rule.
- *A required approval.* See above.

### D-135 — A local build runs a cycle end to end, and nothing it judged ships

**Governs:** §10.3, §13

**Extends D-131.** D-131 made a cycle run on the release its branch pins, and published every release and
preview from one workflow. It left no way to run a cycle on a change to the framework before publishing it, and a
nuget.org version can never be deleted.

**Decision.**

- **`SDLC_DEV_BUILD` names a directory holding a build of the binary**: a build's output, or a folder a local
  pack was installed into with `--tool-path`. Set, the global `sdlc` hands every command to that build instead of
  the release the directory pins. Its `sdlc claude` loads the skills beside it, so the skills, the hooks and the
  binary are one build, as D-131 has them.
- **A build nobody published calls itself local.** Run from that directory, the binary reports its release as
  `<release>-local`, so every round it writes records that. A pack made anywhere but a pipeline is stamped
  `<release>-local`, or `-local.<yyyyMMdd-HHmm>` when the time is passed, so successive packs restore as different
  versions. An ordinary build keeps the version the props declare, because the suite records rounds with it and
  must behave on a laptop as it does on CI.
- **The session says so, every session.** The session-start hook tells the agent and the person that a local
  build is running and where from.
- **Nothing a local build judged opens a pull request.** The chain check fails a cycle with any round a local
  build wrote, or a solution that pins one, so `pr-ready` refuses it, `pr --plan` refuses it through
  `verify-chain`, and the solution's pull-request check refuses it if somebody opens one by hand. A test run ends
  abandoned. The change is published as a preview, the integration branch is pinned to it by a pull request that
  only moves the pin (D-133), and the cycle is run again on it.
- **One pipeline publishes** (two workflows since D-197: `ci.yml` builds, `cd.yml` releases a merge to main a
  person approves, and there is no preview). `ci.yml` builds every pull request, publishes a preview from a push to `development`
  that changes what ships (any branch but master until D-136) once a reviewer approves the `nuget-preview`
  environment (unreviewed through 0.36.9-preview), and a release from a merge to main (master until 0.36.9) once a reviewer approves the `nuget`
  environment. Each published version is tagged as before. A pull request's packed tool is kept as a run artifact,
  which is how a branch's build reaches a machine without being published.

**Why.** Testing a change to a skill or a check meant publishing a preview first, and a preview is permanent. A
test run on a real solution would also leave rounds no one else could reproduce: a reviewer, the pipeline and the
factory all restore the pin, and none can restore a build that lives on one laptop.

**Why any round, not the round that let the cycle advance.** Every round shaped the documents after it. Which one
"counted" is a judgement the check would have to make, and a rule that reads every release recorded makes none.

**What it costs.** A cycle proven on a local build is run again on the preview, approval included. In a sandbox
solution that costs nothing, because the work was disposable. In a real one the work is redone; the intent can be
carried into the new cycle by hand.

**Rejected.**

- *Pinning the local build in the solution's manifest.* A pin change inside a cycle is an undeclared file, and
  the pin merges with the cycle into the integration branch, where no pipeline and no other machine can restore it.
- *Moving a cycle's pin to the preview before its pull request, and re-verifying.* It keeps the cycle's rounds,
  but needs a manifest change that evidence exempts, and the planning rounds were still argued by a build nobody
  can reproduce.
- *A timestamp in the minor or a fourth part.* An assembly version part cannot exceed 65534, three parts is what
  every reader of a release parses, and a local build would sort above the next real release. A prerelease label
  sorts below the preview and the release of the same patch.
- *Labelling every build made outside a pipeline local.* The suite records rounds with the binary's version, so it
  would refuse on a laptop what it accepts on CI.
- *A feed for test builds, such as GitHub Packages.* D-131 rejected it for a solution's pipeline, and a test build
  needs no feed: a directory is enough.

### D-134 — A cycle is for a decision; a pull request that only moves dependency versions needs none

**Governs:** §3.1, §13

**Narrows §3.1 and D-45, and extends D-133.** §3.1 said every class of change runs the full chain, and D-45
put a dependency bump through it or through a branch-policy exemption. D-133 let one change through on what
its diff shows: moving the release.

**Decision.** A cycle is for a decision about what the solution does or is built from: logic added, changed or
removed, a package added or removed, an answer in the declared stack changed, a rule or a team's own pipeline
step changed. A pull request on a branch that is no cycle's needs none when every path it changes is one D-133
names or a dependency file whose only change is versions:

- `Directory.Packages.props`, at any depth: the `Version` of a `PackageVersion` or a `GlobalPackageReference`
  already listed. Every package, element and property is kept; comments and whitespace are not compared.
- `global.json`, at any depth: `sdk.version` and the versions under `msbuild-sdks`. The roll-forward policy,
  the test runner and the SDKs named are kept.
- `.config/dotnet-tools.json`: every tool's version, the sdlc entry included. Tools are neither added nor
  removed, and nothing else in an entry moves.

**Any size of move.** A patch, a minor, a major, or back: each is allowed, and the check names each major and
each move back so a reader sees them without opening the diff. The release is reproduced only when the pin
moves or a framework file changes, because a version move reads the same whichever release reads it.

**Why.** Intent, spec and plan exist so a person approves a decision before code is written. A version move
that needs no code change carries no decision the documents could argue: the build and the tests are its whole
proof, and the pipeline runs both on every pull request. One that does need a code change brings a source file
with it, and a source file is a cycle's. One governed solution's first security fix - an ASP.NET Core advisory that
failed every build on the integration branch - would otherwise have needed a cycle about a version number, or
a policy override that reads the same as an ungoverned change.

**What it costs.** A version move that changes behaviour, compiles and is not caught by the tests merges
without a person arguing it first. That is the risk every team without this framework takes on every bump,
and the check's naming of a major move or a move back is what is offered in its place: the reviewer of the
pull request is told, not asked to find it.

**Rejected.**

- *Majors through a cycle, patches and minors without.* A major that needs a code change is a cycle's anyway,
  by its source file; one that needs none has nothing for intent, spec and plan to argue, and the version number
  is the package author's judgement of risk, not the solution's.
- *A branch name such as `deps/*` or a bot's author that passes.* D-45's objection: anything merges under it.
  The diff decides.
- *`VersionOverride` in a project file.* It sits beside the references that say what the code is built from,
  and reading a project file for which attribute moved is a parser of the build, not a check of a version.
  Central package management is what the profile scaffolds.
- *Adding or removing a package without a cycle.* That is a decision about what the solution is built from,
  the thing the declared stack exists to make deliberate.
- *Lock files.* Restore rewrites them from the versions; a solution that commits them runs restore in locked
  mode, which is the check.

### D-133 — A pull request that only moves the release is checked by reproducing it, and needs no cycle

**Governs:** §3.1, §9, §13

**Leaves D-45 as it is, and completes D-131.** D-45 refuses a pull request with no chain and will not let a
branch name buy an exemption. D-131 made a bump two commands and one commit, which every governed solution
still had to carry through a full cycle or a branch-policy exemption.

**Decision.** `sdlc verify-chain <branch> --base <branch>`, on a branch that is no cycle's, checks the pull
request as an **upgrade** when every path it changes is one of these:

- the pin in `.config/dotnet-tools.json`
- a file adoption owns in update mode: `.sdlc/README.md`, `.sdlc/.gitignore`, each host's hook configuration,
  the pipeline
- the factory's pipeline, which `sdlc factory` writes
- `.sdlc/cycles/.gitignore`, topped up by the next cycle to open, so the blocks a release adds may land with the
  upgrade rather than sit uncommitted until a cycle carries them
- `.sdlc/techstack.md`

One path outside that set and the pull request is refused for having no chain, as before. The upgrade check
holds when:

- **It runs as the release the branch pins.** The pipeline restores the pin first (D-131), so this is the
  release whose adoption the files claim to be.
- **Each framework file is exactly what that release's adoption writes from the base's copy,** line endings
  aside. A file the framework owns outright is compared with its template. In a file shared with the team or
  the host, the framework's entries are merged into the base's copy and compared, so a team's own key that was
  already there is kept and one added in the upgrade is refused. The manifest is compared with the base's copy
  with only the sdlc entry moved, so another tool bumped alongside is refused.
- **Each pipeline has every step that release writes, and beside them only the team's own steps the base
  already had.** A pipeline is compared step by step rather than as text, because a solution adds steps of its
  own: a browser install, a feed sign-in. Every step the template writes is there exactly, in its order; every
  other step is one the base had, unchanged; outside the step lists - triggers, pool, job - each section is the
  base's or the template's, on its own (D-154). Comments and blank lines are not compared, because neither runs.
- **The declared stack is only answered.** Every line it had is kept, in order. Each line added is a row this
  release ships and the base's stack never mentions (D-93), answered once, or the heading and header of the
  rules table it goes into.

The pin may move forward, stay put (a refresh) or move back (a rollback), and the check says which. A pull
request that only answers rows, with the pin unmoved, is the same check.

**Why.** One governed solution moved through five releases in a week, and every move had the same choice: open a cycle
whose intent, spec and plan argued about nothing, or exempt a branch pattern, which accepts every change made
on a branch of that name. Neither is right for a change in which nothing is a judgement. Every file in an
upgrade is either written by a tool or answers a question a tool asked, and both are decidable: the check can
write the files again and compare them. That is the same ground D-87's admission check stands on. The diff
decides, nothing advances on an assertion, and the branch name decides nothing.

**Why the stack may only gain lines.** Nothing already in force moves. A rule set `true`, or a default
declared, binds what was unbound. A `false` or `none` records a no to something that never bound. Changing an
answer already given re-judges what plans were argued against, which is what a cycle is for. Limiting the new
lines to what the release asks keeps this from becoming a way to declare new stack without a cycle: a concern
the profile never asked about is a person's decision about the stack, not an answer to an upgrade.

**What it costs.** Two pull requests where a team wanted one: an upgrade that also needs a code change, such
as a template that now requires a file, lands as the upgrade and then a cycle. The upgrade is still built and
tested by the pipeline, because the admission step prints `false` for it. A cycle in flight meets the new
release and the new rows when it merges the integration branch, as D-131 already describes.

**Rejected.**

- *A branch name such as `upgrade/<release>` that passes.* D-45's objection: a name is a bypass, and anything
  merges under it.
- *Exempting the pattern in branch policy, as D-45 offers.* That accepts whatever is on such a branch, and an
  upgrade is the one change whose content the binary can check in full.
- *Comparing only the paths, not the contents.* That is a bypass shaped like the hook configuration: a
  permission, a deleted pipeline step or a second tool's bump would ride through unread.
- *Running `init` in the pipeline and failing on any change.* It writes drafts and reports, and the check must
  not write to the checkout it judges. Computing what adoption writes, from the same templates and merges it
  uses, gives the same answer without writing anything.
- *Letting the stack change freely in an upgrade.* That would make the upgrade the way to change any answer
  without a cycle.
- *Including the solution's own dependency bumps.* A package bump changes how the code behaves, and nothing
  can reproduce that. §3.1 and D-45 still send it through the chain.
- *Comparing a pipeline with its template as text* (0.36.4). On Azure DevOps adoption writes the CI pipeline
  once and never again, and `sdlc factory` drops what a solution added, so a customised pipeline - one governed solution's
  first upgrade through this check - could never pass and every upgrade went back to a policy override. What
  the step comparison lets through is a team's own step dropped in the upgrade: that weakens the team's own
  pipeline and none of the framework's steps, and it shows in the diff.

### D-132 — A criterion lists the cases it covers, and a case it does not list is not a gap

**Governs:** §4.2, §6.4, §7.5, §7.7

**Completes D-127 and D-130. Uses D-128.** D-127 made "wrong" the bar for a proof, and D-130's table has one
row per case a criterion states. Neither says where a criterion's cases end, so "wrong" still had no edge.

**Decision.**

- **A criterion whose outcome ranges over cases lists them,** as sub-bullets beneath it under `Cases:`. A case
  is one value of what the outcome ranges over: a failure, a kind of input, a role, a starting state, a device,
  an engine. A criterion with one case is its own sentence and needs no list.

  ```
  3. A rate-limited user who submits is told when they may retry, checked by an integration test.
     Cases:
     - over the per-minute limit
     - over the daily limit
  ```

- **The list closes the criterion.** A case not on it is not part of that criterion, at any stage after the spec.
  - *Plan:* `CON_21`'s "a case its criterion states" means a case on the list. A proof that never runs a listed
    case is wrong, and blocks. A case nobody listed is not the proof's to cover.
  - *Verify:* `CON_22` is judged the same way, against the listed cases.
  - *Any rule that ranges over cases,* the framework's or a solution's own, such as "every failure a user can
    meet", is judged against the cases the spec lists. A reader who thinks of another case has made a
    suggestion.
- **Where the list is argued is the spec, and what bounds it is the intent.** A new rule, `CON_23`, forbids
  a criterion whose outcome ranges over cases without listing them. `CON_16` is unchanged and now reads
  against the list: a case the intent's words name and the list leaves out is a gap, unless it is named in
  `Out of scope`. A case the intent does not name is a suggestion, and taking one in widens an outcome,
  which D-128 sends to a successor.
- **The person approving the spec approves the list.** That is where the decision about which cases count
  belongs, once, rather than with every fresh reader at every stage.
- **The shape holds a cycle opened under it**, as D-128's does: one whose spec has no round yet, or whose
  first round records the release that wrote it (D-131).

**Why.** Several of the hosting cycle's (`20261027_2358_17`) blockers were a case the criterion never named.
*Focus from only one starting place* is a starting state; *never checks the 429 has no body* is a response
the criterion did not mention. A criterion that does not say which cases it covers lets each reader bring
their own list, each fresh reader thinks of a case the last one had not, and nothing in the document says
where the list ends. D-127 stopped one form of this at the plan, the proof a reader imagines fooled. The same open end remained in any rule that ranges over cases. One governed solution's own constraint on
recorded failures is one: "every failure a user can meet" grows with whoever is reading. With the cases
listed, "wrong" means a listed case is unmet, which a reader can point to, and "better" means a case not
listed, which a reader can only propose.

**Rejected.**

- *An instruction to every reader to block only on what is wrong.* It names the line without drawing it.
  Readers disagree about what is wrong exactly where a criterion is open, so the instruction would be
  applied as unevenly as the rules it corrects.
- *Rewriting each open-ended rule.* A solution's own rules are its person's to write, and a rule written
  next year would reopen the gap.
- *Given/when/then as a required form.* What matters is that the cases are closed, not the syntax. The spec
  skill shows the form and requires only the list.
- *A cap on cases.* A cut belongs to slicing (D-125), as D-128 found for outcomes.
- *Judging the list's completeness mechanically.* Whether the intent names a case takes reading. The shape
  check confirms only that a list is there.
- *Letting a later stage add a case it finds missing.* That reopens the spec from below with every round,
  which is the loop this closes. A missing case is a steer (§3.2) or a successor.

### D-131 — A cycle runs on the release it opened on

**Governs:** §9, §12.2, §13

**Decision.** A solution pins the `sdlc` binary in a local tool manifest, `.config/dotnet-tools.json`, which
`init` writes and in which it owns only the sdlc entry. **The global `sdlc` hands every command on to the
release the directory pins.** Started inside a solution whose manifest names another release, it starts that
release with the same arguments, the same working directory and the same standard streams, and returns its exit
code. When that release has not been restored on the machine yet, it restores it first, writing restore's output
to standard error. So every skill, hook, guide and panel keeps saying `sdlc`. Every cycle plans and builds in a
worktree of its own (D-105), and that worktree's branch carries the manifest it was cut with. **A cycle
therefore runs on the release it opened on.** A bump is `dotnet tool update --local MofonCode.Sdlc.Cli
--version <release>` followed by `init`, committed on the integration branch. It reaches a cycle in flight only
when that cycle merges the integration branch, which is a person's choice. The generated pipelines run `dotnet
tool restore` and read the version from the manifest, so the version is written in one place. A pipeline in a
solution that pins nothing stops and says to run `init`.

The binary is published to nuget.org by `.github/workflows/ci.yml`, using trusted publishing. It was `release.yml`,
with a release cut by a pushed tag, until D-135 made one pipeline of it:
- A merge to main (master until 0.36.9) publishes that release once a person approves it.
- A push to `development` that changes what ships (another branch until D-136) publishes `<release>-preview` once a person
  approves it, and tags the commit with the same name. A preview carries no counter, so a version has one, and the next is the next patch; a
  push that ships a change without moving the patch is refused rather than skipped. A run number was the
  first answer, and it gave a pin a name that said nothing about what it held.

Either way, every published binary has a git tag naming the commit it was built from.

**Since D-197** this repository has no preview and no `development`: `cd.yml` publishes a merge to main that ships,
once a person approves it, as `<major>.<minor>.<build>`, and tags it. The pin, the handoff and the packed plugin are
unchanged.

Every findings round records the `release` that wrote it, in an optional field that is hashed only when present
(D-107), so a ledger written before this still verifies. The status panel says when a cycle's rounds were
written by more than one release. As a session starts, the plugin hands the binary its own directory, and **the
binary says when the skills loaded are not its release** (`sdlc hook --event session-start`). It compares the
release's numbers only, so a preview and its release are one. It tells the agent not to work around a command
the binary lacks, and it never refuses.

**The skills ride in the package, so the same pin holds them.** The tool package carries the plugin beside
the binary: the skills, the hooks and both manifests. `sdlc claude [args]` starts Claude Code with
`--plugin-dir` pointed at that copy. Through the handoff it is the pinned release that does this, so a
session started in a cycle's worktree runs that cycle's skills, its hooks and its binary, all one release, from
the folder the pin was restored into. Claude Code loads a `--plugin-dir` plugin over an installed one of the
same name. The release that starts the session drops the handoff's marker from the session's environment,
since inherited it would stop every hook at the global binary. The factory starts every session this way and
installs no plugin. A session started with plain `claude` loads whatever plugin the machine has installed, and
the session-start check says so when that is another release.

Probed on 2026-11-04, before it was built. `claude -p --plugin-dir` was run in an untrusted folder with a
0.34 plugin installed for the user and a copy whose manifest said 0.99.0, one skill's description marked.
Claude Code logged that the `--plugin-dir` plugin overrides the installed version, and it registered three
hooks, the copy's, not five. The session saw the marked description and all eighteen skills. The copy's
session-start hook read its own manifest through `${CLAUDE_PLUGIN_ROOT}`, and the mismatch reached the
model word for word.

**Why.** One governed solution's hosting cycle (`20261027_2358_17`) stayed open while five releases shipped, from
0.32.1 to 0.36.0. The binary and the plugin were installed once for the whole machine, so a bump moved every
solution and every cycle in flight at once. Bumping therefore looked like it meant abandoning a cycle. The
steer session found an interrogate skill newer than its 0.34 binary, which had no `round prompt` and no
`round collect`, and it wrote its own reader scripts to run the rounds. None of 0.36's per-criterion rows
(D-119) ever applied to that cycle. Every round recorded `framework_version: 1.0.0`, which is the envelope's
format and not the release, so the record could not show any of this.

**Why this revisits D-37.** D-37 rejected the manifest for two reasons, and named when to revisit it: once
the package was published.
- *The package was on no feed.* It now has one.
- *A local tool is spelled `dotnet sdlc` while every caller says `sdlc`.* The handoff keeps one spelling: the
  global tool stays the only name anyone types, and it decides nothing but which release runs.

D-37's pinning argument carries over unchanged, and it is stronger here, because the pin now holds per branch
rather than per pipeline file.

**Why a handoff and not a refusal.** A global binary that refused inside a solution pinning another release
would stop every hook call until somebody reinstalled it, and a hook that stops running permits everything.
Handing on gives the same pin with nothing to remember.

**Why the package and not a marketplace pinned per project.** Claude Code keeps one clone of a marketplace
per machine, under its name, and does not document what happens when two projects pin that name to two refs.
That is exactly a cycle's worktree beside its integration branch, one release apart. A project marketplace
also applies only in a folder somebody has trusted interactively, and the factory is never that. The package
is already restored once per release into a folder of its own.

**Why preview tags.** A preview binary with no tag can only be traced to a branch, which moves. The tag names
the commit its skills were packed from.

**Rejected.**

- *One install per machine, as today.* That is the cause described above.
- *Calling `dotnet sdlc` from the hooks and the skills.* That is D-37's two-spellings objection, and the
  handoff answers it without anyone learning a second name.
- *Refusing a command from a release other than the cycle's.* A security fix has to reach a cycle in
  flight, and merging the integration branch is how it does. The panel says the cycle moved, and the
  person decides.
- *Enabling the plugin per project from a marketplace pinned to a tag.* Two worktrees pinning one marketplace
  name to two tags share one clone, the result is undocumented, and the factory's untrusted folder ignores a
  project marketplace. A probe on 2026-11-04 could not reach the question; the package needs none of it.
- *Copying the skills into each solution.* It pins per branch with no launcher, and it puts the instructions
  governing an agent inside the repository that agent writes to.
- *A preview on every push.* A nuget.org version can be unlisted but never deleted. Previews come only from
  pushes that change what ships.
- *Azure Artifacts or GitHub Packages as the feed.* Both need a credential to read. The repository is public,
  and a governed solution's pipeline should restore its gate with no secret.
- *Repurposing `framework_version` for the release.* That field tracks the envelope's format, and the
  format stays put across releases (§4.1).

### D-130 — A plan proves in a table, and a verify is judged again in place

**Governs:** §4.2, §6.2, §7.1, §15

**Amended by D-165.** A verdict rewritten in place that now reads `blocked` on the evidence the last round judged goes to remediate without a round.

**Extends D-119.** The rows a reader returns per criterion get something on the page to point at.

**Decision.**

- **The plan's proof is a table:** criterion, case, test, and what the test asserts, one row for each case
  the criterion states. A case is one of the things a criterion lists, such as an engine, a device profile,
  a kind of visit or a failure path. The reader judges the rows that are there. It no longer discovers the
  cells that should have been there.
- **Prose is for Shape and Risk, never for the proof.** A test is described by what it asserts, in one
  line, and how it is written is left to the build.
- **A verify is one row per criterion:** the verdict, the test, the quoted assertion and the evidence it
  cites.
- **From the second adjudication on, the verify is judged again in place.** The fresh adjudicator (D-109)
  receives the previous `verify.md` and the open findings. It rewrites only the rows that an open finding,
  or a change in the evidence, touches, and keeps every other row byte for byte.
- **The status panel reports size and refuses nothing:** criteria, proof rows and plan lines.

**Why.** The hosting cycle's plan reached 754 lines. Its proofs were test scripts written in prose, and 40
of the plan's 54 blockers objected to a proof. Each verify pass rewrote all 21 criteria, so each pass
brought new sentences to object to: 16 of verify's 17 blockers cited `CON_08`, and some objected to
sentences that had not existed a round earlier (the Nov 2 review §7b). Fewer words leave fewer places for a
blocker to start.

**Rejected.**

- *Refusing a plan above a size.* Size is a signal. Slicing is where the cut is made (D-125).
- *A fresh verify document every pass.* That is the source of the new prose, and the fresh process (D-49,
  D-109) is kept without it.
- *The build editing the proof table to match its tests.* The table is under the approval's hash. A table
  that turns out wrong is a reopen (D-19).

### D-129 — A plan that rests on how a platform behaves proves it on a probe branch before approval

**Governs:** §3.1, §4.2, §5.4

**Decision.**

- **The plan lists its assumptions.** It gains `## Assumptions proven`: each platform behaviour its Shape
  relies on, with what a probe showed, quoted, and the probe's commit. A plan that relies on none says
  `none`.
- **A probe is throwaway code** on `probe/<cycle id>/<slug>`, outside every cycle worktree. It is never
  merged and never pushed by `pr`.
- **Probes are ungoverned, as any work off a cycle already is.** The pre-tool hook does not hold a probe
  branch, and neither does the turn-end gate.
- **Its output reaches the plan only as quoted text,** so nothing a probe wrote becomes code a cycle ships.
- **The plan skill runs a probe whenever the Shape names behaviour that nobody in the cycle has observed:**
  a framework's render mode, a host's fallback, a library's order of events.

**Why.** Four of the hosting cycle's six reopens were Blazor's Interactive Auto behaving differently from
what the plan said:

1. no server fallback when the browser copy fails;
2. no server connection until `dotnet*.js` has loaded;
3. framework services that differ on each side;
4. a first visit that never starts the WebAssembly host.

Readers can't run Blazor, so 36 plan rounds before the first approval argued about behaviour nobody had
observed. Each reopen then sent intent, spec and plan through their readers again. A probe that answers one
question takes minutes, and a reopen took the rest of a day.

**Rejected.**

- *A spike only after a platform-fact reopen,* as the Nov 2 convergence review proposed. It pays one reopen
  per assumption before it helps, and here that would have been four.
- *Building first and correcting the plan afterwards.* That is code before approval on a branch that
  merges, which is what the gate exists to stop (§5.4).
- *A profile rule for each platform fact.* `PRO_05` does this for one fact (D-116), but a list of them
  never ends, and a probe answers the question the plan actually has.
- *Letting a reader block a plan for an unproven assumption.* What counts as an assumption is the
  author's judgement, and a rule built on that would be the unbounded standard D-127 removes.

### D-128 — A suggestion taken in may sharpen an outcome the intent wants, and never add or widen one

**Governs:** §3.2, §6.5

**Narrows D-97. Uses D-125.**

**Decision.**

- **A person may take a reader's suggestion into the cycle only to narrow or clarify an outcome the intent
  already wants.** That means saying how, for whom, or what failing looks like, inside the same outcome.
- **A suggestion that adds an outcome, or widens one, becomes a successor (D-125) carrying the finding's
  id,** or it is declined. Widening means more states, more devices, more failure paths or more audiences.
- **The skill reads each suggestion as sharpening or adding, and the person decides.** The read-back names
  which is which.
- **A suggestion taken in is written as a sub-bullet beneath the outcome it sharpens.** The intent's shape
  check refuses a top-level wanted outcome that carries `taking in`, so an addition can't come in looking
  like a sharpening.
- **Outcomes a person states in their own interview are theirs, and none of this applies to them.**
- **The shape check holds a cycle opened under it** — one whose intent has no round yet, or whose first
  round records the release that wrote it (D-131). An intent approved in the old shape is not refused by a
  rule written after it, because the only repair would be a reopen.

**Why.** The hosting intent opened with one outcome: show the stock picker on a first visit instead of a
loading line. On Oct 28, nine suggestions from four perspectives were taken in as wanted outcomes, and the
spec came out at 21 criteria. Criterion 11 alone was 62 lines. Every outcome multiplied the cases a proof
had to cover, and every case was something a reader could find missing. The intent skill's own example
recommends taking in. A raised suggestion is real work, and that is why it should keep its id as the next
cycle, not wait in this one.

**Rejected.**

- *A cap on criteria.* It is a cut, and slicing is where cuts are made (D-125).
- *Letting the reader decide what counts as an addition.* A reader judges the document, not a person's
  choices.
- *Declining additions by default.* That drops a finding somebody raised. A successor keeps it.
- *Allowing widening.* Widening is how criterion 11 reached 62 lines.

### D-127 — A proof blocks when it does not reach its criterion, never because a reader can imagine it fooled

**Governs:** §6.4, §7.5, §7.6

**Revisits D-65's premise and leaves its mechanism alone.** **Leaves D-27 unchanged:** nothing is waived.
What changes is what the rule forbids, so under §7.4 each rule is superseded rather than revised: `CON_21`
replaces `CON_06`, and `CON_22` replaces `CON_08`. Both old rules stay on the page verbatim, so a finding
that cited them is still readable against what it was judged under.

**Decision.** `CON_21` forbids a proof that does any one of these:

- it never runs a case its criterion states;
- it asserts something other than the outcome its criterion names;
- it cannot fail when that outcome is absent. To block on this, the reader names the specific defect and
  where in this change it would arise.

A weakness that needs a defect the reader has only imagined is a **suggestion**. Examples: an assertion that
could be tighter, a starting state not tried, a field not read. `CON_22` changes `CON_08` the same way:
a claim the verdict relies on blocks when its evidence is missing or shows something else. Prose the verdict doesn't
rely on is a suggestion, and D-130's rows leave little of it. The per-criterion rows stay (D-119): the sweep
is still exhaustive, and what is narrowed is what counts as a gap. The plan skill's test of a proof changes
from *"what would have to be true for this check to pass while the criterion is unmet"* to *"which case does
this check never run, and which outcome does it never read"*.

**Why.** "Could pass while unmet" has no bound. For any test there is a defect it would miss, so a fresh
reader can always find another one, and the document never runs out of objections.

- **The plan.** The hosting cycle's plan took 44 rounds and 54 blockers, 40 of them `CON_06`. From round 8
  to round 43 almost every round raised one or two new ones, and none was ever raised twice. Most objected
  to a proof being fooled, not to it being wrong: *never checks the 429 has no body*, *only checks the name
  contains the text*, *focus from only one starting place*.
- **Verify.** It had 9 rounds, and 16 of its 17 blockers cited `CON_08`.
- **D-65 called this converging.** It counts a rule going answered and then open again, and reads "a new
  instance of the same rule each round" as a sloppy author on a loop that is converging fine. In this
  cycle, a new instance in every round was the loop not converging, with nothing in the counter to show
  it.
- **The fix is the standard, not a stop.** The supply of objections has to be finite. With it finite, D-65
  is the right guard: the same issue coming back is a regression, and a person looks.

**What still blocks, from the same cycle.** F_23 blocks under the new text. The start-failure test served a
corrupted `.wasm`, Blazor's integrity check turned that into a failed download, and the case the criterion
named never happened.

**Rejected.**

- *A limit on rounds, or a hand-off to a person after N rounds.* D-65 rejected a cap for killing the long
  honest reading. The person who owns the framework rejected it again on Nov 4: the loop runs until the
  document is right.
- *Judging blockers only on changed sections after round 1.* A missing criterion has no section to change.
  An upstream move makes unchanged text wrong (D-21). D-101 keeps blockers unlimited for that reason.
- *An `accepted:` line on the approval.* D-27 removed exactly that.
- *A third severity for "a gap, but tolerable".* D-30.
- *Sizing alone.* Smaller cycles shrink the supply of cases, but the unbounded standard still produces an
  objection a round on any proof that isn't trivial. Both levers are needed.

### D-126 — A blocker says where it is, and the panel says which of its blockers are new

**Governs:** §6.1, §14

**Decision.** Every surface that shows an open blocker — the status panel, the approval draft, the
approval refusal and the gate refusal — shows its `locus` as a `Where:` line beside the gist and the
`Fix:` (D-110): the first place in full, and how many more. The status panel groups blockers by the rule
they cite, printing the rule's line once, and ends them with `sdlc findings <id> --stage <artifact>
--blocking`, which prints the statement and every place. `sdlc findings` takes `--blocking` and
`--finding <fid>`. From the second round the panel adds a `Turnover` row: of the open blockers, how many
are new, carried over or came back, and how many raised earlier are settled. The brief panel names each
open blocker by its gist, five at most.

The readers are asked for a locus a person can follow — the section, the criterion or proof number, and
words quoted from the sentence, several places separated by `; ` with the most important first — and for a
gist that says why what set it off fails, not only what it was. The skills that report a cycle that
stopped — `verify` on `blocked`, `batch-build`, a `pr --draft` body — name each criterion marked Not met
and each open blocker by its gist, never a count; `refine` names the place it changed; `propose` gives
each finding id it cites a line of what it objected to.

**Why.** In one governed solution a verify blocked for eight rounds, and what the person saw was three findings
each printed under the same rule's line, with a gist and a fix and no way to find the sentence objected
to. Every reader had written a precise locus — the criterion, the bullet, the diff lines — and no renderer
printed it. The full statement was one command away and nothing named the command; that command printed
175 findings for the plan. And the history (`r1: 2 blocking - … - r8: 3 blocking`) could not say that
every round's blockers were new and all twelve earlier ones answered — the shape of a document too wide
to prove in one pass, which wants a smaller cycle rather than another refine. The brief panel each stage
ends on said "blockers 3" and nothing a person could act on.

**Rejected.**

- *Showing the statement on the panel.* D-110 took it off for burying the gist and the fix; nothing about
  that changed.
- *Truncating the locus to a width.* A cut location cannot be followed. The first place is kept whole and
  the rest counted.
- *Asking readers for a shorter locus.* What makes it useful is precision, and the full list stays in
  `sdlc findings`.
- *A warning when every blocker is new.* A long honest interrogation is not a fault (D-65); the row
  states counts and the person decides.
- *Requiring a gist on suggestions too.* D-110's reason stands; the skills that list suggestions write
  their own line of what each found and where, in a report file the person checks against the list.

### D-125 — Work is sliced into atomic cycles before any opens, and what waits is a successor, not a cycle

**Governs:** §3.1, §3.4, §10.4, §16

**Amended by D-206.** A successor is ready once what it succeeds has its passing verify committed to the branch the work builds onto: the integration branch, or a series' branch inside a series.

**Amended by D-161.** A status panel names at most two ready or stuck successors whichever cycle it is about,
then those its own cycle brought, and counts the rest.

**Superseded in part by D-147.** A person asking for the next wave starts every successor that is ready, through
`/sdlc:next`, rather than naming each; nothing starts one unasked. And by D-145: a plan found at the plan to need a
sibling's code is parked, keeping its spec and plan, rather than becoming a successor.

**Revisits D-25.** D-25 rejected a `split` skill, and deferred rather than rejected *"a read-only advisor that
proposes how to cut an intent and writes nothing"*. This is that advisor, with the definition D-25 did not
have, and it reverses §3.1's *"no tooling accommodates splitting"*. **Widens D-83 and D-87:** one plan pull
request may admit several cycles sliced together, and the admission check accepts them with the successors
the slicing wrote. **Extends D-89:** `successor:` is a lead. **Leaves D-84 and D-86 unchanged:** every cycle
builds from the same base, alone, into a pull request of its own, and the factory reads nothing new.

**Decision.**

- **Slicing.** `intent` may first propose how to slice the work into **atomic** pieces, called **slices**. A
  piece is atomic when it can be built, verified and merged against the integration branch as it stands,
  without any other open cycle. The person accepts the slicing once; they may merge pieces or mark one atomic,
  and nothing is sliced unattended. There is no floor on how small a piece may be.
- **Predecessors and successors.** A piece that needs nothing unmerged opens as a cycle and runs the full chain
  as usual. A piece that needs another piece's code is a **successor**:
  - it is a file, `.sdlc/successors/<slug>.md`, and not a cycle;
  - its `succeeds:` lists what it waits for, as cycle ids or `successor:<slug>` for a piece that is not a
    cycle yet; `sliced_from:` names the lead the slicing began from, and `mirror:` may name a work item;
  - its body is the interview so far — `## Outcome` and `## Why` — and never a spec or a plan;
  - it is never interrogated or approved while it waits.
- **How a slug resolves.** When a successor becomes a cycle, that cycle's intent records
  `lead: successor:<slug>`. Every reference to the slug then resolves to that cycle, and nobody edits the
  files that named it.
- **When a successor is ready.** It is `ready` when everything in `succeeds:` resolves to a cycle on the
  integration branch with a passing verify; `waiting` while anything does not yet; `stuck` when it waits on an
  abandoned cycle; `unresolved` when it names a cycle or slug that does not exist. Worked out from the record
  on every read and never stored (D-115's reasoning). A loop through `succeeds:` is refused, naming the loop.
- **Starting one.** A person starts a ready successor with `intent --from successor:<slug>`. The interview
  resumes against the code that merged, and opening the cycle deletes the file on the new cycle's plan branch.
  `sdlc successor start` refuses a successor that is not ready; nothing starts one on its own.
- **Admission.** Before admission the claim graph compares the plans sliced together:
  - files two plans both name are reported;
  - a file one plan names without creating it, absent from the base, that a sibling's plan marks `new`, makes
    that plan depend on the sibling, and it is refused until it becomes a successor.

  One plan pull request, from `slices/<slug>/plan`, admits every plan sliced together that is approved, with
  the successors the slicing wrote. The binary composes that branch from the siblings' plan branches — they
  touch disjoint cycle folders, so composing them cannot conflict — and merging it deletes it. The admission
  check is still chosen by the diff: every path a cycle's planning documents or a successor file, every cycle
  in it checked for admission, and the pull request refused if any one fails.

**Why.**

- **Size predicted convergence.** In one governed solution's first four cycles, the one with 14 criteria closed in 19
  rounds with no reopen. Those with 17–22 criteria took 61–76 rounds and 2–5 reopens each, because readers found
  one uncovered case per round across a matrix that grew with every criterion.
- **A size threshold was weighed and set aside.** "Large" cannot be defined without a judgement, and a check
  whose job is finding size problems finds them. Slicing works from the other end: independence is a question
  with an answer, and the claim graph checks it again once plans name their files.
- **This answers D-25's objection without its rejected `after` field.** The objection was cycles that cannot
  be built in isolation. Every cycle that exists here can be built now, and the waiting is done by files that
  are not cycles, so `status`, `batch-build` and the factory still see only cycles meant to move.
- **A successor holds an intent's substance, not a plan's.** An intent states a problem, which survives its
  predecessor's build. A plan written now would describe code that does not exist yet, which is the failure
  behind three of one governed solution's reopens.
- **The slicing reaches the team through review.** Successors ride the plan pull request, so the rest of the
  work is reviewed beside its first plans.

**Rejected.**

- *A plan-size warning with a resize advisor.* "Large" has no definition a binary can hold without a threshold
  picked by judgement.
- *A floor: a piece must deliver an outcome somebody would notice.* A judgement, so the same draft would be
  sliced differently on two runs. Thin pieces are the person's to merge when they accept the slicing.
- *Strict independence with no chains.* A feature built in layers could not be sliced at all, so the largest
  features would stay whole.
- *Successors as cycles with an `after` field.* D-25's rejected ordering, and every surface that reads cycles
  would meet cycles that cannot move.
- *The slicing in the tracker, with predecessor links.* Not every solution declares a tracker, and readiness
  would rest on a host's API. A successor may name a work item as a mirror; the file is the record.
- *A successor holding a spec or a plan.* Above.
- *A stored readiness — `ready: true` written when a predecessor merges.* A second copy of what the record
  already says, and the step that writes it is one somebody forgets.
- *Slicing unattended, in the factory, or starting a successor once it is ready.* Splitting is a scoping
  decision and belongs to a person (D-25), and the factory does four things (D-84). The sitrep says which came
  ready; a person starts them.
- *Stacking a successor on its predecessor's unmerged branch.* D-86's stack again: rejecting the first would
  invalidate the second.
- *One build pull request for the slices of one intent.* Rejecting one would cost the rest (D-84).
- *Choosing the admission check by the `slices/` branch name.* A label the author chooses (D-87).
- *Calling them drafts.* `sdlc draft` already names what is drafted for a person to place. *Calling slicing
  refinement:* `refine` already names applying a round's findings. *Split* would read as relitigating D-25's
  `split` skill.

### D-124 — The diff a verify judged is rebuilt from git, and never committed

**Governs:** §4.5, §16

**Amended by D-168.** The files a proof rests on outside the change are rebuilt beside the patch, the same way.

**Extends D-92:** that entry took the build log and the runner's output out of git and kept `tests.json`,
`base.sha` and the chain committed. The patch joins the log: `diff.patch` is a working file, written for the
verify to read and ignored by git. **Changes D-92's evidence hash** from a hash of the stored patch to a hash of
the diff the binary rebuilds from two recorded commits. **Leaves D-107 unchanged:** a merged cycle is never
rewritten, so a cycle whose patch is committed keeps it and is checked the old way.

**Decision.**

- **`sdlc evidence` records the commit the build is measured at**, `head.sha`, beside `base.sha`, and refuses
  while a file outside `.sdlc/` is uncommitted. The patch is `git diff <base> <head>` with `.sdlc/` left out —
  committed state, never whatever the working tree happens to hold.
- **The evidence hash covers `tests.json` and that rebuilt diff.** The verify round records it, and
  `verify-chain` rebuilds the same diff from the same two commits and compares. A cycle with no `head.sha`
  recorded its evidence before this, and its stored patch is hashed as before.
- **A checkout without the patch gets it back.** `sdlc round prompt` and `sdlc evidence check` write
  `diff.patch` from the two commits when it is missing, so a fresh clone reads the same patch the build did.
- **The cycles directory's ignore file carries the pattern**, appended to an older file the next time a cycle
  opens, the way D-92's patterns arrived.

**Why.** The patch was a copy of what git already holds, the largest file a cycle committed — 56 KB to 892 KB
in one governed solution's — and the only file in a finished cycle nothing reads after the merge. Rebuilding it also ties
the verify to commits rather than to a file anyone could rewrite beside them: the chain now checks that the
verify judged the code at `head.sha`, not only that two files still hash the same.

**Why commit first.** Without a commit there is no `head` to name, and a hash over the working tree cannot be
rebuilt from a clone. The build skill already committed before recording; this makes the binary hold it.

**What it costs.** A clone must reach both commits: the pull-request pipeline fetches full history, and so does
the factory's. After a squash merge `head.sha` names a commit the integration branch does not hold, which is
harmless because nothing checks a merged cycle — and why nothing later should be built on reading one.

**Rejected.**

- *Collapsing intent, spec and plan into one document after verify.* The approval hashes each, and the plan is
  the one record of what the model planned, which is what improving the framework reads.
- *A generated record per cycle.* With the plan and the findings kept, it repeats them.
- *A sweep that deletes the patch after merge.* A pull request per sweep, and git's history keeps the bytes.
- *Hashing the working tree instead of commits.* A clone cannot rebuild it.
- *A commit the binary makes itself before recording.* A commit nobody asked for, hidden in a recording step.

### D-123 — A plan reopened after admission is amended on its plan branch and admitted again by its own pull request

**Governs:** §5.2, §10.4, §10.5

**Extends D-19:** a reopen is still how a wrong plan is recovered; this says where it happens once the plan
has reached the integration branch. **Uses D-87 unchanged:** the amendment's pull request changes only
planning documents, so it gets the admission check. **Leaves D-84 and D-85 unchanged:** the factory still
builds approved cycles with no verify, and any `cycle/<id>/` branch on the remote still holds one back.

**Decision.**

- **Where the amendment happens.** Once a cycle's plan is on the integration branch, a reopen happens on
  `cycle/<id>/plan` started afresh from the integration branch — never on a build branch. There it is
  reopened, steered or refined, interrogated, and approved again. `sdlc draft approval <id> --reopen` run on
  the cycle's build branch while its plan is on the integration branch is refused, and the refusal names the
  route. `sdlc branch <id> plan` refuses to carry on on a plan branch that lacks the approval the integration
  branch holds: it is left over from earlier planning, and an amendment made there amends a plan nobody reads.
- **How it is admitted.** `pr --plan` opens it as an amended plan: the title says so, and the description
  leads with each reopen's reason from the ledger.
- **The build branch is the person's choice.** Every build made before the amendment predates the approval
  that now stands, so `verify-chain` refuses its verify either way (D-19):
  - **keep it** to continue by hand — merge the integration branch into it to take the amended documents,
    and build, record and verify again; the branch keeps holding the cycle back from the factory;
  - **delete it**, and the factory builds the amended plan on its next run.

  The factory never resumes another build's branch.
- **What reports it.** The queue, the sitrep and `sdlc status` name a build branch whose approval ledger does
  not hold the approval standing on the integration branch, with both choices.

**Why.** The integration branch is what the team and the factory read. A reopen made on a build branch left
one governed solution's hosting plan three reopens out of date on `development` for three days, with nothing there
saying so, and the amended plan reached reviewers only inside a code pull request. Its own pull request puts
each reopen's reason in front of a reviewer when it happens, and merging it is what queues the amended plan
(D-83).

**What it costs.** One more pull request per reopen after admission — a planning-only one, checked in
seconds. A person continuing by hand merges the integration branch into the build, which is a merge they
would have needed before their own pull request anyway.

**Rejected.**

- *Pushing the reopen with the build branch.* The team meets the amended plan inside a code pull request,
  and the factory cannot take the cycle while the plan on the integration branch is the withdrawn one.
- *The factory resuming the earlier build's branch.* That code was written to the plan that was reopened;
  resuming it unattended builds on a premise a person just withdrew. A person who wants to keep it continues
  by hand.
- *One pull request for the amendment and the code.* Rejecting the code would reject the amendment with it,
  and the amendment would wait on the build.
- *Withdrawing the approval on the integration branch by a pull request of its own, before the amendment.*
  Two pull requests where one says the same thing, and the queue already passes over a cycle with a plan
  branch on the remote.

### D-122 — A stage's hand-back names a new session

**Governs:** §15

**Superseded by D-158, then D-178.** Only the hand-back before the build named a new session (D-158), and since
the build runs in a process of its own, none does (D-178).

**Decision.** Every stage skill's hand-back says the next stage runs **in a new session**, and `sdlc
status` says so beside the next command it names. It is a sentence, not a mechanism: nothing refuses a
stage run in the session that ran the one before it.

**Why.** Over fourteen days of one solution's threads, 68% of the tokens went to conversation rather
than judging. One session carried a cycle for days at 400k to 967k tokens of context, and rebuilt that
context after every idle wait and every "the limit reset, continue" — 106 rebuilds, about 55M tokens on
their own. It averaged about 37M a day; a day run one stage per fresh session cost about 1M, with the
same rounds. The cheapest place to say so is the line a person
reads at the moment they are deciding whether to type the next command.

**Why this is not the instruction D-109 rejected.** D-109 rejected *telling the person to run verify in a
new session* as the way to get a verdict nobody invested in, because a rule asking to be remembered is no
mechanism and `batch-build` has no person to remember it. That stands: the fresh adjudicator is still the
mechanism. This is a cost, not an independence, and a cost a person forgets to save is a cost, not a
defect.

**Rejected.**

- *Refusing a stage in a session that ran another.* No host's payload says which session a call is in,
  and guessing from what it does carry is the inaccuracy D-46 refuses.
- *A task-list item for it.* D-80's list stops at the hand-back on purpose, so the next stage is not
  shown as already decided.

### D-121 — Each cycle records what its readers cost, outside the chain, and a number a host does not report is `null`

**Governs:** §6.2

**Decision.** A cycle carries `findings/usage.json`, committed beside the ledgers. It holds, for each
recorded round, the artifact, the round, when it was recorded and the host, and for each reader that round
ran: its role, model, effort, prompt bytes, input tokens, cache writes, cache reads, output tokens, turns
and seconds. `sdlc round collect` (D-117) reads each reader's usage from the host's own result and puts it
in the round file it drafts; `sdlc round --from` appends it **when the round is recorded**, so a round
never recorded leaves no usage. A number the host does not report is `null`, never 0. No dollar figure, no
reader text, no user or machine name. `sdlc status` and the convergence report show tokens per round and
per document, weighting them on display.

**Why.** The review that found where two weeks went had to rebuild it from 640 MB of transcripts with a
scratchpad parser. Which reader costs what is the evidence the next release's choices — which readers run
on which rounds, on which model — have to be measured against (§19), and nothing recorded it. A cycle's
cost per document beside its rounds is also what a person deciding whether to run another round can
weigh, which a round cap would only have guessed at (D-65).

**Why outside the chain.** D-107 chains what was judged. Cost is not judged, nobody is held to it, and a
host that reports one more field would otherwise change a hash an approval anchors. The ledgers stay
untouched, and the hook does not deny the file, for the reason `theme.json` is not protected.

**Why `null`.** Zero is a measurement. A host that does not say how many tokens it cached has not said
none, and a total that reads it as none understates every cycle on that host.

**Rejected.**

- *Inside each round in the ledger.* The chain's subject would grow a field nobody judges.
- *Ignored by git.* Then the factory's cycles and other people's are invisible to whoever reads the
  record, which is the view this exists for.
- *Dollar figures.* Prices change and depend on the plan, so a stored cost is wrong on the day it is read.
  Token counts are facts; the weights are applied when shown.
- *Appending at collect.* A round abandoned after collect would leave usage for a round that never
  happened.
- *Whole sessions.* A session's spend is the host's transcript format and the conversation's, not the
  cycle's. `tools/Sdlc.UsageReport` reads that.

### D-120 — The evidence pre-check reports, and never refuses

**Governs:** §4.5

**Decision.** `sdlc evidence check <id>` reads `verify.md` against the recorded evidence and lists every
name it cites in backticks that appears in none of the evidence — `tests.json`, `diff.patch`, `coverage.json`, and the build log where there is one — and every test it claims
passed that `tests.json` does not record as passed. It always exits 0. `verify` runs it before the
adjudicator's verdict goes to a round, and the reader of that round still judges `CON_08`.
`sdlc evidence` also records the platform the tests ran on in `tests.json`.

**Why.** Twenty-eight of one cycle's verify blockers cited `CON_08`, and the cheapest of them were a
quoted assertion that was not in the diff, each found by a reader paid to read 320k tokens of evidence.
A string match finds those for nothing. Several more were "the run was on Linux" with nothing in the
evidence saying where it ran.

**Why it never refuses.** A backticked name is a test, a type, a file, a log line or a setting, and a
string match cannot tell which one a sentence means. A refusal on that guess would block a correct
verdict on a false positive, and the only way past it would be rewording the verdict to satisfy a grep.
Whether a claim rests on its evidence is a judgement, and it stays the reader's (§2.3).

**Rejected.**

- *Refusing at the merge.* The same false positives, found later and by a pipeline.
- *A rule.* `CON_08` already forbids the claim. The check finds instances; it is not a second rule.

### D-119 — A rule judged one criterion at a time says so, and the reader returns a row for each

**Governs:** §7.1

**Decision.** A constraint may carry `Judged: per criterion` — each of the spec's acceptance criteria —
or `Judged: per outcome` — each of the intent's wanted outcomes and must-not-change items. For each such
rule in force on the artifact being judged, the rules reader returns one row per criterion or outcome,
met or not and why, beside its findings. `sdlc round collect` refuses an answer missing a row, or one
holding a row judged unmet that no blocking finding citing the rule accounts for. The rows are the
reader's working and are not recorded; the findings are the record. `CON_03`, `CON_06` and `CON_08` are
judged per criterion and `CON_16` per outcome. A solution's own `constraints.md` may use the field.

**Why.** One plan took thirty-seven rounds, `CON_06` was cited forty-nine times, and each round surfaced
one more inadequate proof. The prompt already said "a finding that names one instance of a repeated
mistake hands the next round the second", and the loop did it anyway: advice about thoroughness is read
as advice. A row per criterion makes every weak proof visible in round one, and a missing row is
countable, so it is the binary's to refuse (§2.3).

**Why on the rule.** Whether a rule is judged item by item is a fact about the rule, and the rule is
where every tier keeps its facts. A list of ids in the binary would be a fourth place a rule lives, and a
solution could not mark its own.

**Rejected.**

- *A round cap.* D-65, and the reasons stand.
- *Handing back after two rounds that do not reduce open blockers.* D-65 rejected its cousin; revisit it
  only if rows do not bring plan rounds down.
- *Recording the rows in the ledger.* The chain's subject would grow a shape nothing downstream reads.

### D-118 — A reader is started with no tools, no session file, and JSON output

**Governs:** §2.5, §12

**Amended by D-183.** The binary starts the readers too, as `sdlc round run`; no skill types the launch.

**Amended by D-163.** The rules reader and every perspective also take `--append-system-prompt-file shared.md`, the rules reader starts a few seconds before the rest, and every reader starts from a directory outside the repository.

**Decision.** On Claude Code every fresh reader — an interrogation's, the reconciler, the adjudicator,
`propose`'s — is started as:

```
SDLC_READER=1 claude -p --output-format json --tools= --strict-mcp-config --no-session-persistence
```

with the prompt piped in. `propose`'s readers answer the session rather than a round, so nothing collects
them, and they take `--output-format text` with the same flags otherwise. **`--tools=` and never `--tools ""`**: Windows PowerShell 5.1 drops an empty
argument, so the second spelling there reaches the host as a flag with no value and the reader quietly
keeps its tools. Measured on this machine, the first spelling gives the tool-less prompt in both shells
and the second does not in PowerShell. Every input a reader needs is in its prompt, the build log included
on a verify. The invocation lives in the skills, which are where a host's spelling belongs, and not in
`SupportedHosts`: the binary still has no consumer for it (D-46).

**Why.** A reader judges what it is handed, so a tool is only a way to read something it was not. Turning
them off makes that a guarantee rather than an instruction — a verify reader cannot open the source — and
it removes the tools' share of every reader's prompt: measured on a two-word prompt, 26k tokens fell to
7k. A hundred and forty readers in one solution had used tools anyway, up to 175 calls in one. No MCP server is a reader's business either, and a reader's session file is never resumed,
so it is 640 MB of transcripts nobody reads. JSON output carries the host's usage, which D-121 records.

**Why `json` and not `stream-json`.** One session launched its readers with `stream-json` because a red
build's turn-end gate answered the reader's last turn, so the text output held the gate's reply and not
the verdict; the stream kept the message before it. D-109's mark lets a reader's turn end, which is the
fix for that, and one result object is what collect reads.

**Rejected.**

- *`--bare`.* It drops most of the harness too, but needs an API key, and a subscription signs in with
  OAuth.
- *Model and effort per reader now.* Unmeasured, and it is the judging being cut. Past readers' prompts
  are in the transcripts, so a replay can measure it first (§19).
- *Having the binary launch the readers.* It would name one host's command line inside the binary.

### D-117 — The binary composes every reader's prompt and collects every reader's answer

**Governs:** §2.5, §6, §6.5

**Amended by D-183.** The binary starts the readers too, as `sdlc round run`; no skill types the launch.

**Amended by D-163.** The shared block is written once, as `shared.md`, and the rules reader's and each perspective's prompt file holds only its own part.

**Amended by D-162.** `round collect --answered` and `--withdrawn` copy the earlier findings the session settles in from the ledger word for word; the session still decides which.

**Decision.** `sdlc round prompt <id> <artifact>` writes each reader's prompt for a round into a
directory — the rules reader's, one per active perspective, and once those have answered the
reconciler's. On a verify it writes the adjudicator's too. Each prompt holds the block every reader of
the round shares first, in one byte-identical order — `techstack.md` on a plan, the document above,
the spec and the evidence on a verify, then the document — and its own instructions last: the rules and
the judging prompt for the rules reader, the perspective's method for a perspective. `sdlc round collect`
reads every reader's answer from that directory, validates it, numbers new ids past the ledgers, applies
the reconciler's restatements and pairs, and drafts the round file. The session adds the dispositions of
earlier findings (D-49) and records with `sdlc round --from`, as before. `sdlc round verdict` writes
`verify.md` from the adjudicator's answer byte for byte, and refuses an answer that is not a verify
document. The prompts move out of the skills into resources embedded in the binary.

**Why.** The agent pasted files into prompts by hand, from the skills' prose, then parsed each reader's
output and wrote the round, at whatever context its session had reached. One session wrote throwaway
scripts to do it — a round helper, a carry, a heal. That is the most expensive kind of turn spent on the
least judgement, and a prompt assembled from prose differs between runs, so no two rounds were judged
from the same text and no prompt could be cached or replayed.

**Why this answers D-58's rejection.** D-58 rejected *having the binary assemble the prompt* because a
command that built it "would need its own model and credentials to be worth anything", which is D-01's
argument about why a tool call is not a fresh reader. That argument is about *judging*. Assembly is
deterministic — which files, in which order, under which headings — and needs no model; the reader is
still a fresh process the skill starts. What D-58 kept the binary away from was the verdict, and it
still is.

**Why the shared block holds no rules.** A perspective reader is given its own method and the rules it
may block on, not the constraint set, and putting the rules in the shared block would change what every
perspective judges. So the rules travel in the rules reader's own part, and the shared prefix is the
document, its upstream and the evidence, which are most of the bytes anyway.

**Rejected.**

- *The binary launching the readers.* D-118.
- *The binary writing dispositions.* Whether an earlier finding was answered or withdrawn is the
  session's to record from the refiner's report (D-49).
- *Leaving the reconciler's answer for the session to apply.* Carrying a finding under a standing id,
  at its disposition, in the ledger's words, is a lookup.

### D-116 — A plan adding script to a Blazor page names the Blazor mechanism it could not use, as `PRO_05`

**Governs:** §11.1, §11.5

**Decision.** `PRO_05` joins `dotnet-default`. A plan that adds JavaScript to a Blazor page beyond a
module collocated with one component and loaded from `OnAfterRenderAsync` names, for each need the
script meets, the Blazor mechanism that covers it and why it falls short — or the spec criterion no
Blazor mechanism can meet. It asks for an argument; it does not forbid a script.

**Why.** One governed solution's first prerendered page planned a page-wide script that started Blazor by hand,
rewrote the address of `blazor.web.js`, held a pick made before the page was live, kept focus across
going live and reported a browser copy that failed, with a CSS-revealed fallback that recorded itself
through an image request. The plan argued the script against `DEC_07`, which allowed one interop
module, and `CON_19` was satisfied: a departure from a recorded decision, said and argued. Nothing
asked what Blazor already did, and `CON_15` could not, because a page with a script of its own is
still a Blazor page and departs from no row. Sixteen rounds followed; about fifteen findings were
defects inside the script, and each remedy grew it. A person then replaced it with
`RendererInfo.IsInteractive`, the template's `ReconnectModal` and a JavaScript initializer, and
narrowed the criteria that had forced it. What forced it was criteria asking for more than the
framework does, and a plan that had to say so would have put them in front of that person in the
first round rather than the sixteenth. A global rule could not name Blazor (§7.2), so this is the tier.

**Rejected.**

- *A global rule: prefer the declared framework's documented mechanism.* "Documented mechanism" names
  nothing a reader can check a plan against, so it would block on taste. If a second stack shows the
  same habit, a rule of its own there is the evidence for generalising.
- *Forbidding page-wide script outright.* Some needs only a script meets, and the solution that wants
  "never" says so in its own decisions, as one governed solution did.
- *A declared-default row, "browser scripting".* A row buys an argument under `CON_15`, and the plan
  that prompted this argued well against what it departed from. What was missing was the comparison
  with the framework's mechanism, which a row does not ask for.
- *Capping the rounds, or a reader asking whether the shape is the problem.* The rounds are deliberately
  uncapped (§6.2). A reader asking about the shape would serve every stack and is a separate question.

### D-115 — A cycle's suggestions live in one ledger, each concern once, with a status worked out from the record

**Governs:** §3.4, §6.1, §6.2, §16.1

**Amends D-107** — its ledgers keep the blocking findings and stop taking new suggestions. **Extends D-97**
— a suggestion is still taken in or declined only by a person, in the intent, by its id; what changes is
that the listing can now say which. **Extends D-108** — its reconciler matches a restatement across the
cycle's documents, not only within the one judged. **D-49 is unchanged**: no person and no author moves
where a suggestion stands on a document.

**Decision.** `findings/suggestions.json` holds every suggestion a cycle's readers raise, against any of
its documents, **each concern once**. It is written only by `sdlc round`, and the hook denies it to every
agent write, as it does a ledger.

```json
{
  "id": "accessibility.S_07",
  "perspective": "accessibility",
  "gist": "A canvas chart gives a screen-reader user nothing to read.",
  "statement": "…",
  "remedy": "…",
  "history": [
    { "artifact": "intent", "round": 1, "event": "raised" },
    { "artifact": "plan",   "round": 2, "event": "raised" },
    { "artifact": "intent", "round": 5, "event": "answered" },
    { "artifact": "intent", "round": 7, "event": "raised" }
  ]
}
```

- **The id is the cycle's, not the artifact's, and ends `S_nn`.** Blockers keep `F_nn`, so the two never
  collide. The round's reconciling reader (D-108) is handed the cycle's open suggestions from every
  document, not only the one judged, and names a finding that restates one of them; the readers still run
  blind. `sdlc round` records a restatement under the standing id, and refuses a new suggestion whose id
  is taken or not `S_nn`, naming the next free one.
- **`history` is a ledger of what happened, one self-contained line per event, in the order the rounds
  ran.** `raised`, `answered` or `withdrawn`, against one document in one round. It reads top to bottom
  with nothing to regroup, and the order across documents comes free.
- **Within one document, events alternate.** The first is `raised`; a `raised` is followed by `answered`
  or `withdrawn`, and either of those by `raised`. A reader restating a suggestion where it already stands
  records nothing, as D-107 does for a blocker, so two `raised` in a row against one document means the
  file was edited. Across documents they may follow each other: the plan raising what the intent raised is
  a second document finding the same concern.
- **A suggestion is open while any document's latest event is `raised`.** The intent's reader going quiet
  does not answer a concern the plan's reader still raises.
- **A suggestion that becomes a blocker** is `withdrawn` against that document in the round that raises
  the blocker, under an `F_nn` id in that document's ledger.

**Every reader of a round reads the same view.** A round's suggestions are folded back into it from this
file, so the gate, the status panel, the loop guards and `propose constraints` read one shape whichever
file a finding lives in. Only the listing reads the file directly, because it lists each concern once.

**The status is worked out on every read, never stored.** One word, and beside it where it was decided:

| Status | When | Decided in |
|---|---|---|
| `accepted` | an intent's `## Wanted outcomes` says `taking in <id>`, or an intent's `lead:` is `suggestion:<cycle>/<id>` | that cycle |
| `declined` | an intent's `## Fixed decisions`, or an `abandoned.md`, says `declining <id>` | that cycle |
| `open` | no person decided, and a document's latest event is `raised` | |
| `answered` | no person decided, and no document leaves it raised | |
| `withdrawn` | no person decided, and every document's latest event is `withdrawn` | |

**A person's decision wins over the readers.** A suggestion taken in reads `accepted` while the next
reader is still raising it; that reader is saying the wording did not settle it, which `steer` already
treats as worth hearing rather than overriding, and the findings history still shows it.

**An abandoned cycle accepts nothing.** Once it holds `abandoned.md`, its intent's `taking in` lines and
its lead stop counting, so what it accepted reads `open` again without anybody reverting it. Its
`abandoned.md` still declines: `sdlc draft abandon` lists what the cycle accepted, each as a
`declining <id>:` line with no reason, and the person deletes the line to return the suggestion to the
pool or writes a reason to decline it. A line kept with no reason declines nothing, and the record reads
as malformed wherever it is read — nothing refuses an `abandoned.md` outright, so a refusal here would be
the only one. A suggestion the cycle's own intent raised is named by its bare id; the one it was begun
from, by `<cycle>/<id>`.

**The reference is written in a fixed form.** `steer` and the intent hand-back write `taking in <id>` and
`declining <id>: <reason>` with the id as the ledger holds it, and the status reads only that form. A
suggestion as a lead is `suggestion:<cycle>/<id>`; the three-part form naming the artifact stays, for the
suggestions ledgers written before this hold.

**The listing shows what is open.** `sdlc suggestions` lists the open ones, as it always has; `--all`
lists every status, with where each was decided.

**Why one ledger and not one per artifact.** One governed solution's first cycle lists 1,489 open suggestions. Most
are a handful of concerns raised again by every round of every document under fresh ids, so the earlier
copies stay open: nothing mentions them again, and silence clears nothing (D-49). An id that belongs to
the artifact cannot be reused across artifacts, and the intent, spec and plan readers raise the same
concern because it is the same cycle's concern.

**Why suggestions leave the ledger and blockers stay.** A blocker stops one document advancing, and the
approval anchors it through that document's chain (D-107). A suggestion gates nothing. The cost is that an
approval no longer pins the suggestions raised before it, which pins nothing that decides anything: what
a person chose from them is in the intent, and the intent's hash is pinned.

**Why worked out rather than stored.** A stored status is a second copy of a decision whose wording is in
the intent or `abandoned.md`, and it drifts the first time one changes without the other. Worked out, an
abandoned cycle's acceptances lapse with no step to forget, and the listing says *declined* rather than
*answered*, which a disposition alone could not.

**What it does not migrate.** Whether two old findings are one concern is a judgment, so the binary does
not merge them. A suggestion already in a document's ledger stays there, and a later round that moves it
moves it there. Its id belonged to that document, so a person's `taking in security.F_05` is applied only
where one document of the cycle holds `security.F_05`; where several do, nobody can tell which was meant,
and claiming all of them marked unrelated concerns decided — 48 of that solution's, read the first time.
That solution's existing count stands; its next cycle starts clean.

**Rejected.**

- *A status field a person or a skill sets.* D-97 rejected `adopted` and `declined` dispositions for
  breaking D-49, and a stored status is the same field under another name.
- *A step at abandonment that reverts what the cycle accepted.* Abandonment is a person placing a file;
  nothing runs then, so the step is one to remember. Worked out, there is nothing to revert.
- *Suggestions kept per artifact, with readers told to reuse ids.* Fixes repetition within a document and
  not across them, which is most of it.
- *`history` grouped by artifact, each with an array of rounds.* The first draft. It saves repeating the
  artifact, at the cost of a nested shape read back and forth, and it loses which round of which document
  came first.
- *`raised_at` and `answered_at` arrays in place of a disposition.* Two places to compare to learn whether
  a document still raises it, a third needed for `withdrawn`, and no order across documents.
- *A `confirmed` disposition for a restatement.* A disposition is where a finding stands, and this would
  be an event among states that every fold, the gate's included, would have to learn means open. What it
  counts — how many rounds repeated a concern — follows how many rounds ran more than how much it matters.
- *Recording every restatement as a `raised` line.* Same objection, without the new word.
- *Handing each reader the cycle's open suggestions.* A reader shown earlier findings is anchored by them
  (D-108). The reconciler judges no document, so it is the one that sees what stands.
- *One ledger for the whole solution.* Readers would be handed other cycles' suggestions, and it would
  recount the recurrence `propose constraints` already counts across cycles (D-69). Revisit once a cycle's
  own list is readable.
- *A `carried` status.* `accepted` with a decided-in cycle that is not the source already says it.

### D-114 — A person chooses from a file, in their own words, and never from a picker

**Governs:** §3.2, §6.5

**Extends D-90 and D-97** — the intent still asks its perspectives' lists rather than writing them in,
and a suggestion still reaches the intent only through a person naming it to `steer`. What changes is how
the question is put.

**Decision.** Where a stage asks a person to choose from a list the readers or the perspectives produced
— the intent interview's last question, and the intent, spec and plan hand-backs' open suggestions — the
skill writes the list to a file under `.sdlc/reports/` and asks one question in free text.

| | The file holds | The person answers |
|---|---|---|
| the intent's concerns | one numbered entry per item on the active perspectives' lists not already answered, each saying what it means for this change and a suggested answer with its reason | in their own words, per item or *"go with the suggestions"* |
| a hand-back's suggestions | every open suggestion once, grouped by theme: a heading, a summary of what the theme means for this change, what taking it in costs now against later, and a suggested answer; each finding's id and a one-line gist beneath | in their own words, naming a theme, a finding, or what they want |

The skill then **reads the answer back** — for a hand-back, as finding ids to take in, decline with a
reason, or leave — and acts only once the person confirms. Words with no finding behind them are not
taken in: a change to *how* is a correction for `steer`, and an outcome no reader raised is a cycle of its
own (D-97).

**Why not a picker.** The host's picker holds four options. The intent's lists already came to six with
four perspectives written, and a trading solution's first intent raised twenty suggestions. A list
longer than the picker is merged or cut to fit by the session asking, which decides unseen what the
person was asked — the exact thing D-90 put the perspectives in the intent to prevent.

**Why themes, and why the findings stay beneath them.** The readers raise more than a person can weigh
one line at a time, and reading twenty findings to find five subjects is work a model does faster than a
person. But a summary is the session's wording, and the person's choice is recorded by finding id and
covered by the approval's hash — so every finding stays in the file, under exactly one theme, where the
summary can be checked against what was raised.

**Why a suggested answer.** A bare list asks the person to work out what *who may use it* means for a
dice roller. The suggestion carries the reasoning the session already did — cost now against later,
whether anything asked for depends on it — and the read-back keeps it a suggestion: *"go with your
suggestions"* is a choice only because the person saw what it chose.

**Why a report and not a record.** Nothing reads the file back; the person's answer is in the
conversation and what it decides is written into the intent with their name on it. `.sdlc/reports/`
already ignores itself for exactly this kind of file, so it never reaches a build's diff.

**Rejected.**

- *A picker, with the session choosing which options to show.* Above: the cutting is the unseen decision.
- *A picker per perspective or per theme.* Several rounds of four options each, still capped, and the
  person never sees the whole list at once.
- *Themes alone, the findings left out.* The person would choose from the session's paraphrase with no way
  to check it, and approve an intent citing ids they never saw.
- *Every finding in full, no themes.* The list the person could not weigh, now in a file.
- *Taking in what the person's words imply without a read-back.* Free text is read by the session that
  wrote the suggestions; the read-back is the one place a misreading is caught before it is attributed to
  the person.

### D-113 — The chain reports when the rule files changed against the verify, and refuses nothing for it

**Governs:** §13, §15.2

**Revises D-111** — its check, which failed the chain when `constraints.md`, `decisions.md` or
`techstack.md` changed before the commit that wrote the verify. D-111's convergence on the cycle's branch
stands.

**Decision.** `sdlc verify-chain` still says, when a pull request changes one of the three, whether it was
committed before or after the verify — and passes either way. The order is kept by the skills: `pr` offers
convergence only after the passing verify, and `resolve-conflict` takes a convergence out before writing
the verify again.

**Why.** The check could see that a file changed and never why. All three are a person's, and a person
changes them inside a cycle for reasons that are not a convergence. Run against a governed solution the day it
shipped, it failed two chains that were right: its second cycle, merged and correct, had a stack row the
plan called for and two decisions the person amended mid-build; and the cycle then opening carried the
last cycle's decisions, placed before its first round so it would be judged against them from the start.
A refusal a person can only answer by undoing their own correct edit is the gate overruling the person on
a file the framework says is theirs.

**Rejected.**

- *Passing a change committed before the cycle's first round.* It clears the second case and still fails
  the first, which was a person's mid-cycle edit and not a mistake.
- *Removing the line.* Whether a convergence came after the verify is worth seeing in the pull request;
  it is the failing that was wrong, not the saying.
- *Keeping the refusal and asking the person to mark an edit as not a convergence.* A marker in a commit
  is one more thing to forget, and a condition on a gate check is where an exemption lives (D-43).

### D-112 — Convergence reads how each cycle went, and accounts for every item it raised

**Governs:** §8, §15.2

**Renamed by D-148.** *Convergence* here is now **mining** — `/sdlc:mine` and `sdlc draft mining`; *converge*
means only a document's rounds settling. The decision stands under the new name.

**Extends D-104.**

**Decision.** `sdlc propose convergence` adds, per cycle, the rounds each document took, every reopen
with the reason the person wrote, and every verdict the verify reached, read from git's history of
`verify.md` on whichever branch holds the most of it — with each criterion that failed more than one
verdict named. An argued rule says how long its longest finding stood and, for a framework rule, that a
decision settles only this solution's side. A sample says its cycle, its id and how many rounds it stood,
and samples are ranked by that rather than by length. Findings a later reader withdrew are counted by
reader. The skill splits the reading: one fresh process per cycle and document groups its findings by the
problem underneath; the session reads the reopens and the repeated failures itself. Every argued rule,
reopen, repeated failure, perspective at the bar and long-standing group gets an answer in the proposal
file — a proposal, *already recorded*, a note under `## For the framework`, or *no proposal, because* under
`## Not proposed` — and a second fresh process, handed the report and the file, names any item without
one.

**Why.** Asked to make sure convergence was thorough, a look at one governed solution's record found the report
throwing away most of what it held. Each finding was collapsed to its last mention, so a blocker argued
for nineteen rounds read like one answered at once. Samples were the shortest five, which picks the
vaguest. Reopen reasons, in which the person had already decided and named what they refused, were read
nowhere; nor was any verdict but the last, though criterion 15 failed six in a row. And the most-argued
rules — CON_06 in forty-four findings, CON_08 in eighteen — were the framework's, which no local proposal
can touch. The skill said to read "each group worth reading", so what was skipped was invisible; the
review in a fresh process saw only what was proposed, never what was missed.

**Rejected.**

- *Reading everything in the session.* Sixteen hundred findings in one cycle; a single reading of that is
  a skim, which is the failure being fixed.
- *The binary clustering by wording.* Twenty wordings of one missing log level is the case; grouping by
  the problem underneath is language, and belongs to a reader.
- *A rule that every group becomes a proposal.* Most of what a history turns up is caught correctly by
  a rule already in force; requiring an answer, not a proposal, is what keeps "nothing admissible" a good
  outcome.

### D-111 — Convergence may ride on the cycle's branch after the passing verify, and the chain holds the order

**Governs:** §8, §15.2

**Amended by D-182.** Mining is no longer asked before the push; it is suggested after the merge.

**Renamed by D-148.** *Convergence* here is now **mining** — `/sdlc:mine` and `sdlc draft mining`; *converge*
means only a document's rounds settling. The decision stands under the new name.

**Revises D-104** — its "after a cycle merges" — and keeps its refusal of convergence inside a cycle.

**Decision.** `/sdlc:propose convergence` may run on a cycle's branch once its verify has passed, and what
the person renames goes in as a commit of its own, merging with the code. After the merge, on the
integration branch, stays right too. `sdlc verify-chain` adds one check when a pull request changes
`constraints.md`, `decisions.md` or `techstack.md`: none of them may have changed by the commit that last
wrote the cycle's `verify.md`. `/sdlc:pr` asks once, outside a sweep, whether to converge now or after.

**Why.** D-104 refused convergence inside a cycle because a rule placed mid-cycle re-judges what was
argued. After the passing verify nothing in the cycle is judged again, so that cost is gone, and three
things are gained: the step is not forgotten after the merge; the decisions merge with the code they
describe, and go with it if the pull request is abandoned; and the record is complete, every round and
every verify, which is when convergence has most to read. The person asked for it on one governed solution's
second cycle, which converged on the integration branch after the fact.

**What holds it.** Order, asked of git, because none of the three files records when it changed. A
verify written again after a convergence — review sent the build back — fails the check, rightly: those
rounds read the new rules. The convergence commit comes out and goes back on top.

**Rejected.**

- *Convergence at plan approval.* D-104's reason, unchanged: it is adoption mid-cycle.
- *Only after the merge, as before.* Sound, and easy to skip; nothing reminds anybody.
- *Leaving the order to the skill.* A rule that only a prompt carries is advice; mid-cycle adoption is the
  exact failure the twenty blockers were, and it is decidable from git.
- *Required before every pull request.* An unattended cycle has nobody to mark proposals, and a
  convergence of a small cycle is often nothing.

### D-110 — A blocker carries a gist, and every panel shows it with the remedy as `Fix:`

**Governs:** §6.1, §6.4

**Decision.** A blocking finding raised from 0.32.0 carries `gist`: one plain sentence, on one line, at
most 240 characters, written by the reader that raised it, saying what in the document set it off.
`sdlc round` refuses a round raising a blocker without one; a finding carried forward keeps what it was
raised with, so a cycle that began before keeps going. The status panel, the approval draft and the gate
refusal show each open blocker as its rule, its gist (its statement where it has none) and its remedy as
`Fix:`. `sdlc findings` keeps the statement in full. The `Loop` line lists what came back under a stuck
rule, by round and finding, and says whether it was one finding each time.

**Why.** In one governed solution a blocker reached the person as an id, a rule and a statement of five hundred to
eighteen hundred characters, and what they came away with was "CON_15 is blocking". Every one carried a
remedy nothing displayed. And verify's `Loop` line said "stuck on CON_08 -- 3 times" over three unrelated
slips of wording: a count over a rule cannot tell one objection returning from several raised under it,
and the two call for different things.

**Rejected.**

- *The session summarising each blocker.* The reader that raised it knows what set it off; a session
  rephrasing a finding is reinterpreting it, and may have written the document (D-49).
- *Truncating the statement.* The first two hundred characters of a statement are its preamble, not its
  point.
- *Requiring a gist on every finding.* A suggestion is read in a list nobody acts on at the gate, and a
  rule there is cost with no reader.
- *Refusing a ledger whose older blockers have none.* Every cycle in flight at the release would become
  unreadable over words nobody can now add.

### D-109 — A fresh process writes the verdict, and every fresh reader is marked so the turn end lets it finish

**Governs:** §2.5

**Decision.** `verify` no longer adjudicates in the session that runs it. The session assembles the
method, the constraints, the spec, the plan, each perspective's questions and the evidence, starts a fresh
process to write `verify.md`, and records what it returns byte for byte. A blocking finding against the
verdict is answered by a new adjudication handed the findings, never by `refine` or an edit in the session.
Every fresh process a skill starts — an interrogation's readers and reconciler, the adjudicator, `propose`'s
review — is started with `SDLC_READER=1`, and the turn-end gate lets such a turn end.

**Why the verdict.** D-01 put evaluation in a new process and the interrogation obeyed it, but the verdict
itself was written wherever `/sdlc:verify` was typed, and that is usually the session that built the
change: the build hands straight to verify, and `batch-build` runs both in one agent. On one governed solution's
cycle `20261024_1205_42` the building session wrote every one of 22 criteria met, and the verify document's
interrogation then found four whose tests asserted less than the criterion asked. It also moved a criterion
from not met to met by refining the verdict's argument, with no change to the code, which is the
self-grading D-01 rejected for the healing loop, arriving through the document instead. After the
remediation, the person's session handed verify to an agent with no context of its own accord, since the
skill did not ask it to. That agent's first draft also said every criterion was met, so a fresh author
does not stop overclaiming, and the interrogation is still what catches it. But its rounds ended blocked on
six criteria, three of them ones the building session's verdict had held met through seven rounds. What a
fresh author removes is the session's stake in defending a verdict once it is challenged. That was left to
the agent's judgement, and `batch-build` and the factory need it to be the skill's instruction.

**Why the mark.** A reader inherits the cycle branch and its recorded evidence. On a red build the
turn-end gate refused the reader's turn as it would a builder's, so the reader's last message became an
answer to the gate and the round's verdict never arrived. The agent running that round relaunched its
readers with every hook disabled, and the host's own permission check stopped it. A reader builds
nothing, so the gate refusing it sends nobody to fix the suite. The mark stands down only the turn-end
gate, and the tool-call gate still holds a reader to the protected files.

**Rejected.**

- *A subagent for the adjudicator.* D-01's reason stands: one host's ergonomics, and two code paths for
  the stage whose value is being derived.
- *Telling the person to run verify in a new session.* That is a rule asking to be remembered, and
  `batch-build` has no person to remember it.
- *Recognising a reader from the host's payload.* No host's turn-end payload says the process is
  non-interactive, and guessing from what it does carry is the inaccuracy D-46 refuses.
- *Disabling the turn-end hook for `claude -p` processes generally.* The factory builds in exactly such a
  process, and that is the turn the gate exists for.
- *Closing the hole the mark opens.* A process that sets the mark and builds is let go. That is the same
  shell-shaped hole as evidence recorded from a stale results file, and `verify-chain` closes both.

### D-108 — The reconciling reader names a restatement, and the round carries the standing id

**Governs:** §6.5

**Decision.** After the first round the reconciling reader is handed, besides the artifact and this
round's findings, the findings still open on the artifact. It names each of this round's findings that
restates one of them. The round carries that finding under the standing id, at the disposition it stands
at and in the ledger's words, which records nothing (D-107). A finding the reconciler is unsure about is
new. A new finding takes an id past every one the ledger holds under its prefix, and `sdlc round`,
refusing a known id in other words, names the next free one.

**Why.** On one governed solution's second cycle a steer edited three sections of an intent, and the next round's
perspective readers, who have no history by design, raised the objections already standing in those
sections again under ids of their own. Seven of round six's eleven findings repeated suggestions still open
from rounds one to five, and all eleven came with ids the ledger already held for other objections. D-107's
refusal would have caught the reused ids. Nothing would have caught the repeats, because they were genuinely new words. D-101's
changed-sections rule narrows what a perspective reader may raise, but a section is changed by any edit
inside it, so once a steer touches `Wanted outcomes` every standing objection there is fair game again.

**Why the reconciler and not the session.** D-49 has the session record a finding raised again as still
open, and that part does not move. But deciding that two statements are one objection is a judgement in
words, and the session may have written the document. The reconciler is already a fresh process that
reads the round whole and judges no document, so showing it what stands anchors nothing.

**Why unsure is new.** The failure directions are not symmetrical. A duplicate is visible noise in the
panel and in `sdlc suggestions`. A distinct objection merged into an old one is lost: its wording is never
written, and it disappears with the old one when that is answered.

**Rejected.**

- *Showing the perspective readers what stands.* D-90 rejected readers seeing earlier findings: they are
  anchored by them. The reconciler is the reader with nothing to be anchored about.
- *Leaving the match to the session.* What happened, implicitly, and it did not happen: the skill said a
  finding raised again stays open and never said to look for one among a perspective's suggestions.
- *Hashing finer than a section, so fewer objections count as changed.* It narrows the window and does not
  close it: an objection about the bullet that moved is still raised again. Worth doing on its own merits
  if suggestion volume stays high.
- *Matching restatements in the binary, by text.* Whether two statements are one objection is not
  something a hash or a string distance can decide.
- *Accepting duplicates because `propose constraints` counts distinct cycles.* That count is unharmed, but
  the panel, the gate draft and `sdlc suggestions` are read by a person, and a list padded with repeats is
  one people stop reading.

### D-107 — One findings ledger per artifact, its rounds chained by hash and anchored in the approval

**Governs:** §5.2, §6.1, §6.2, §16

**Decision.** `findings/<artifact>.json` replaces `findings/<artifact>.r<round>.json`: one file per
artifact, written only by `sdlc round` (D-101 is unchanged in who writes and in what order), and denied to
every agent write by the hook as a round file was. It holds two lists.

- **`findings`, each once.** Its id, severity, citation, statement, locus, remedy and perspective are
  fixed when it is first raised. What moves is `transitions` — `{round, disposition, by, at}` — and the
  first transition is the raise. A finding's disposition as of round *n* is its last transition at or
  before *n*.
- **`rounds`, one entry each.** What the round files carried apart from findings: the round number, the
  time, the framework version, `subject_sha256`, `upstream_sha256`, `section_sha256`, `evidence_sha256`
  on a verify, `conflicts` and `note`. And `entry_sha256`, the hash of the canonical serialisation of
  four things: that entry without its own hash, the findings first raised in that round, the transitions
  stamped with that round, and the previous entry's `entry_sha256` (empty on round one).

`sdlc round` merges what the session hands it. An id it has not seen is a new finding. A known id at a
different disposition is a transition. A known id at the disposition it already stands at adds nothing.
A known id whose severity, statement or citation differs from the ledger's is refused, because one id
meaning two objections is the confusion the id exists to prevent.

The binary recomputes the chain on every read and refuses a ledger that does not verify, naming the first
round that fails. **An approval entry gains `rounds`**, the latest round of each of the three documents
and its `entry_sha256`. `draft approval` prints it, so nobody computes a hash. The gate refuses when the
anchored round's entry no longer hashes to what was approved. Rounds after the anchor are allowed, and a
blocker raised in one refuses the build exactly as it did before.

**Why.** One governed solution's plan ran twenty-six rounds, and its round files came to 17 MB. The 26th held 798
findings, 764 of them copied from earlier rounds, because the session restated every finding every round
and nothing stopped it. The fold never needed the restatement, since the latest mention already wins.
Each round only needed what it raised and what it moved. Stored once each, the same history is about 870
findings, under a megabyte, and one file per artifact rather than one per round.

**Why keep the history rather than a tally.** The loop guards read the sequence. D-65 counts a rule going
open, answered, open, which a tally cannot tell apart from one rule cited three times for three different
mistakes. D-66 compares each pass's open blockers with the one before. And D-49 rejects a count kept
beside the thing it counts. The ledger stores no count: the number of runs is the length of `rounds`, and
the open findings at any round are derived from the transitions rather than recorded beside them.

**Why the chain, now that a file is rewritten.** §5.2 said the approval pins the documents and not the
argument, because rounds were never rewritten, and the only way the argument could change behind an
approval was a round file going missing. A ledger is rewritten on every round, so that reason no longer
holds. §5.2 already said what to do if it ever stopped holding: *hash the rounds, rather than recording a
count.*

**Why per entry and not the whole file.** Rounds are added after approval legitimately, and a later
blocker refusing the build depends on it. A hash of the whole file would make every approval stale at the
next round, clean or not. A chain lets the approval pin a prefix: everything up to the anchored round is
fixed, and everything after it is still free to be added.

**What the chain does not buy.** The binary holds no secret, which is why D-101 rejected signing. Anyone
who can edit the ledger can recompute every hash in it. On its own the chain catches only accidental and
partial edits. **The anchor is what makes it a check.** It lives in `approval.md`, which no agent can
write, so rewriting approved history needs both files changed and a person to change one of them. Rounds
after the anchor are protected by the hook alone, as a round file written after approval was.

**What moves in D-65's counter.** A rule was "answered" in a round that *mentioned* nothing open against
it, so a session that restated a standing finding could score a relapse that never happened, and one that
left it out could arm the counter on a rule still open. Mentions no longer exist, so the counter reads
transitions instead. A rule is quiet after a round that leaves nothing open under it. A relapse is a
transition into `open`, under a rule that was quiet or by an id already answered. The counter is still
per rule, still corroborated by two readers, and the thresholds are unchanged.

**Why a cycle with round files is converted when its next round is written, and not before.** Reading
both shapes as two folds is what `FindingsReader.Standing` exists to prevent. So round files are read
through one adapter into a ledger in memory, and the first `sdlc round` on such a cycle writes the ledger,
with the converted rounds chained, and removes the round files in the same write. A directory holding
both shapes is refused. A merged cycle's history is never rewritten, and nothing has to be run to upgrade.
An approval with no `rounds` pins nothing and is judged as before, following D-101's precedent for a
round with no subject hash, so no cycle in flight fails at approval for a defect of its own.

**Rejected.**

- *Making the binary refuse restatement, and keeping a file per round.* It fixes the size, and it was the
  smaller change. It leaves a directory that grows by one file per round, plus a format that permits
  restatement and a check that refuses it, where the ledger cannot represent a restatement at all.
- *One file holding only the current state: a tally of runs and each finding's standing disposition.*
  It loses the sequence D-65 and D-66 read, and it is the counter D-49 rejects.
- *A hash of the whole file in the approval.* Any later round, clean or not, would make every approval
  stale.
- *A chain with no anchor.* It is recomputable by anyone holding the file, so it proves the file is
  consistent and not that it is the one that was approved.
- *Signing the entries.* Rejected by D-101 for the reason that still applies: there is no secret the agent
  running the binary cannot read.
- *A migration command converting every cycle at once.* It would rewrite merged cycles' history on the
  default branch, which `propose constraints` reads. It would also be a step somebody has to remember, for
  a conversion the next round can do on its own.
- *Storing each round's open counts on its entry.* It is derivable from the transitions, and a stored copy
  is the count-beside-the-thing D-49 rejects. The panel computes it.

### D-106 — `doctor` asks the platform whether branch policy requires the check

**Governs:** §13, §15.2

**Decision.** Once a pipeline here runs `sdlc verify-chain`, `doctor` asks the platform whether a merge into
the integration branch needs it: on Azure DevOps through `az repos policy list` and `az pipelines show`,
matching an enabled, blocking build validation policy to the pipeline file; on GitHub through `gh api`,
reading the branch's protection and its rulesets for a required `verify` check. Required is sound. A
platform that answered and requires nothing is a problem, and `doctor` exits 1. A platform that could not
be asked — no CLI, not signed in, no permission to read the policy, no remote — is `elsewhere`, as the whole
check was before, and the remedy says which sign-in lets `doctor` ask.

**Why.** The policy is the half of the guarantee that lives off the repository. A policy switched off, or
never set on a new repository, changes nothing on disk, so nothing the binary could read told those apart
from a correct install, and on Azure DevOps a missing policy means the pipeline never runs at all. The
person asked for the check to be made where it can be.

**Why a warning when it cannot ask.** The person running `doctor` not having signed in says nothing about
the install. Counting it as a problem would fail every run on a machine without the CLI; counting it as
sound would claim what nobody established. The third outcome already exists for this.

**Why the CLIs.** They own the credentials, as they do for leads (D-89): the binary never holds a token,
and a pipeline grants access the same way a person does.

**Rejected.**

- *Leaving it `elsewhere` always.* What existed. It named the step on every run, which is the shape people
  learn to scroll past, and could not catch the policy that was removed.
- *Asking about the default branch and the required reviewers as well.* Cycles merge into the integration
  branch, which is the merge the chain has to gate. Reviewers stay the organisation's (D-84), so they stay
  a sentence in the remedy.
- *Calling the REST APIs directly.* A token to hold and a second sign-in to explain, for an answer the CLIs
  already give.

### D-105 — Each cycle is planned in a worktree of its own

**Governs:** §15.2

**Superseded in part by D-144.** The intent skill opens a sandbox — one worktree on `sandbox/<id>` for every cycle
the work turns into — rather than a worktree per cycle, and `sdlc new` no longer refuses uncommitted work. What
stands: planning happens beside the repository, and the person's checkout is never switched; `plan --worktree`
still opens one cycle alone.

**Decision.** `sdlc branch <id> plan --worktree` prints `git worktree add -b cycle/<id>/plan
../<repository>.cycles/<id> <integration>` and creates the cycle's directory there. The intent skill uses
it by default: the cycle is planned, and later built, in that folder, and the person's own checkout is never
switched. Without `--worktree` the command prints the switch it always did, for a person who asks to keep
one working copy.

**Why.** The framework already allowed any number of cycles in flight, each with its own id and branch; what
stopped a person writing several intents at once was physical. One working copy holds one branch, and the
plan stage switches it, so opening a second intent took the first cycle's documents out of sight and carried
any half-finished edit across. A worktree is one folder per branch on one repository, which is the shape
`batch-build` already uses for building cycles side by side.

**Why beside the repository.** Inside it, every glob, build and file listing in the solution would walk into
other cycles' copies — the architecture suite scans `src/` and `tests/` by directory.

**Rejected.**

- *Leaving it to the person.* What existed. The skill opens the cycle; the person should not need git's
  worktree syntax to plan two things.
- *A worktree for every stage by its own option.* The build, remediation and conflict resolution run in the
  cycle's folder once it has one, with the switches they already print.
- *Lifting `sdlc new`'s refusal of uncommitted work.* D-94's reason was the switch carrying it into the cycle,
  which a worktree does not do; it is left for now, because the person's checkout is still where `sdlc new`
  claims the id.

### D-104 — Convergence: one report for the rules, decisions and stack, drafted from what a person marks

**Governs:** §8, §15, §15.2

**Renamed by D-148.** *Convergence* here is now **mining** — `/sdlc:mine` and `sdlc draft mining`; *converge*
means only a document's rounds settling. The decision stands under the new name.

**Revises D-69** — its rejection of a drafter writing the rule file for a rename.

**Decision.** `sdlc propose convergence` prints one report over all three records: rules cited across
cycles; the rules argued longest inside a cycle, as candidates for a decision; findings that rested on no
rule, grouped by who raised them and at which stage with a short sample, ranked by distinct cycles; what
approved cycles stated; and what the declared stack never mentions. `/sdlc:propose convergence` reads the
rounds behind it and writes a proposal file of `add`, `supersede`, `reword` and `set` headings, each with
its evidence. The person marks `[x]` and edits wording. `sdlc draft convergence <file>` writes
`constraints.draft.md`, `decisions.draft.md` and `techstack.draft.md`: each a copy of the file as it stands
with only the accepted lines applied — an entry inserted at the next free id, a `Superseded-by` line added,
one rule's block replaced under its next revision, one stack row's choice set — and it parses each draft
back and refuses one missing any id or row the file held. A fresh process then reviews the approved set
against the proposals and `solution.md` and says *in alignment* or *deviates*, advisory. The person renames
the drafts. Convergence is not a cycle and not part of one, and what it places binds the next cycle.

**Why.** After one governed solution's first cycle, converging took a person and an agent re-reading a 431 KB
constraints report — 754 findings listed raw — and 36 decision passages copied verbatim, then hand-writing
eight decisions, two rules and two stack rows. Twelve arguments the cycle had settled were nowhere in the
record, and adopting rules mid-cycle cost about twenty blockers on documents already argued. The person
asked for one report with add, remove and update lines, separated what is suggested from what they approve,
wanted the framework to say whether the approved set is in alignment, and placed it outside the cycle with
skills to carry it.

**Why D-69's refusal of a drafter no longer holds.** It refused copy-then-amend because a *regenerated* rule
file drops superseded entries and closes id gaps, and nothing notices. Nothing here is regenerated — every
change is an insertion, an added line, or one entry's own block — and the loss D-69 feared is checked rather
than trusted: the draft is parsed back and compared with the file. The rest of D-69 stands: a tool proposes
only with evidence, removal is never printed, revision and supersession stay two acts the person chooses
between, and proposals are numbered only once accepted.

**Why the argued rules are shown, when one cycle is not a pattern.** D-69's bar of three cycles is right for
a *rule*. A rule argued over forty findings inside one cycle is a different signal: an argument the cycle
settled in its plan, which the next cycle will have again unless the decision is recorded.

**Rejected.**

- *Convergence as part of plan approval.* Suggested first, and set aside by the person: approval is about
  one change, and a rule decided there would be adopted mid-cycle — the twenty-blocker cost above. The plan's
  "Decisions this plan makes" list does the part of that idea that mattered at approval.
- *A cycle of its own.* Nothing in it needs a spec or a build; the person's rename is the whole act.
- *A remove line.* D-69's reason, unchanged.
- *Regenerating any of the three files.* D-69's reason, unchanged.
- *Placing the drafts.* The six files stay a person's (D-09, D-43).

### D-103 — The changed lines are 70% covered and the codebase holds its baseline, decided by the binary

**Governs:** §4.5, §13

**Decision.** `sdlc evidence --coverage <report|dir>` reads cobertura, leaves out build output, and records
`evidence/coverage.json`: the coverable lines the change adds and how many ran, the whole codebase's lines
and how many ran, and the baseline read from `.sdlc/coverage.json` **at the base commit**. When the rate
holds the baseline it writes the new rate back to that file, which the cycle commits. `verify-chain` adds
two checks: at least 70% of the changed coverable lines ran, and the whole codebase's rate is no lower than
the baseline. A change adding no coverable line, and a first measurement with no baseline, both hold.
Code no test should run is excluded in the solution's coverage settings, which is a file holding a rule,
so a plan adding an exclusion declares it and says why (`CON_18`).

**Why.** The person wanted coverage considered during the build: planned for, and enough of it. Their shape
was induction — coverage established when the pipeline is, and every later cycle covering what it changes —
and that shape works for an adopted solution too, where a whole-codebase floor would refuse every cycle
until somebody paid down a backlog no cycle made. Induction has one hole: a deleted or weakened test
uncovers code nobody changed, which a changed-lines check cannot see. The baseline closes it.

**Why the binary.** Whether a changed line ran is arithmetic over a report and a patch, so §2.3 puts it here,
and a number computed here cannot be overclaimed — the defect behind every verify blocker in one governed solution's
first cycle.

**Why the baseline is a file read at the base commit.** The person chose a committed baseline over re-running
the suite at the base, which doubles the test time. Reading it from the working tree would let a cycle lower
the bar it is measured against, and the file sits under `.sdlc/`, which the recorded patch leaves out.

**Why build output is left out.** A scaffolded api's OpenAPI source generator writes 384 lines under `obj/`
that no test reaches — three quarters of the skeleton's measured lines, putting it at 14% when the code a
person wrote was at 54%.

**Why the skeleton starts its host in a test.** The 54% that remained was the startup code, the shared
service defaults and the reference endpoints, which nothing ran. Every feature adds a registration line to the
startup code, so a change that only registered something would fail the floor on the one line it added. The
skeleton's `HostTests` start the api in memory through `WebApplicationFactory<Program>`, which is the .NET
profile's integration row anyway, and the skeleton is at 98%. The person chose this over excluding the
startup code from measurement, which would hide whatever logic is later put there. `Program` is sealed rather
than static for it, because a static class cannot be a type argument.

**Rejected.**

- *A whole-codebase floor.* Refuses an adopted solution's every cycle; see above.
- *A threshold in the pipeline.* What `Templates.Pipeline` refused before, rightly: two gates disagree, and a
  pipeline threshold is met by testing what is easy. One check, in `verify-chain`, run by the pipeline.
- *Re-running the tests at the base commit.* The person's call: it doubles every build's test time.
- *A constraint.* Fails the library's second admission test — a binary decides it.
- *coverlet.* Its standard collector runs under VSTest, and this framework runs on Microsoft.Testing.Platform,
  whose own coverage extension is already in every MSTest project and writes cobertura.

### D-102 — An AppHost runs in a `local` and a `test` launch profile, and fake data comes from Bogus

**Governs:** §10.2, §11

**Decision.** The run modes of §10.2 are `local` and `test`; `batch` is gone. An AppHost carries a launch
profile for each, setting `SDLC_RUN_MODE` to its own name, and `batch-build` exports `test`. The
scaffold's architecture suite fails an AppHost missing either profile, and one that starts containers
without `com.docker.compose.project` and `com.docker.compose.config-hash`. The .NET profile's
orchestration row says so, and a new row declares Bogus, with a fixed seed, for fake data and seeding.

**Why.** The person had asked for this repeatedly across one governed solution's earlier versions, which carried it:
a stable group named for the solution with pinned names and ports for a developer, and a `<solution>-mocked-<8
hex>` group with Aspire's random suffixes for tests, so the two ran side by side. The framework had the
contract in §10.2 and nothing that held it, keyed on a variable a person pressing run never sees, and the
current AppHost there half-implemented it. The same person asked for Bogus in the first cycle and
got hand-committed JSON, because no row said what fake data is made with.

**Why `test` and not `batch`.** `batch` named the runner rather than the purpose. Tests run the AppHost
outside a batch too, and they need exactly what a batch needs: names and ports that do not collide.

**Why a test and not a stack rule.** A profile rule has to pass the library's second admission test, that
no analyzer, schema or hook could decide it, and whether a launch settings file has two profiles is a
question a test reads off disk. The orchestration row is what a plan departs from, under `CON_15`.

**Rejected.**

- *The environment variable alone.* What existed, and what nobody set when running from an IDE.
- *Labelling every resource.* A .NET project runs as a process, so there is no container to carry a label.
- *Scaffolding an AppHost into every solution.* An AppHost is conditional (§11.1, `PRO_04`); it arrives
  with the cycle that needs it, and the test waits for it.
- *A stack rule for the profiles.* See above.

### D-101 — The binary writes every findings round, and refuses one out of the chain's order

**Governs:** §6, §6.2, §12, §15.2

**Decision.** A round is written by `sdlc round <id> <artifact> --from <file>`. The file holds the
readers' findings and the session's dispositions (D-49 is unchanged: the fresh reader judges, the session
holding the history records the transitions). The binary owns the envelope: the round number, the time,
`upstream_sha256`, a new `subject_sha256` for the document judged, `section_sha256` per second-level
section, and on a verify round `evidence_sha256` for the run it read. It refuses a round while any
document above the artifact is unsettled — no round, a latest round that judged a different version of
it or judged it against an upstream that has since moved, or a blocker still open. The hook denies every
agent write to a round file, by path and by shell command. The approval gate adds the subject to its
staleness check, and `verify-chain` checks the verify round read the evidence recorded now. A round may
carry a `note`, which a steer uses to say what moved above the document and what the document did about
it. `sdlc round --changed` lists the sections moved since the last round, and perspective readers raise
suggestions about those sections alone after the first round.

**Why.** One governed solution's first cycle ran its readers from a harness of its own and wrote the rounds itself,
dispositions included. During its first steer it edited the intent, the spec and the plan in one pass and
interrogated all three at once: intent, spec and plan rounds carry the same second, and plan rounds 7 to
13 each judged a different spec, none of them the one later approved. The person caught it by asking
why the three ran together. Nothing refused any of it, because the only thing writing the round was the
thing the round checks, and the gate looks at staleness once, at approval, through the latest round's
upstream alone. Seven rounds of work were spent on documents that stopped existing.

**Why drafting ahead stays allowed.** An author may edit the plan while the spec is being judged. What
must not happen is a *round* about the plan before the spec is settled, and once rounds are bound to the
hash of what they judged, a premature edit costs only the round that has to be repeated. Refusing the
edit would add friction without adding a guarantee.

**Why a round written before this has nothing to compare.** Every cycle in flight when this ships has
rounds without a subject hash. Counting a missing subject as stale would refuse every one of them at
approval until each document took another round, for no defect of their own. The upstream rule is
unchanged, so those rounds are judged exactly as before.

**Why sections are hashed.** Perspective readers raised about thirty suggestions a round whether or not
the document had moved — one plan reached 797 open, and none was ever read. A suggestion about text that
did not change is one the previous round already had the chance to raise.

**Rejected.**

- *Leaving the round to the session and the order to the skill.* That is what was in force, and the
  skill's instruction to re-interrogate downstream said nothing about one at a time. A rule an agent
  breaks to save time, with nothing to refuse it, is advice.
- *Catching it at the gate alone.* The gate did catch the stale rounds, eventually — after seven of them
  had been written, argued over and refined against. A refusal at write time costs one command; one at
  approval costs every round since.
- *Refusing an edit to a downstream document while an upstream one is unsettled.* See above: the round
  is what matters, and the hash makes a premature edit cheap.
- *Signing a round.* The binary has no secret the agent running it cannot read, so a signature would
  prove the binary ran on a machine the agent controls, which is nothing. The hook and the pipeline's
  checks are the layers that exist.
- *Treating a missing subject hash as stale.* See above.
