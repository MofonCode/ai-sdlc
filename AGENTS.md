# Working in this repository

This file is for an agent changing ai-sdlc. [`README.md`](README.md) describes the product for a person —
read it if you need to know what the framework *is*; read this to know how to work on it.

**One sentence of context:** a change moves through **intent → spec → plan → build → verify → pr**,
each phase producing a file the next phase reads, each file challenged against a fixed set of rules
before it advances, and a person approving the three planning documents before any code is written.
Nothing advances on assertion.

## Establish what the request is about, first

Two things are easy to confuse and they behave differently.

- **This repository is the framework.** A change here changes how every solution is governed.
- **A solution is a repository that adopted the framework.** It has a `.sdlc/` directory, a `solution.md`
  declaring its stack and origin, and usually its own `constraints.md`.

A constraint added here binds everyone; one added in a solution binds only that solution. **If a request
could mean either, ask.**

**The framework does not run cycles on itself.** There is no `.sdlc/` directory here and adding one is
wrong — a framework judged by the constraints it is changing is a deadlock. It is built as an ordinary
product: branch, review, merge.

## The map

**Every directory holding documents carries its own index, named `README.md`, and that index is what
describes the directory's contents.** Read the index of the directory you are about to change *before*
you change anything in it — it says what each file is for and what it deliberately leaves out, which is
the cheapest way to discover that what you were about to add already lives somewhere else.

| Index | Describes |
|---|---|
| [`skills/README.md`](skills/README.md) | the thirty-one skills as a reference: syntax, parameters, output, refusals and remarks for each |
| [`docs/README.md`](docs/README.md) | the components: every concept the framework names, defined once. Start here when a term is unfamiliar |
| [`docs/guides/README.md`](docs/guides/README.md) | the guides, one task each: what each covers, when to read it, what it leaves to another |
| [`docs/mechanisms/README.md`](docs/mechanisms/README.md) | the mechanisms, one page each: how it works and why, for a person using it rather than doing a task |
| [`docs/reference/README.md`](docs/reference/README.md) | the reference lists: one line per command, skill, refusal and piece of data, each held to its source by the suite |
| [`docs/samples/README.md`](docs/samples/README.md) | the worked examples: one solution, every command, every answer |
| [`tools/README.md`](tools/README.md) | the four tools: two that check what the suite cannot, one that measures what sessions cost, one that reads what solutions handed the framework, and when to run each |
| [`src/README.md`](src/README.md) | what `Sdlc.Core` and `Sdlc.Cli` are, how one invocation flows, where a new thing goes |

