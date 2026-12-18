---
name: factory
description: Start the factory -- the unattended run on your platform's pipeline that carries everything ready through a series into one pull request. It runs sdlc factory run, which works out the pipeline, its branch and its input from what the solution records and starts it through gh or az, signed in as you, then hands back what started and where to watch it. A single skill. Use when a person says run the factory, start the factory, or run it overnight.
compatibility: Requires the sdlc binary on PATH, from the MofonCode.Sdlc.Cli dotnet tool, a git repository, and the platform's CLI -- gh or az -- signed in. Every command here is that binary, so without it the first step fails.
argument-hint: "[--buffer <n>] [--timeout <minutes>] [--series <id>]"
allowed-tools: Bash(sdlc *), Read
---

# Start the factory

**A single skill** (D-186): it starts the factory and hands back. The factory is a series run on the platform's own
agent, from the integration branch: wave after wave until nothing on its list can be worked unattended, ending in one
pull request and a sitrep (D-234). **Starting it is the decision to spend** (D-143), so only a person asks for it.

```
sdlc factory run [--buffer <n>] [--timeout <minutes>] [--series <id>]
```

**`--buffer`** is how many cycles each wave has in progress at once, 2 when the person names none. Pass it only when
they gave one.

**`--timeout`** is the run's time limit in minutes, its spend ceiling, 30 to 2880; the pipeline's own is 360 (D-241).
Pass it only when the person gave one, in minutes: *twelve hours* is `--timeout 720`. A hosted agent stops a job at six
hours whatever it says.

**The run pauses before its limit, it does not fail** (D-252). Forty-five minutes before it, nothing new starts; ten
minutes before it, what is running is stopped and pushed, and the series pauses, open. **A rerun of that same run
continues the same series**, which the run remembers; where the platform offers no rerun of a job that ended green, a
new run with `--series <id>` does the same. **`--series`**
continues a paused series from a new run instead, by its id: pass it only when the person names one. A new run with
neither is refused while a series is paused, so two never build the same work.

It prints the command it runs -- `gh workflow run sdlc-factory.yml ...` or `az pipelines run --name sdlc-factory ...` --
then runs it through the platform's CLI, signed in as the person. Show what it printed verbatim. **When it refuses**:

| It says | What to do |
|---|---|
| the solution is local | nothing to start: a factory needs a platform. Say so and stop |
| there is no factory pipeline | `sdlc factory` writes it; merge it and set it up as *Setting up the factory* says, then ask again |
| the time limit is out of range | ask the person for one from 30 to 2880 minutes, or leave it out for 360 |
| the pipeline was written before a time limit could be picked | `sdlc factory` writes it again, which the upgrade pipeline does; merge it, or start this run without `--timeout` |
| the series is not an id | ask which series, by its id, as `sdlc series status` names it |
| the pipeline was written before a run could continue a series | `sdlc factory` writes it again, as the upgrade pipeline does; or continue it here with `/sdlc:series <id>` |
| the CLI is not on the PATH, or did not start the run | the person signs in to `gh` or `az`, or names their Azure DevOps pipeline with `--pipeline <name>`; show what it said |

## Hand back

One line: the factory has started, on which branch, with what buffer, inside what time limit, and whether it continues a
series. Then one plain offer: *watch it from the
Actions tab or Pipelines, and read its sitrep when it ends; it opens one pull request, which you review and merge*.
Then stop.

## What you may not do

- **Start it unasked**, or on a schedule: a person's request is the decision.
- **Run the series here instead.** The factory runs on the platform; a series in this session is `/sdlc:series`.
