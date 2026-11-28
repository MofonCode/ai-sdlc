---
name: factory
description: Start the factory -- the unattended run on your platform's pipeline that carries everything ready through a series into one pull request. It runs sdlc factory run, which works out the pipeline, its branch and its input from what the solution records and starts it through gh or az, signed in as you, then hands back what started and where to watch it. A single skill. Use when a person says run the factory, start the factory, or run it overnight.
compatibility: Requires the sdlc binary on PATH, from the MofonCode.Sdlc.Cli dotnet tool, a git repository, and the platform's CLI -- gh or az -- signed in. Every command here is that binary, so without it the first step fails.
argument-hint: "[--buffer <n>]"
allowed-tools: Bash(sdlc *), Read
---

# Start the factory

**A single skill** (D-186): it starts the factory and hands back. The factory is a series run on the platform's own
agent, from the integration branch: wave after wave until nothing on its list can be worked unattended, ending in one
pull request and a sitrep (D-234). **Starting it is the decision to spend** (D-143), so only a person asks for it.

```
sdlc factory run [--buffer <n>]
```

**`--buffer`** is how many cycles each wave has in progress at once, 2 when the person names none. Pass it only when
they gave one.

It prints the command it runs -- `gh workflow run sdlc-factory.yml ...` or `az pipelines run --name sdlc-factory ...` --
then runs it through the platform's CLI, signed in as the person. Show what it printed verbatim. **When it refuses**:

| It says | What to do |
|---|---|
| the solution is local | nothing to start: a factory needs a platform. Say so and stop |
| there is no factory pipeline | `sdlc factory` writes it; merge it and set it up as *Setting up the factory* says, then ask again |
| the CLI is not on the PATH, or did not start the run | the person signs in to `gh` or `az`, or names their Azure DevOps pipeline with `--pipeline <name>`; show what it said |

## Hand back

One line: the factory has started, on which branch, and with what buffer. Then one plain offer: *watch it from the
Actions tab or Pipelines, and read its sitrep when it ends; it opens one pull request, which you review and merge*.
Then stop.

## What you may not do

- **Start it unasked**, or on a schedule: a person's request is the decision.
- **Run the series here instead.** The factory runs on the platform; a series in this session is `/sdlc:series`.