| Where | What |
|---|---|
| [`CONCEPT.md`](CONCEPT.md) | the design, and every decision behind it with what each one rejected |
| [`CONSTRAINTS.md`](CONSTRAINTS.md) | the nineteen global constraints, each with what it forbids and why |
| `src/Sdlc.Core/Constraints/Profiles/` | the stack rules, one document per profile: `PRO_` ids, the only tier where a rule may name a language, framework or package. Embedded in the binary; a solution is held to the ones its declared stack marks `true`, so an id is unique across every document here |
| `src/Sdlc.Core/Perspectives/` | the perspectives, one document each: a method, what an author covers and a reader asks at every stage, the rules it may block on, and its evidence (D-90). Embedded in the binary and read through `sdlc perspective show` |
| `src/Sdlc.Core/Guidance/` | the guidance, one document each: the framework's opinion on how to do one kind of thing, handed to a plan whose declared files switch it on, never judged, replaced by a solution's own entry of the same name (D-195). Embedded in the binary and read through `sdlc guidance` |
| [`CHANGELOG.md`](CHANGELOG.md) | what each release changed, newest first, and what moving to it asks of a solution. The README's Where it stands is the present; this is the history |
| `CONCEPT.raw.md` | the original longhand draft, preserved unedited |
| `src/Sdlc.Core/` | the gate's logic: constraints, cycles, approvals, findings, hooks, evidence, the chain |
| `src/Sdlc.Cli/` | the one binary every skill on every host calls |
| `skills/` | the skills as they ship, one directory each |
| `docs/guides/`, `docs/mechanisms/`, `docs/reference/`, `docs/samples/`, `docs/cheat-sheet.md` | the documents for a person using the framework: one task per guide, one mechanism per page, one line per thing in a reference list, one solution end to end in a sample, and one cycle as one line per step in the cheat sheet |
| `plugin.json`, `.claude-plugin/`, `hooks/` | the plugin as it installs: the portable manifest, Claude Code's manifest, Claude Code's hooks |
| `tests/` | the suite |
| `tools/Sdlc.ScaffoldHarness/` | the harness that writes a scaffolded solution so it can be built |
| `tools/Sdlc.UsageReport/` | what a host's sessions cost, read from Claude Code's transcripts: the whole-session view the per-cycle usage record leaves out |
| `tools/Sdlc.FrameworkHarvest/` | what solutions' harvests found about the framework, read together from the exports they handed over (D-204) |
| [`factory/README.md`](factory/README.md) | the factory bundle: what runs unattended. Today only the factory's agent image, built from one commit (D-96) |
| `.github/workflows/ci.yml`, `.github/workflows/cd.yml` | `ci.yml` builds and tests every pull request and every push to main, and deliberately does not govern this repository with itself (D-42); `cd.yml` releases a push to main that changes what ships once a reviewer approves it, tagged so the plugin can be pinned to it (D-197). See Releasing below |

### Querying `CONCEPT.md`

It is the current authority on every design question. Read it before proposing a change to how the
framework works, and cite the decision you are revisiting.

**Do not load the whole file to find one decision.** §1–18 state what is true and read front to back; §20
is an appendix of every decision and about half the document, and it is reference material you query rather
than read. Three lookups, in the directions anybody actually travels:

```sh
# I am changing something. Which decisions constrain it?
#   Either read the section - it carries a trailing (D-nn) marker - or ask by section number:
awk '/^### D-/{d=$2} /^..Governs:/{print d" "$0}' CONCEPT.md | grep '11.3'

# A commit, a code remark or a finding cites D-38. What does it govern, and why?
sed -n '/^### D-38/,/^### D-39/p' CONCEPT.md

# I do not yet know which decision I want. The whole list, one line each, sorted by the section it
# governs - one line each rather than the whole appendix, so neighbours are the decisions that constrain each other:
awk '/^### D-/{h=$0; sub("^### ","",h)}
     /^..Governs:/{g=$0; sub("..Governs:.. ","",g); print g "  |  " h}' CONCEPT.md | sort
```

Every entry carries `Governs` (the sections that state the rule), `Why`, and `Rejected`. **Read
`Rejected` first when you are about to propose something** — it is where the alternative you are reaching
for has usually already been weighed, and relitigating one is the waste the field exists to prevent. A
test holds that shape, so these work on every entry rather than most of them.

**An entry takes its number when it merges, not when it is drafted.** Two branches drafting at once
will both reach for the next free id, and a test refuses an id used twice. Renumber the one merging
second, and everything that cites it.

## Building and testing

```
dotnet build
dotnet test
```

Both from the repository root, and **with no flags**. The SDK and the test runner are pinned in
`global.json`; `Directory.Build.props` holds the shared settings, `Directory.Packages.props` the
versions.

**Do not add verbosity flags to `dotnet test`.** This solution runs on Microsoft.Testing.Platform, and
VSTest-style flags like `-v q` make it run **zero tests** and exit 5 while printing `failed: 0` on the
way past.

**Warnings are errors**, and a build that warns is a build that failed. The relaxations for test code are
listed in `tests/Directory.Build.props`, each with its reason, and there are no pragmas in test source.

### Changing a scaffold template

