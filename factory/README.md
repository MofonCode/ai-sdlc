# The factory bundle

What runs unattended, kept apart from what a person uses in a cycle (D-91). **Today it
holds one thing: the factory's agent image.** The rest that D-91 names — the bundle's own plugin manifest,
and the pipeline templates `sdlc factory` writes — still live in the `sdlc`
plugin and the binary, and move here when there is a second template to ship.

| File | What it is |
|---|---|
| [`Dockerfile`](Dockerfile) | the image: an Azure Pipelines agent with everything a factory run needs already inside |
| [`Dockerfile.dockerignore`](Dockerfile.dockerignore) | what the image build may read from the repository |
| [`start.sh`](start.sh) | the image's entrypoint: register, run one job, exit, staying registered until the container is stopped |
| [`sdlc-factory-agent.service`](sdlc-factory-agent.service) | the systemd unit that runs it on a host, one fresh container per job |

**How to set a factory up with it** is [`../docs/guides/setting-up-the-factory.md`](../docs/guides/setting-up-the-factory.md)
step 2. This page says what the image is.

**It runs one governed solution's factory and pull-request pipelines**, on a Hyper-V VM, through an image of
that solution's own built on this one (see Upgrading, below).

---

## `Dockerfile`

**A Linux image that is an Azure Pipelines agent, carrying `sdlc`, Claude Code and the `sdlc` plugin, all
from the commit it is built from.** Built from the repository root:

```sh
docker build -f factory/Dockerfile -t ai-sdlc-factory-agent .
```

**Why an image rather than tools installed on an agent.** The pipeline installs whatever an agent lacks,
and a fresh container per job means no run inherits what the last one left. The skills are no longer a
reason: the pipeline starts every session with `sdlc claude`, which loads the plugin packed in the release
the solution pins (D-131), so the plugin the image installs serves only a session started with plain
`claude`.

| Inside | Why |
|---|---|
| the .NET SDK, Ubuntu 24.04 | the band `global.json` pins, which the suite holds to the `DOTNET_SDK` argument. A solution's own pin is applied by the pipeline's `UseDotNet@2` step |
| `sdlc` | packed from `src/Sdlc.Cli` in the same build and installed as a global tool. The plugin's hooks run `sdlc hook`, so it has to be on the PATH wherever Claude runs |
| the `sdlc` plugin | the two manifests, `skills/` and `hooks/`, copied from the same build and installed from them |
| Claude Code | the native installer, at the `CLAUDE_CODE_VERSION` argument: `stable` unless set |
| the Azure CLI, with `azure-devops` | the pipeline opens pull requests and reads the board through it |
| the Docker CLI | a solution's integration tests start their containers on the host's engine, through the mounted socket |
| git, jq, curl, unzip | what the pipeline's scripts call |
| the Azure Pipelines agent | at the `AZP_AGENT_VERSION` argument, with its dependencies |

It runs as a user named `agent`, uid and gid 1655, not root: the number is fixed because the unit below hands the
job's work folder to it before the container starts. **Nothing in it names the release version**: ask the image what
it carries with `docker run --rm --entrypoint sdlc ai-sdlc-factory-agent version`.

**The pack stage normalises line endings.** A raw string literal carries its source file's endings into
the binary's output, and a Windows checkout's are CRLF, so a binary packed from one prints
`sdlc 0.27.0\r` on Linux. The pipeline compares that line exactly, misses, and tries to reinstall from a
feed. The stage strips the CRs, and tells `.editorconfig` it has done so, so the image is the same whichever
machine built it.

**The pack stage says it is a release.** A pack made outside a pipeline is stamped `-local` (D-135), and the
image is built from a checkout at a release, so the stage packs with `CI=true`. CI checks the image's version
line carries no `-local`.

## `Dockerfile.dockerignore`

**What the build may read.** Build output, test results and `.git` stay out, so the binary is packed from
source alone and a working copy's leftovers never reach the image.

## `start.sh`

**Registers with the organization, runs one job and exits.** It reads:

| Variable | What |
|---|---|
| `AZP_URL` | the organization, as in `https://dev.azure.com/MofonCode` |
| `AZP_POOL` | the agent pool the factory's pipeline names under `pool:` |
| `AZP_TOKEN` | a personal access token with **Agent Pools (Read & manage)**, and nothing more |
| `AZP_AGENT_NAME` | optional; `sdlc-factory-<container hostname>` when unset |

