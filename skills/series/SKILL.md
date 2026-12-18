---
name: series
description: Run a series -- wave after wave into one series branch, ending in one pull request, until nothing on its list can be worked unattended. It starts the series with sdlc series start, which freezes its list and prints it, or continues one that stopped or paused, and runs sdlc series run, which starts each wave, merges what each carried and tests the result; or, asked to finish one, runs sdlc series finish, which opens its pull request for what it has. Each wave carries its own cycles: blockers first, then the rest. Under approval required it plans nothing and builds approved cycles. A single skill: it starts or continues a series and hands back what it did. Use when a person wants a sliced piece of work carried through to the end without stopping at each wave, and as the factory's run.
compatibility: Requires the sdlc binary on PATH, from the MofonCode.Sdlc.Cli dotnet tool, and a git repository. Every command here is that binary, so without it the first step fails.
argument-hint: "[<id>] [--buffer <n>] [--finish]"
allowed-tools: Bash(sdlc *), Bash(git *), Read, Glob, Grep
---

# Run a series

**A single skill** (D-186): it starts a series, or continues one that stopped, and hands back what it did. **A series
handles waves, never cycles** (D-234): `sdlc series run` starts a wave, waits for it to close, merges it into
`series/<id>` and tests the result, and starts the next -- until a wave finds nothing on the list it can take. Then
**one pull request** for all of it.

**Each wave carries its own cycles** -- picks them, plans them, builds them, merges them -- and holds nothing that
depends on anything else in it (D-236). While anything on the list is something else's blocker, a wave takes only
blockers; once none is left, it takes everything ready. A wave that finds a new blocker writes it down, parks what it
holds up, finishes what is running and closes, so the next wave handles the blocker straight away (D-235).

| Setting | A series |
|---|---|
| `approval: none` | plans and builds, wave after wave, asking nobody |
| `approval: required` | plans nothing: builds only cycles a person already approved, taking an approved parked cycle back once what it waits on has merged |

A person approves each plan before it is built where approval is required, so a run that planned past that point
would break what the setting is for.

## Start it

```
sdlc series start [--buffer <n>]
```

**`--buffer`** is how many cycles a wave has in progress at once, planning or building -- 2 when the person names none.
Each runs in a process of its own, so more at once reach a usage limit sooner. Pass it only when the person gave one.

It opens `series/<id>` from the integration branch in a worktree beside the repository, commits the series' record
there, and prints the worktree's path alone. Show what it said on standard error verbatim: what the series will do
under this solution's approval setting, and **its list** (D-231) -- everything it may take, how many, and the waves it
is forecast in. **The list is what the series takes on, and nothing else**: there is no other limit, so say its size
in one line. **A refusal is final**: show it and stop.

## Run it

```
sdlc series run <id>
```

**One command, and it drives the series itself**, starting a process for each step that needs one -- each wave's
planning and judging, each cycle's build, the pull request at the end -- each with its tools named and **never with
permission checks switched off**. It asks nothing and takes as long as it takes: run it where your host lets a long
command finish, and tell the person in one line that the series has started, where its log is, and that you will tell
them as it goes. **Never run a wave or a cycle yourself** in this session: if the command refuses, show what it said.

## Keep the person told

**Nobody waits blind** (D-239). The command reports every event on standard error as it happens, and the same lines go
to the run's log, whose path it prints first: `.sdlc/logs/series-<id>.log` in the main checkout. Follow one of them
while it runs, if your host can watch a command's output or a file, and relay:

- **every line marked `WARNING` or `ERROR`, at once and in full** -- a usage limit and when it resets, a push that
  failed, an item that waits for a person, a build refused a command, a wave stopped partway. Say it is a warning or an
  error, and what the series is doing about it: a limit is waited out on its own, so say that rather than asking
  anything;
- **the rest as one short line** each time something lands -- a wave started, a document written, a round clean, a
  cycle merged -- never more than one a few minutes, and the heartbeat only when nothing else has been said for a while.

The log is for reading. Never decide anything from it: `sdlc series status` reads the records, which keep every warning
and error too, under *Needs attention*.

## Continue one that stopped or paused

**Given a series' `<id>`**, the person is continuing a series that stopped -- a usage limit, a closed session, a
process killed -- or **paused** at a factory run's time limit, open, everything pushed (D-252). Start nothing new: run
it again, `sdlc series run <id>`. It runs in the series' worktree, opened from `origin` when this machine has none, so
a series the factory paused overnight is continued here; the wave it stopped in picks up where it stopped (D-230,
D-233). With no `series/<id>` here or on `origin`, it says so: show it and stop.

## Finish one early

**Given `--finish` and a series' `<id>`**, the person is cutting the series short -- it paused, and they would rather
take what it has than continue it:

```
sdlc series finish <id>
```

It starts no wave, closes the open one where it stands, merges it, and opens the series' pull request for what it has.
What it never built is released, and a build that reached no merge stays on its pushed branch with nothing to ask, so
**the next series takes all of it** (D-250, D-252). Say that in one line, then hand back as below.

## Hand back

Show what `sdlc series run` printed verbatim, then:

```
sdlc series status <id>
```

verbatim -- what needs attention first, then each wave, what kind it was, each item and where it stands, the blockers it
found, what it took out with the branch its work is on, and what needs a person, each item it could not plan with the
`cycle/<id>/plan` branch its documents moved to -- and the pull request's link. **Close with one plain offer**:
*review the pull request -- merging accepts the whole series, report and all; to change anything in it, say what
instead* (`/sdlc:remediate`), naming the cycle. **Rejecting it is one step**: `sdlc draft abandon --series <id>` prints
the record a person places to stop every cycle that exists only in the series, with their reason; an approved cycle
already on the integration branch stays as it stands, to be built again. Then stop.

## What you may not do

- **Plan, build, verify, remediate or merge anything** yourself: the waves do, in processes of their own.
- **Approve anything**, or write any file only a person writes.
- **Add work to the list.** A blocker a wave finds joins it because a cycle on it waits on that blocker; nothing else
  does. A successor proposed mid-run waits for a later series (D-231).