The suite asserts **strings** in the templates, so a template that generates code which does not compile
passes every test here. Generate a solution and build it:

```
dotnet run --project tools/Sdlc.ScaffoldHarness -- <empty-directory>
dotnet build <empty-directory>/Demo.slnx
dotnet test  <empty-directory>/Demo.slnx
```

`.github/workflows/ci.yml` does exactly this on every pull request, so a broken template fails there
rather than in somebody's repository. Run it locally anyway when you change a template — the pipeline is
a backstop, not the inner loop.

## Releasing

**Every merge to main that ships is a release, if a person approves it** (D-197). Two workflows:
`.github/workflows/ci.yml` builds and tests every pull request and every push to main, and publishes nothing;
`.github/workflows/cd.yml` runs when `ci.yml` finishes green on a push to main that changes what ships, and waits
for a reviewer on the `nuget` environment. Approved, it pushes the package `ci.yml` tested and tags the commit
`v<that version>`; rejected, nothing is published, and the next merge that ships carries the change. A merge that
touches only documents asks nobody. A release's entry goes in [`CHANGELOG.md`](CHANGELOG.md) under its line, in
the pull request that ships it.

**The version is `<major>.<minor>.<build>`, and only the line is typed.** `VersionPrefix` in `Directory.Build.props`
and the `version` in both plugin manifests say `<major>.<minor>.0`, moved together, and `ci.yml` refuses a manifest
that disagrees or a third number that is not 0. The build is counted: how many commits main has taken since the line
last moved, so the merge that moves it publishes `.0` and each merge after it the next number. `ci.yml` stamps it
into the packed manifests and the binary, never into the repository. Numbers skip where a merge shipped nothing or
a release was rejected.

**Which number moves** (D-140). The pipeline moves the build. A person moves the minor, in the pull request that
needs it:

| Move | When |
|---|---|
| **build** | every merge to main; nobody types it. A change that leaves an existing solution's cycles behaving as they did -- a fix, a new command or option, wording, a document that ships in the package -- needs nothing more |
| **minor**, line to `.0` | a change that can make an existing solution's cycle block where it passed before, or changes what a person or a stage must write: a rule added, superseded or newly enforced, a reader added to a round, a file's shape or a protected file changed, a command removed. A planned milestone moves it too |
| **major** | stays 0 until the framework promises compatibility between releases. 0 is the signal that the framework is still in alpha, and a minor is where a break is announced |

**When a branch is in doubt, take the minor.** A minor too many costs a number; a build that changes how a cycle
blocks is a solution's team finding out from a refused round rather than from the version they pinned.

**Main takes pull requests only, squashed** (D-197). Work happens on a branch of your own, squashed into `main` by
pull request; nothing is pushed straight to it, and there is no integration branch. The ruleset is in
**Settings > Rules**: `build, test and pack` required, squash only, and one approval from a code owner, named in
[`.github/CODEOWNERS`](.github/CODEOWNERS). GitHub never counts an author's own approval, so the one bypass is the
`owners` team, on pull requests only: a member merges their own pull request by ticking the bypass box, **and only
once the checks are green**, because the same box would merge past them. Nobody else bypasses, and nobody bypasses
a push. **Settings > General** allows squash merging only, so a pull request offers no other button; the ruleset is
what enforces it.

**`cd.yml` runs as main has it.** GitHub starts a `workflow_run` workflow from the default branch, so a change to
`cd.yml` takes effect when it merges and cannot be tried on a branch. Read the first run after such a merge.

**A local build is never published** (D-135). `SDLC_DEV_BUILD` points every `sdlc` on the machine at a build of
this repository, which calls itself `<VersionPrefix>-local`, and a cycle any local build judged never opens a pull
request. [`docs/guides/testing-a-local-build.md`](docs/guides/testing-a-local-build.md) is how to run one.

**No key is stored.** The publish job trades a GitHub OIDC token for a nuget.org key that lives an hour,
against a trusted publishing policy on nuget.org. Setting it up is a person's, once:

| Where | What |
|---|---|
| nuget.org, **Trusted Publishing** | one policy: owner `MofonCode`, repository owner `MofonCode`, repository `ai-sdlc`, workflow file `cd.yml`, environment `nuget`, package `MofonCode.Sdlc.Cli` rather than `*` |
| GitHub, **Settings > Environments** | `nuget`, with a required reviewer |
| GitHub, **Settings > Secrets** | `NUGET_USER`: the nuget.org profile name the token exchange identifies itself as |

## What the suite enforces about this repository

These are properties, not style preferences, and each is a named test in `tests/Sdlc.Architecture.Tests/`:

- no source file switches off a warning with a pragma
- `Sdlc.Core` references no other project — it stays a leaf, because everything else depends on it
- every class is sealed, static or abstract
- every request `Sdlc.Core` declares has a registered handler
- every private field is `_camelCase` and every constant `PascalCase`
- the public surface of `Sdlc.Core` is exactly the approved list, so a type made public by accident fails
- every grant of internal access names an assembly this repository builds
- every directory holding projects is scanned by the checks above

If one of these is in your way, the conversation is about the property, not about the test.

Two more live in `tests/Sdlc.Tests/`, because they read files rather than types: every project file the
scaffold writes is well-formed XML, and the pipeline still builds and tests a generated solution. The
second one exists because a step in a YAML file is deletable and deleting it is silent — the same reason
the response-factory ban has a test of its own.

## Two rules about what you may write

**A command is deterministic and the binary owns it; a skill needs language and an agent runs it.**
`sdlc help` lists what a file listing and a hash can decide. Everything in `skills/README.md` is what
cannot be decided that way. Typing a stage name at the binary — `sdlc spec <id>` — is answered rather
than refused: it says the stage is a skill and names the invocation. **`sdlc build` is the one exception**: it is
the command that starts a build's own process, and the `build` skill runs it (D-187).

**Seven files only a person writes**, in a governed solution: `approval.md`, `abandoned.md`,
`constraints.md`, `decisions.md`, `areas.md`, `solution.md`, `techstack.md`. No tool writes them. A tool prints what
belongs in them — `sdlc draft approval`, `draft abandon`, `draft solution`, `draft techstack` — and a
person places it. **Two are proposed rather than drafted**, because their
wording is argued from the record rather than dictated: a harvest proposes both from the completed cycles —
`sdlc harvest constraints` from the findings, `sdlc harvest decisions` from what they settled. **The areas are harvested**: `sdlc draft harvest`
drafts `areas.md` from what three cycles' plans proposed.

`.sdlc/theme.json` is a solution file and is **not** on that list: nobody is judged against a colour, so
a cycle may declare it and change a value like any other file. The pre-tool
hook denies every agent write to all seven, by file path and by shell command alike, with no exception.
**A refusal there is the design working, not a configuration problem to route around.** The hook matches
the text of the command, not the paths it resolves, so a commit message with a write verb beside a
protected file's name -- *Move techstack.md into place* -- is refused too: pass it with `git commit -F`.

## Skills: playbooks and single-responsibility skills

**Every skill is one of two kinds** (D-186), decided by what it does and never by who starts it, and a new one is
one or the other — never both — or it is not finished. It is single responsibility and composition:

- **A single-responsibility skill** does one job — **one kind of output**: a document written, edited or judged,
  the code changed, the pull request opened — and **starts no other skill**. It hands back to whatever ran it. A
  person may start one directly; a skill only ever run by another is always one.
- **A playbook** composes: it runs other skills, in order, and **does no stage work itself** — no code, no document
  written, no verdict. A playbook may run another playbook, and **what runs what never loops back**.

**A job that grows a second output is split**: the second becomes a single skill of its own, or goes to one that
exists, and a playbook runs both. `steer` and `resolve-conflict` showed it — each did its job and then ran the
checking after it — so that checking moved to `to-plan` and `remediate`, which run them.