A missing variable stops it with a sentence naming it. **The token registers the agent and the job is not
handed it**: the script unsets it before the agent starts. It is not a secret from the job, though: a job
holding the Docker socket can reach the host's engine and so the container's environment, which is why the
token is scoped to agent pools.

**The registration outlives the job.** It is removed only when the container is stopped (`systemctl stop`
or `restart`), not when a job ends. Between two jobs the next container is still starting, and a pool with
no agent registered **fails** a queued job at once rather than holding it: a merge that queued an
integration build in that gap lost it. Registered and offline, the agent makes the job wait, and the next
container's `--replace` takes the registration over.

**The Claude token is not here.** It is a secret variable on the pipeline, given to each job.

## `sdlc-factory-agent.service`

**Runs the image on a Linux host as a service: started on boot, a fresh container for every job.** The
container exits after its one job, and systemd starts a new one ten seconds later.

On the host, from a checkout of this repository at the release to run:

```sh
docker build -f factory/Dockerfile -t ai-sdlc-factory-agent .
sudo install -m 600 /dev/null /etc/sdlc-factory-agent.env     # then put the four variables in it
sudo cp factory/sdlc-factory-agent.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now sdlc-factory-agent
```

The environment file is one `NAME=value` per line, readable by root only. The unit mounts the host's
Docker socket and adds the socket's group to the container, so the `agent` user can use it.

**A container a job starts sees the host, not the agent's container**, because it runs on the host's engine. Two
flags in the unit make the two agree:

| Flag | Without it |
|---|---|
| `--volume /azp/_work:/azp/_work` | a job's `docker run -v <path>` is resolved on the host, which has no such folder: Docker makes an empty one owned by root and mounts that, so the container sees nothing the job wrote. A solution's Linux evidence script that mounts its checkout ran on nothing, and no cycle reached a verdict |
| `--network host` | a container a job starts publishes its ports on the host's `localhost`, which the agent's own `localhost` does not reach: a test that pings the Redis its run started fails every time |

**The work folder is `/azp/_work` on both sides**, the path `start.sh` registers the agent with, so a path inside the
job names the same folder on the host. The image carries the Azure Pipelines agent alone, so there is no other
runner's folder to share. Before each container starts, the unit empties the folder and hands it to uid 1655, so
one fresh container per job still means a fresh work folder per job (D-240).

**What the host network costs.** The agent's container shares every port and interface the host has, and its
hostname is the host's, which is the agent's name in the pool unless `AZP_AGENT_NAME` sets one. That is meant for a
host that exists for the agent, which the socket already asks for.

**What the socket costs.** Whoever can use a Docker socket controls that engine, so a job on this agent can
do anything the host's Docker can. Run it on a machine that exists for this, such as a build VM, and **not
on a person's own computer**, and never under a person's own account (D-96).

**Upgrading needs no rebuild for a new release** (D-201): every run installs the release its branch pins when the
image carries another, so the image's `sdlc` is a cache. Rebuild to refresh that cache, or to move what the image
itself carries — `sdlc guidance show agent-image` is the framework's opinion on how. The image is
built where it runs, and there is no registry until a second machine needs one. **Every image built on
this one is rebuilt too**: a solution whose tests need more than this image carries — browsers, say —
builds its own `FROM ai-sdlc-factory-agent` and points the unit at that, and Docker copied the old base
into it when it was built. Rebuilding only the base changes nothing the agent runs.

```sh
git checkout <the release> && docker build -f factory/Dockerfile -t ai-sdlc-factory-agent .
docker build -t <the solution's image> <its directory>      # each image built FROM this one
sudo systemctl restart sdlc-factory-agent
docker run --rm --entrypoint sh <the image the unit runs> -c 'sdlc version'
```

**A release that changes the unit asks for it to be copied again**, before the restart, since the host runs the
copy in `/etc/systemd/system/` and not this file; a unit pointed at a solution's own image is pointed at it again.
The changelog says when a release changes it:

```sh
sudo cp factory/sdlc-factory-agent.service /etc/systemd/system/ && sudo systemctl daemon-reload
```

The last line of the block above is the check: it must name the release the pipelines pin. An agent left on an older one
fails the pipeline's install step, which reaches for a feed `sdlc` is not on.