**How a skill is named in a skill's text.** A playbook writes a skill it runs in bold code — **`verify`** — where it
runs it. Plain code is a mention: a route, or a hand-back's offer of the next step. A single skill never writes
another skill in bold code.

**Why.** One job per skill keeps each one readable and replaceable, and keeps the orchestration in one place
instead of copied into every stage. The loop is the case that showed it: written into each stage skill (D-29), it
was three copies of one procedure drifting apart; it is `to-plan`'s now (D-188).

**Where it is held.** The table under *Two kinds of skill* in [`skills/README.md`](skills/README.md) declares each
skill's kind and the skills each playbook runs, and four tests in `tests/Sdlc.Tests/PluginTests.cs` hold it: every
skill on disk has a kind and a playbook runs at least one skill; a playbook's bold-code steps and its row name the
same skills, both ways; a single skill writes no other skill in bold code; and what runs what never loops back. **Whether a single
skill quietly does two jobs, or a playbook does stage work of its own, no test can read** — that is a reviewer's
question, and the one to ask of every change to a skill.

## Keep the documentation current

**This is the section to come back to.** Every document describes a surface, so each goes stale the
moment that surface moves. Update it in the **same change** that moves it — never in a follow-up, because
a follow-up is a thing somebody has to remember, and the document is wrong in the meantime.

| If the change | update |
|---|---|
| adds, removes or renames a skill, or changes what one takes or refuses | [`skills/README.md`](skills/README.md) — its own section, its row in the kinds table, and the count in the heading if it moved — **and the skills table in [`docs/README.md`](docs/README.md) and the row in [`docs/reference/skills.md`](docs/reference/skills.md)**, both held by the suite against disk, and the skills list's `Takes` against the skill's `argument-hint` |
| adds or renames a concept the framework has a name for | [`docs/README.md`](docs/README.md), which defines each one once. A concept defined nowhere is one the next session works out from the code |
| changes a command's behaviour or options | `src/Sdlc.Cli/Usage.cs`, which is what `sdlc help` prints, and [`docs/reference/commands.md`](docs/reference/commands.md) |
| adds, moves or removes data the framework keeps — a file under `.sdlc/`, a ledger — or changes which command shows it | [`docs/reference/data-views.md`](docs/reference/data-views.md), one row each: where it lives, the command that shows it, who writes it. The suite holds its commands to the binary and its rows to the files only a person writes |
| changes what a correct install produces — a hook, a skill count, a version, either plugin manifest | [`docs/guides/installing-the-plugin.md`](docs/guides/installing-the-plugin.md), **including the table at the top**, and the Getting started steps in [`README.md`](README.md) |
| adds a pull-request check, or makes one refuse something it passed before | an entry in `src/Sdlc.Core/Chain/CheckChanges.cs` naming the check as it reports itself and the release line it ships in, so a cycle judged under an older release is told so and a person may accept it rather than rebuild (D-237) |
| adds, removes or reworks a refusal | [`docs/guides/handling-refusals.md`](docs/guides/handling-refusals.md), and its row in [`docs/reference/refusals.md`](docs/reference/refusals.md), which the suite holds against the guide's entries |
| changes how a blocking finding or a blocked verification is answered — the loops, refine, remediate, escalation | [`docs/guides/handling-blockers.md`](docs/guides/handling-blockers.md) |
| changes the flow a person walks through | [`docs/guides/adopting-the-framework.md`](docs/guides/adopting-the-framework.md) for adoption, [`docs/guides/running-a-cycle.md`](docs/guides/running-a-cycle.md) for a cycle, [`docs/samples/rolling-a-die.md`](docs/samples/rolling-a-die.md) where the sample walks it, and [`docs/cheat-sheet.md`](docs/cheat-sheet.md) when a step of the cycle is added, removed or reordered |
| adds, removes or renames a guide, a mechanism page, a reference list or a sample | that folder's `README.md` — its table row, its own `##` section, and any count in the opening line — **and** the Where to read more table in [`README.md`](README.md). The suite holds, for each of `docs/guides/`, `docs/mechanisms/`, `docs/reference/` and `docs/samples/`, that the index's headings and that table name the same set as the directory. A new kind of document gets a folder of its own, with its own index, and joins that test — the one exception is [`docs/cheat-sheet.md`](docs/cheat-sheet.md), a single page with no folder, which `DocumentCopyTests` holds instead |
| adds or changes a perspective | its document under `Perspectives/`, which needs a `Cover this` and a `Questions` entry for every stage or the suite rejects it, the perspectives list in `CONCEPT.md` §6.5 if one is added or renamed, and [`docs/mechanisms/perspectives.md`](docs/mechanisms/perspectives.md) — its table is held to the binary and the intent interview by the suite, and its prose if what switches one on, or what one does at a stage, moves |
| adds or changes a guidance entry | its document under `Guidance/` — a name, the files that switch it on, a heading, and an opinion that never weakens the gate's own steps — and `CONCEPT.md` §6.6 if one is added. [`docs/mechanisms/guidance.md`](docs/mechanisms/guidance.md) if what guidance is, or how a plan gets it, moves |
| adds or changes what a profile declares, or a stack rule | `Solutions/StackProfile` for the rows, `Constraints/Profiles/<profile>.md` for the rules, and [`docs/guides/declaring-the-stack.md`](docs/guides/declaring-the-stack.md), which is where a person reads both. A rule count stated in a document is held by the suite. **A new rule reaches no existing solution until its row is added there** — say so wherever the release is described |
| adds, removes or changes a build settings file, or what one does | `Solutions/BuildSettings`, which is the one list — its path, its one-line summary, its detail and its template — and [`docs/guides/declaring-the-stack.md`](docs/guides/declaring-the-stack.md), which carries the table of the five. The draft's rows, the options menu, `sdlc scaffold`, `sdlc stack` and the harness all read the list, so none of them is a second place to edit |
| adds, removes or renames a tool under `tools/` | [`tools/README.md`](tools/README.md) — its row and its own section |
| changes the factory's agent image, or adds a file under `factory/` | [`factory/README.md`](factory/README.md) — its table and the file's own section, which the suite holds against the directory — and [`docs/guides/setting-up-the-factory.md`](docs/guides/setting-up-the-factory.md) step 2 when building or running it changes. **Build the image** (`docker build -f factory/Dockerfile .`): the suite reads it as text, and CI builds it |
| adds or removes a file only a person writes | `ProtectedPaths` (its description, its reason, and `Names`), the count in [`README.md`](README.md), [`skills/README.md`](skills/README.md), [`skills/draft/SKILL.md`](skills/draft/SKILL.md), the table in [`docs/mechanisms/protected-files.md`](docs/mechanisms/protected-files.md), the denial table in [`docs/guides/handling-refusals.md`](docs/guides/handling-refusals.md) and its row in [`docs/reference/refusals.md`](docs/reference/refusals.md), the table in [`docs/guides/adopting-the-framework.md`](docs/guides/adopting-the-framework.md), and `CONCEPT.md` §5.3 and §8 |
| moves the project boundary, an operation's shape, or where a new thing goes | [`src/README.md`](src/README.md) |
| adds or removes a supported host, or changes what one supports | the hosts table in [`README.md`](README.md), and `CONCEPT.md` D-46 if the reasoning moves |
| changes the layout, the build, the enforced properties, or what to keep current | this file |
| changes where the project stands, its version, or what is not done | the Where it stands table in [`README.md`](README.md) — one row per capability, saying what has proved it — and the release's entry in [`CHANGELOG.md`](CHANGELOG.md) |
| changes what the framework is, or what it is for | the definition, whose first sentence a test holds in every place the framework introduces itself: the opening of [`README.md`](README.md), `CONCEPT.md` §1, the `description` of both plugin manifests and of `marketplace.json`, and the package's [`src/Sdlc.Cli/README.md`](src/Sdlc.Cli/README.md) and `<Description>`. The paragraph after it is word for word in the README, `CONCEPT.md` §1 and both plugin manifests; `marketplace.json` carries the first sentence alone, and the package's page and `<Description>` open with it. No test holds the paragraph, so change every place together |
| changes a skill count, the protected files, a feature, or what the binary is for | [`src/Sdlc.Cli/README.md`](src/Sdlc.Cli/README.md), which is the page nuget.org shows. Its counts are held by the suite; its feature list and wording are not |

### No solution is named

**This repository stands on its own.** No document, comment, test, fixture or commit message you write here names
a solution that adopted the framework, or any repository other than this one. Evidence a decision or a release
rests on is **described, not attributed** — *one real plan round*, *a governed solution's pipeline*, *a real cycle
of 88 rounds* — with its numbers kept, so the reasoning stays argued and nobody needs to know whose it was. A test
that wants a realistic name uses an invented one. No test holds this, because a test could only check for a name
by containing it; a reviewer does.

### Who owns what

**No document may restate what another owns.** The constraints live in `CONSTRAINTS.md` and are rendered
by `sdlc constraints`; the skills' surface in [`skills/README.md`](skills/README.md); every design
decision in `CONCEPT.md`, cited elsewhere rather than repeated; each directory's contents in that
directory's own index and nowhere else. **A new directory of documents gets its own `README.md`** —
describing it from a parent is the shape that drifts, because the parent is not what somebody opens when
they are already in the directory.

**[`README.md`](README.md) is for a person deciding whether to use this; this file is for an agent
changing it.** Product description, install, status and honest gaps belong there; the map, the build, the
enforced properties and the table above belong here. Neither grows a copy of the other.

**Four duplications are accepted, and each is paid for mechanically rather than promised.**

- The root README's Where to read more table names every guide, mechanism page, reference list and sample as
  well as their folders' own indexes. The index-parity tests hold it.
- A reference list is by nature a one-line copy of something a guide or `skills/README.md` owns — so
  each one links every line to its owner, and the suite holds it to that owner: the skills list against
  the skills on disk and their `argument-hint`, the refusals list against the refusals guide's entries.
  A reference line with no owner to link to is a guide paragraph in the wrong place.
- [`docs/cheat-sheet.md`](docs/cheat-sheet.md) is
  [`docs/guides/running-a-cycle.md`](docs/guides/running-a-cycle.md) as one line per step.
  `DocumentCopyTests` holds that both indexes link it and that every skill and command it names exists.
- The table in [`docs/mechanisms/perspectives.md`](docs/mechanisms/perspectives.md) names the perspectives.
  `DocumentCopyTests` holds it to the documents the binary carries and the names the intent interview
  brings.

### What is mechanised, and what is not

`tests/Sdlc.Tests/PluginTests.cs` holds most of the above: the skills on disk are exactly the ones
`CONCEPT.md` inventories, every skill names a command the binary has, no skill restates a constraint, the
README's counts and version are true, every guide it points at exists, every path this file links to
exists with the capitalisation it states — and index-parity tests, which compare each index to its
directory in both directions (the skills, the four document folders, the tools), so an index naming
something gone fails as loudly as one missing something new.

**What no test holds is whether a sentence is still true.** The install guide's table claimed one hook for
as long as the turn-end hook had existed, while the verification step eleven paragraphs down said two and
called one a failed install. Both were countable; neither was counted. **If you are changing a surface,
read the document that describes it** rather than trusting the suite to have caught it.

This file carries nothing a cycle could make untrue — no status, no current work, no version, no test
counts. `README.md` holds where the project stands.
