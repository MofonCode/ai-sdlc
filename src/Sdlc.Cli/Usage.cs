namespace Sdlc.Cli;

/// <summary>What the gate can be asked to do.</summary>
internal static class Usage
{
    /// <summary>
    /// Which drafters exist, for a message about one that does not.
    /// </summary>
    /// <remarks>
    /// Only what is built is offered. Naming a drafter this cannot run would send someone looking for
    /// the flag that makes it work, which is the confusion the whole draft pattern exists to avoid.
    /// </remarks>
    public const string Drafters =
        "One of: approval <id>, abandon <id>, abandon --series <id>, solution, techstack, harvest <file>. "
        + "A constraint is harvested from the completed cycles, 'sdlc harvest constraints', or begun empty, 'sdlc constraints --new'.";

    /// <summary>The usage text, written to standard output for help and to standard error for a
    /// usage error.</summary>
    public const string Text = """
        sdlc - the gate for an ai-sdlc governed solution.

        Usage
            sdlc <command> [arguments] [--option value]

        Commands
            init                     Adopt the framework into this repository. Run by a person.
                                     Commits what it writes, creates the integration branch and
                                     switches to it, and drafts the three files only a person
                                     places -- solution, techstack, constraints -- beside them.
            new                      Open a cycle: allocate its id, claim it where every worktree of
                                     the repository looks, and create its directory. Refuses until
                                     a declared stack is in place. In a sandbox, the cycle opens
                                     beside the others. The intent skill runs it; you rarely type it.
            scaffold <id>            Write the solution skeleton -- a solution file, its projects, the
                                     architecture tests and a reference slice -- and the .NET build
                                     settings it compiles under. On a solution adopted into existing
                                     code, never the skeleton: only the build settings files that
                                     cycle's plan declares. Writes what is absent and leaves what is
                                     there. Refuses without an approved plan: adoption writes no
                                     code and no build settings.
            constraints              Render the constraint set in force.
            constraints show <id>    One rule in full, in force or superseded.
            constraints --new        An empty entry at the next free LOC_ id, for a rule a person
                                     has in mind. Writes nothing; takes no wording.
            areas                    Each area areas.md defines: the files it covers today, the
                                     rules and decisions carrying it, and entries naming an area
                                     nobody defined. Exits 1 when an area covers no file, which
                                     stops a round until it is fixed.
            gate <id>                Say whether a cycle's build may run. Exits 1 if not.
            verify-chain <id> [--base <branch>]
                                     Re-establish the whole chain from the repository. Exits 1 if
                                     it does not hold. This is the pull-request check. --base is the
                                     target branch: a pull request changing only the cycle's
                                     planning documents then gets the admission check -- plan,
                                     approval, hashes, no verify.
            verify-chain slices/<slug>/plan --base <branch>
                                     The same check for a slicing's pull request: every cycle it
                                     carries gets the admission check, its successors must be
                                     sound, and a plan that needs a file only a sibling's plan
                                     creates is refused (D-125).
            verify-chain wave/<id> --base <branch>
            verify-chain series/<id> --base <branch>
                                     The check for a run's pull request: every cycle whose folder
                                     it changes gets the whole chain, an abandoned one is admitted
                                     as a record, and every test named in every cycle's plan must
                                     have passed in the last cycle's run.
            verify-chain <branch> --base <branch>
                                     On a branch that is no cycle's: no cycle needed when everything
                                     it changes is the pin, what 'sdlc init' and 'sdlc factory'
                                     write, answers in the declared stack to what the release asks,
                                     and dependency versions. Each file must be what this release
                                     writes from the base's copy, a pipeline step by step (D-133);
                                     a dependency file may move only versions, of any size (D-134).
                                     Anything else is refused: there is no chain.
            admission <branch> --base <branch>
                                     Print true when everything a pull request changes is a record
                                     of work in progress -- a cycle's folder, a successor, a
                                     series' record: a plan, a slicing, an admission -- so a
                                     pipeline may skip the build and tests; false when one path is
                                     anything else, a file a person wrote under .sdlc/ included, or
                                     a cycle's file is deleted, as a harvest's close does: a
                                     solution's tests may read those. The chain still judges it
                                     (D-193, D-229). Always exits 0.
            tested <branch>          Print true when this promotion merges exactly <branch>'s tip
                                     and the platform's runs on it, piped in, list a green one,
                                     so a pipeline builds and skips the tests; false for anything
                                     else, or anything it cannot read. Holds no token (D-196).
                                     Always exits 0.
            promotion <source> --base <target>
                                     Print true when a pull request promotes the integration
                                     branch or a release/* branch into another branch, so a
                                     pipeline skips the chain; false when it targets the
                                     integration branch or a release branch. Exits 1 when any
                                     other branch targets another branch.
            branch-policy            Print the commands that set the default branch policy on
                                     this solution's platform: pull requests only, nobody
                                     bypassing, the pipeline required, squash into the
                                     integration branch and merge commits into the default
                                     branch. When the integration branch is the default
                                     branch, a trunk, one squash policy and no promotion.
                                     Applies nothing; run them as an administrator.
                                     --approvals <n> asks every pull request for n approvals;
                                     --owner <who>[,<who>] names who must give one, as a
                                     CODEOWNERS line on GitHub and a required reviewer on
                                     Azure DevOps; --self-approve lets an author's own vote
                                     count on Azure DevOps, and on GitHub, which never counts
                                     it, needs a team: --self-approve <team> lets that team
                                     bypass the rules on a pull request.
            branch <id> <kind>      Print the one git command that puts the working copy on the
                                     branch a kind of work happens on -- plan, build,
                                     build-unattended or forward -- creating it from the right
                                     base: the integration branch once the plan is admitted to
                                     it, before that the plan's own branch or the admission
                                     branch carrying it. A plan only in a sandbox is refused
                                     until 'sdlc admit' takes it out. 'sandbox' opens a
                                     worktree on sandbox/<id> beside the repository, where every
                                     cycle the work turns into is planned. 'plan --worktree'
                                     opens the one cycle in a folder of its own. Both name each
                                     file only a person writes that differs here from the base
                                     they start from, which they will not hold (D-223). 'plan'
                                     without a worktree refuses uncommitted work, which the switch would
                                     carry, and a local plan branch whose ledger lacks the
                                     approval the integration branch holds (D-123).
            branch <id> remediate    Print the path of a worktree on the cycle's build branch -- the
                                     one its pull request is from -- opening it when absent, from
                                     the local branch or the remote's. Where remediation works, on
                                     a blocked, escalated or passed cycle (D-185).
            branch <id> wave         Print the git command that opens wave/<id> from the sandbox
                                     sandbox/<id> -- named by its first cycle -- in a worktree
                                     beside the repository, or on wave/<id> when it exists. Where
                                     the wave runs: 'sdlc wave run' there.
            build [<id>]             Build it (D-178, D-184, D-187): commits the approval a person
                                     placed in the sandbox if it is uncommitted, admits the plan
                                     when it is only in a sandbox, opens the build's worktree beside
                                     the repository, starts the build's own process there running
                                     /sdlc:build <id> --unattended -- headless, its tools named
                                     (the skills it runs, sdlc, git, dotnet, gh, az, and each
                                     command solution.md's build_tools names; D-202), never with
                                     permission checks off, never marked as a reader --
                                     says first which build_tools it was granted and any shell
                                     rule this machine's own settings add that the factory would
                                     refuse, waits, prints what the process handed back and names
                                     each command it was refused, so a refusal never reads as a
                                     failing test (D-224), and prints the report. Exits 0 on a
                                     pass, 1 on blocked or escalated. With no id, every queued
                                     cycle in one process started from here, each in a worktree
                                     of its own; a plan only
                                     in a sandbox is queued only when named. Refuses when the
                                     build's process cannot start, or ends without a report. The
                                     one stage this binary runs rather than names a skill for.
            wave run [--buffer <n>] [--no-pr]
                                     On wave/<id>: run the wave to its end. With no record yet it
                                     takes its items -- the cycles it carries ready to build, or
                                     from the backlog the ready blockers, else everything ready --
                                     and records them in .sdlc/waves/<id>/wave.json. Each item is
                                     planned if it needs it (approval: none), then built on its own
                                     branch in a process of its own, at most --buffer in progress
                                     at once (2 unless the record says), never two whose plans
                                     declare the same file. Each that passes is merged into the
                                     wave, one at a time under a lock, with the whole suite run on
                                     the result -- dotnet build and dotnet test, or the solution's
                                     suite_command (D-242); a merge that conflicts or fails is
                                     undone. A cycle that stops is judged once under approval: none
                                     -- a blocker it needs written and the cycle parked, then
                                     nothing more starts, what runs finishes and the wave closes --
                                     or taken out, its branch pushed. An item it could not plan
                                     waits for a person on cycle/<id>/plan, cut from the
                                     integration branch and pushed, never on the wave's branch.
                                     Then, unless --no-pr, the wave's one pull request. A usage limit or a failed service is
                                     waited out and the step run again; a host no wait mends stops
                                     the wave partway. Each event goes to standard error and to
                                     .sdlc/logs/wave-<id>.log in the main checkout, each WARNING
                                     and ERROR marked, and each warning and error is kept in the
                                     record too. Refused off a wave's branch. --solution names its
                                     worktree.
            wave defer <cycle> --needs <slug> --what <line> --why <reason> [--test <name> --results <file>]
                                     Write a blocker a wave found as a successor that blocks the
                                     cycle, waiting on nothing, and park the cycle on it. For a test
                                     that comes and goes, --test and --results are checked first:
                                     the run shows it failing, a recorded run shows it passing.
                                     Refuses a cycle with no plan, one parked already, a slug taken,
                                     and a cycle that had a blocker found once already. Commits
                                     nothing.
            wave note <cycle> --note <file> --why <line> [--ask <question>]...
                                     Write why a wave takes a cycle out, in a line, and each
                                     question a person must answer before a later run can carry it
                                     through, to the file the wave named; the wave records both
                                     with the take-out. At most 5 questions. Commits nothing.
            wave status [<id>]       The wave's kind, each item and where it stands, the blockers
                                     it found, what it took out and why, what it released and what
                                     needs a person.
            series start [--buffer <n>]
                                     Start a series: series/<id> from the integration branch, in
                                     a worktree beside the repository, its record committed there
                                     at .sdlc/series/<id>/series.json with the cycle buffer it hands
                                     each wave (2 unless --buffer says), the approval setting, and
                                     its list: everything it may take, worked out from the backlog
                                     against its branch, forecast in the waves what waits on what
                                     puts it in, leaving out what waits on work it does not carry.
                                     Under approval: none it holds what earlier runs left out too,
                                     once ready again: one left with questions after a commit on
                                     its plan branch (a steer) or build branch (a remediation),
                                     and names each that still waits for a person.
                                     The list is all it takes on. Prints the worktree's path alone;
                                     what it will do, its list and the next command go to standard
                                     error. Under approval: required it builds only approved
                                     cycles. Refuses a buffer below one, and while a series paused
                                     at its time limit is still open, naming it: one at a time.
            series status [<id>]     The series' list and where each item on it was taken, its
                                     waves and each one's kind, each item's cycle and where it
                                     stands, which of its steps its own files show done, and each
                                     wave's blockers found, cycles taken out, items released and
                                     items needing a person; then the backlog judged against the
                                     series branch. Every warning and error its waves met comes
                                     first, under Needs attention, and an open wave's last
                                     activity after it.
            series run [<id>] [--until <time>]
                                     Run the series to its end from its worktree: start a wave from
                                     the series' latest, handing it the list; when it closes, merge
                                     it into series/<id> -- reusing the wave's last test run when
                                     the series did not move, else testing the merge -- copy what it
                                     carried into the record and push; and start the next, until a
                                     wave takes nothing. Then take in the integration branch if it
                                     moved, tested the same way, and start /sdlc:pr --run. An item
                                     a wave could not plan is handed to no later wave. Under
                                     approval: none each wave also builds the series' cycles
                                     planned and never merged; one judged and taken out twice
                                     stays out (D-247, D-248). A wave that took out only builds
                                     with no verdict leaves them off the rest of the run and the
                                     series goes on; the second in a row ends it (D-253). Each event
                                     goes to standard error and to .sdlc/logs/series-<id>.log in
                                     the main checkout, each WARNING and ERROR marked; on a
                                     pipeline each is raised as its annotation too. Exits non-zero
                                     when it stops before its pull request. Run from anywhere else
                                     it runs in the series' worktree, opened from origin when this
                                     machine has none. --until is the time it must be done by: 45
                                     minutes before it nothing new starts, 10 minutes before it what
                                     runs is stopped and pushed, and the series pauses, open, and
                                     exits zero; running it again continues it. The factory runs this.
            series finish [<id>]     Cut a series short: no new wave starts, its open wave closes
                                     where it stands -- what it never built released, a build that
                                     reached no merge left on its pushed branch with nothing to ask
                                     -- and is merged, and its pull request is opened for what it
                                     has. What it left, the next series takes.
            factory run [--buffer <n>] [--timeout <minutes>] [--pipeline <name>] [--series <id>]
                                     Start the factory on the recorded platform, through its own
                                     CLI signed in as you: 'gh workflow run sdlc-factory.yml' on
                                     GitHub, 'az pipelines run --name sdlc-factory' on Azure
                                     DevOps (--pipeline names another), on the integration
                                     branch, with the cycle buffer its series hands each wave (2
                                     unless --buffer says) and the run's time limit, its spend
                                     ceiling (360 minutes unless --timeout says, 30 to 2880).
                                     --series continues a paused series rather than start one; a
                                     rerun of the run that started it does so unasked. Prints the
                                     command, then runs it. Refuses on a local solution, with no
                                     pipeline written, a time limit out of range, a series that is
                                     not an id, or either asked of a pipeline written before it
                                     could be.
            factory                  Write the factory's pipeline for the recorded platform: a run
                                     a person starts, never a schedule, of one series from the
                                     integration branch -- 'series start' with the cycle buffer
                                     asked for as its input, or the series the run already carries,
                                     then 'series run' told when the time limit ends the job --
                                     one run at a time, inside the time limit picked when it
                                     starts, six hours unless somebody says, proving the hooks
                                     refuse before it builds, and publishing the sitrep. It never
                                     merges. Refuses on a local solution. --keep leaves a file
                                     that already carries every step this release writes as it
                                     is, and otherwise writes this release's steps with the
                                     team's pool and steps carried in and an older release's left
                                     out, naming each; the upgrade pipeline runs it that way.
            lead show <reference> [--onto <branch>]
                                     Fetch a lead and print it in one shape for 'intent --from':
                                     azuredevops:1234 or github:56 through az or gh, a
                                     suggestion:<cycle>/<finding>, a ready successor:<slug>, or a
                                     file path. What came from outside is fenced as untrusted text.
                                     Refuses a successor that is not ready: judged against the run
                                     branch checked out here, wave/<id> or series/<id>, or the one
                                     --onto names, else the integration branch. Jira is not read yet.
            successors               Every slice waiting on another's code, as a file in
                                     .sdlc/successors/, and where each stands -- waiting, ready,
                                     stuck behind an abandoned cycle, unresolved, or held by a
                                     person -- worked out from the record. Ready means everything
                                     it succeeds is on the integration branch with a passing
                                     verify (D-125); held means nothing unattended starts it,
                                     and a person starting it lifts the hold (D-220).
            backlog [--onto <branch>]
                                     Every successor and every parked cycle, in the waves they come
                                     ready in -- ready now, then after one more merge, and so on
                                     -- each with what it builds and how to start it, and apart
                                     from them the stuck and the unresolved. A view; it writes
                                     nothing (D-145). --onto judges against the branch a run
                                     builds onto: a predecessor is merged once its passing verify
                                     is committed there. A branch that is nowhere is refused.
            discard                  In a sandbox: what throwing it away would lose. Each cycle
                                     is empty, can go, is worth recording -- it fixed a decision,
                                     or its readers raised something -- or is recorded already.
                                     Prints the removal for a person to run once nothing worth
                                     recording is unrecorded, and exits 1 until then. Deletes
                                     nothing.
            tidy                     The worktrees and local branches the framework opened whose
                                     work has reached the integration branch: a plan branch once
                                     its plan is there, a build once its verification passes there,
                                     a slicing or sandbox once every cycle it carries is, a wave or
                                     series once every cycle it built passed there, a plan's
                                     probe once its cycle's plan is there, anything of an
                                     abandoned cycle, and anything carrying a cycle the harvest
                                     ledger there records closed. Prints the removal for a person to run.
                                     Deletes nothing, and leaves remote branches alone.
            upgrade [<release>]      Everything that moves to take a release, in order, with what
                                     each is on now: this machine's tool, the plugin, this
                                     solution's pin and what 'sdlc init' writes -- a run of its
                                     upgrade pipeline when it has one -- the factory when it has
                                     one, and the open cycles still pinning an older release.
                                     Without a release, the one this machine runs.
                                     Always answered by this machine's release, never the pinned
                                     one. Runs nothing.
            upgrade apply [--push]   Move the solution to this machine's release, from its
                                     integration branch: adoption, the factory's merge, and what
                                     an upgrade may carry committed on upgrade/sdlc-<release>,
                                     checked as the pull request will check it. --push pushes it
                                     and opens the pull request, only when the check holds. The
                                     upgrade pipeline runs this as the release it installs. A
                                     manifest already pinning this release, and changed in nothing
                                     else, is the move's own and goes in its commit. Never
                                     moves a solution back: revert the upgrade's pull request.
            park <id>                Compare a cycle's plan with every plan not yet built. A file
                                     only another creates parks it: writes parked.md with what it
                                     waits on, keeping its spec and plan. A file two plans both
                                     name is reported. The plan skill runs it.
            unpark <id> [--onto <branch>]
                                     Take a parked cycle back once everything it waits on merged
                                     with a passing verify; its spec and plan are then read again
                                     against what merged. Refuses one still waiting, saying why.
                                     --onto counts what passed on the branch a run builds onto.
            successor check          Refuse a successor file that cannot be read, one naming a
                                     cycle or slug that does not exist, and a loop through
                                     succeeds:. Exits 0 when the set is sound.
            successor start <slug> <id> [--onto <branch>]
                                     In a cycle opened for a ready successor, on its plan branch:
                                     refuse unless it is ready, then delete its file there. The
                                     intent then records lead: successor:<slug>. /sdlc:intent
                                     --from successor:<slug> runs it. Ready is judged as for
                                     'lead show': on a run branch, against that branch.
            slices <slug> <id> <id>...
                                     Print the one git command that composes slices/<slug>/plan:
                                     the integration branch with each sibling's plan branch merged
                                     in, so one pull request admits every plan sliced together.
                                     Refuses a sibling with no plan branch, plan or approval
                                     ledger, and a plan that needs a file only a sibling's plan
                                     creates; names the files two plans share. /sdlc:pr --plan
                                     runs it.
            admit                    In a sandbox: print the one git command that takes its
                                     approved cycles' folders, and the successors it wrote, onto
                                     cycle/<id>/plan for one or slices/sandbox-<id>/plan for
                                     several, from the integration branch, in a worktree beside
                                     the sandbox. What the gate does not let through stays. Refuses
                                     outside a sandbox, with nothing approved, over uncommitted
                                     changes in an approved cycle, and a plan that needs a file
                                     only a sibling's plan creates. Abandoned cycles go with it as
                                     records. 'sdlc build <id>' runs it, and /sdlc:pr --plan
                                     runs it.
            operate [--since <hours>h] [--dry-run]
                                     Read production's errors from the telemetry store solution.md
                                     declares, grouped by signature, personal data stripped, and
                                     file each new one as a bug on the platform's tracker -- a lead.
                                     Not filed again while open, or once a person dismissed it.
                                     A person runs it; no pipeline does.
            guidance                 The guidance a plan is handed: every entry, the framework's
                                     and the solution's own under .sdlc/guidance/, which win by
                                     name, and the files that switch each on. Advises; never
                                     blocks (D-195).
            guidance show <name>     One entry in full.
            guidance <id>            The entries a cycle's plan switches on by its declared
                                     files, in full, for the planner to read.
            perspective show <name> --for <stage> [--cover]
                                     One perspective for one stage -- intent, spec, plan, build or
                                     verify: its method, the questions a fresh reader asks, its
                                     rules and its evidence; with --cover, the author's short list.
            perspectives <id>        Which perspectives a cycle gets and why: always on, named by
                                     the intent, or brought by the plan's declared files.
            sitrep                   The morning's page, in Markdown: built cycles ready to merge
                                     and in what order, with the ones expected to conflict;
                                     what needs a person; each wave and series still open, a
                                     series with how many of its waves it has taken; what was
                                     held back and why; what is
                                     waiting and going stale; the backlog -- every successor and
                                     parked cycle, ready, waiting or stuck -- and what it cannot
                                     see. Fetch the remote first: a built cycle is read from its
                                     own branch. It starts nothing.
            cycles --here [--for <step>]
                                     Which cycle a skill given no id means: the cycles this
                                     branch carries -- its own on a cycle branch, otherwise
                                     those not yet on the integration branch -- that are ready
                                     for to-plan, spec, plan, build, verify, remediate or pr.
                                     Remediate takes a blocked, an escalated, or a passed cycle
                                     whose verdict has not merged into the integration branch.
                                     Exactly one:
                                     prints its id alone and exits 0. Several, or none: lists
                                     them and exits 1, so the person is asked, never guessed for.
            cycles --queued [<id>] [--onto <branch>]
                                     What a build would take now -- approved, no verify, not
                                     abandoned -- in the order to build it: the cycle the most
                                     successors wait on first, then oldest. And every cycle held
                                     back, with why: a cycle/<id>/... branch on the remote, or an
                                     approval the gate no longer accepts. Deleting the branch
                                     re-queues it. With an id, that cycle alone, and exits 1 with
                                     why when it is not queued. --onto reads a parked cycle's
                                     predecessors as merged once they passed on that branch.
            pr-ready <id>            Say whether a cycle may open a pull request, without opening
                                     one. Exits 1 if not -- and always for a test run, a cycle
                                     a local build judged. For every cycle, 'cycles --pr-ready'.
            pr-ready [--base <branch>]
                                     On a run's branch, wave/<id> or series/<id>, with no cycle
                                     named: whether the run may open its one pull request -- the
                                     run's check, against --base or else the integration branch.
                                     Exits 1 if not.
            up-to-date [--base <branch>]
                                     Say whether what is checked out has taken the latest of the
                                     branch its pull request goes into -- --base, or else the
                                     integration branch -- fetched from origin first. Exits 1
                                     when it is behind, naming how far and how to bring it in:
                                     a merge for a branch of records alone, remediate for built
                                     code, whose verification goes with the merge; and when the
                                     fetch fails, since nothing was compared (D-227). The pr
                                     skill runs it before every pull request.
            draft approval <id>      Write the gate decision beside the ledger, for a person to
                                     rename onto it. Writes no approval.
            draft abandon <id>       Print the record that stops a cycle, for a person to place.
            draft abandon --series <id>
                                     Print the record that stops a whole series, for a person to
                                     place beside its record on series/<id>: every cycle that
                                     exists only in the series reads as abandoned, with the one
                                     reason; one already on the integration branch stays.
            draft harvest <file>     Write drafts of constraints.md, decisions.md, techstack.md and
                                     areas.md from the proposals marked [x] in a harvest proposal
                                     file: each a copy of the file as it stands with only those
                                     lines applied, refused if any rule, decision or stack row
                                     would go missing. An area may be renamed, merged or removed.
            draft techstack          Write the declared stack beside itself, for an edit a person
                                     renames into place: a copy of it, or the framework's default
                                     where there is none yet, with every stack rule listed and on.
                                     The default also lists the five .NET build settings files, one
                                     row each: on where the repository held no code, off where it
                                     did. A row not true here says 'none' rather than being
                                     deleted. On a copy, names what this release ships that the
                                     stack never mentions, and adds none of it. Also reports the
                                     options menu: every concern the shipped profiles know about,
                                     what each declares, every stack rule, and what each build
                                     settings file does and costs. The menu is never renamed into
                                     place.
            draft solution           Write the whole solution.md beside itself, for a person
                                     to rename onto it. Carries every key through as
                                     recorded and the prose through unchanged, so the rename
                                     cannot reclassify the solution or cost anybody what they
                                     wrote. --approval, --coverage-floor and --standard each
                                     change their one key when asked, and say so.
            evidence <id>            Record what a build produced: its base commit, the commit it is
                                     at, the diff between them, a normalised test summary and the
                                     coverage. Verify reads only this. The summary records the
                                     platform the tests ran on. Refuses code outside .sdlc/ that is
                                     not committed; the diff is rebuilt from the two commits and
                                     never committed (D-124). Retires a blocked verify.md, and
                                     refuses while any other verdict stands (D-161) -- unless
                                     --retire-pass, when a person asked for a change to a cycle
                                     that passed (D-185).
            evidence check <id>      List what verify.md cites in backticks that none of the
                                     recorded evidence holds, tests it says passed that did not,
                                     and diff lines it cites where the quote is on another line.
                                     Reports only; always exits 0.
            cycles                   List every cycle this solution holds, newest first: what each
                                     is about, where it stands, and what it is owed.
            status <id>              Show the panel for a stage. Names beside the gate any recorded
                                     decision the cycle departs from, and ends with the next
                                     command and any successor that is ready or stuck.
            findings <id>            What the interrogations said, per artifact, each finding at the
                                     disposition that stands.
            deviations <id>          Where the build bent the approved documents, and the choices
                                     it made that they left open: each entry in deviations.md,
                                     whether it is in force or was changed at the person's request,
                                     and anything wrong with it. Exits 1 while a deviation misquotes
                                     the approved text, takes a claimed file or narrows a criterion.
            report <id>              The report a build ends on and the pull request leads with:
                                     deviations, choices, what was changed at the person's request,
                                     and the verification's concerns, as markdown. Merging the pull
                                     request accepts them (D-181). Exits 1 when a deviation is
                                     unsound.
            report --run             On a run's branch, wave/<id> or series/<id>: the one report
                                     the run ends on and its pull request leads with, never one
                                     per cycle. A section per wave of a series with what it
                                     forecast and what ran; a short entry per cycle the branch
                                     carries -- its outcome, deviations, choices, changes and
                                     concerns, and for a series every intent line marked
                                     (inferred), confirmed by nobody; what stopped, with the
                                     successors and parked cycles it held back; and every rule,
                                     decision and successor named, with its text. Keeps a copy
                                     under .sdlc/reports/. Exits 1 when a deviation is unsound.
            round <id> <artifact>    Append the next round to the artifact's findings ledger from
                                     --from <file>: the readers' findings merged in, stamped with
                                     the time and the hashes of what was judged, and chained to the
                                     round before; suggestions go to the cycle's suggestions ledger,
                                     each concern once under an S_ id. Refuses while anything above
                                     is unsettled, a known finding restated in other words, a new
                                     blocker with no one-line gist, a suggestion whose id or move
                                     does not fit the cycle's, a new blocker citing a rule its
                                     reader was not handed (D-174), and a new finding quoting its
                                     rule in other words (D-177). --changed lists the sections
                                     moved since the last round instead.
            round prompt <id> <artifact> --dir <directory>
                                     Write every reader's prompt for a round into a directory
                                     outside the repository: shared.md, the block the rules reader
                                     and every perspective open with, handed over as a system
                                     prompt, and <reader>.prompt.md, each reader's own part. A
                                     verify round after the cycle's first runs no perspective.
                                     --reader
                                     <name> writes one -- rules, diff on a verify, a perspective,
                                     reconcile once the others have answered, or adjudicate on a
                                     verify. --list names the readers and writes nothing.
            round run <id> <artifact> --dir <directory> [--timeout <minutes>]
                                     Start every reader whose prompt 'round prompt' wrote there and
                                     that has no answer yet -- the rules reader first, alone, then
                                     the rest -- each a fresh process from that directory, with no
                                     tools and no MCP servers, marked as a reader, its answer
                                     written beside its prompt (D-183). The verify adjudicator the
                                     same way. Run it again to start a reader that returned
                                     nothing, or the reconciler once its prompt is written. Exits
                                     1 while a reader returned nothing; refuses with no host to
                                     start a reader with. At most SDLC_READERS run at
                                     once; each start and end goes to run.log in that directory,
                                     and a failed reader's own words to <reader>.err (D-214).
            round collect <id> <artifact> --dir <directory>
                                     Read every reader's answer from that directory and draft
                                     round.json beside them: new ids numbered past the ledgers,
                                     the reconciler's restatements carried under the standing id,
                                     each reader's usage carried for 'round --from' to record.
                                     Lists the open findings no reader raised, whose dispositions
                                     are yours: --answered <ids> and --withdrawn <ids> copy them
                                     in from the ledger word for word, and anything unnamed stays
                                     open. --host names the host the readers ran on.
            round verdict <id> --from <file>
                                     Write verify.md from the adjudicator's answer, byte for byte.
                                     Refuses an answer that is not a verify document, a Not met
                                     that does not say contradicted or unproven, and an Open entry
                                     that bounds no criterion it met (D-222).
            suggestions [<id>]       List the open non-blocking findings and what the builds
                                     noticed, for one cycle or all, each concern once. --all lists
                                     every status -- accepted, declined, answered, withdrawn --
                                     with the cycle that decided it.
            suggestions <id> --renumber
                                     Give every suggestion id the cycle's ledger records twice --
                                     two branches each numbering a new one, and a merge keeping
                                     both -- the next free id, the first keeping its own (D-171).
            decisions                The choices this solution has already settled, so a cycle reads
                                     what was argued rather than arguing it again. CON_27 asks a cycle
                                     departing from one to declare it where it arises. Names
                                     the entries over the word budget, for a harvest to reword.
            decisions show <id>      One decision in full, standing or superseded: what a reader
                                     handed only its headline asks for.
            theme                    The roles this solution's surfaces use and the values that
                                     fill them -- the one place a colour or a typeface lives. With
                                     no theme, a skeleton of roles for a person to fill; never a
                                     value, because a colour is a brand's, not a tool's.
            stack                    What this solution declares it is built from: its defaults,
                                     the stack rules switched on, and each build settings file --
                                     whether the stack takes it and whether it is on disk. Then
                                     what this release ships that the stack never mentions: a row
                                     saying 'none' or false is an answer, no row is never asked.
                                     Names the gap and closes none: a cycle's plan does that.
            settings                 How this solution is set to run: each key in solution.md,
                                     declared or defaulted, and how to change it; what this
                                     machine overrides; what this release fixes, and the decision
                                     that fixes it. Points at constraints, stack and decisions
                                     rather than repeating them. Writes nothing. Exits 1 when
                                     solution.md cannot be read.
            harvest                  What the completed cycles can still give back: each completed
                                     cycle not closed yet, the aspects it still needs answered, and
                                     the next step. A cycle is completed once its pull request
                                     merged after a passing verify, or a person abandoned it; one
                                     still in flight is read by nothing here. An abandoned cycle
                                     none of which merged is brought into the working tree from
                                     its own branch, untracked, and read like the rest.
            harvest <aspect> [--cycles <id>,<id>]
                                     One aspect -- constraints, decisions, suggestions, stack or
                                     areas -- for the completed cycles that have not answered it,
                                     ending with the proposal file a person marks for 'draft
                                     harvest'. Proposes; writes nothing that binds. --cycles reads
                                     those cycles alone and leaves the rest for a later sitting;
                                     the rule counts stay the whole completed record's. So:
                                     harvest constraints, harvest decisions, harvest suggestions,
                                     harvest stack, harvest areas.
            harvest record <aspect> <file>
                                     Once the aspect's draft is renamed into place: record in
                                     .sdlc/harvested.json that the cycles the file's '## Cycles'
                                     names have answered it, with the concerns under '## Watch' and
                                     '## Ignored' tallied, the suggestions under '## Declined' and
                                     '## Covered' kept, a covered line's 'Concern:' taken out of
                                     both tallies, and each note under '## For the framework' kept
                                     in .sdlc/framework-harvest.json. Closes nothing. Refuses while
                                     the draft is still beside its file, when a note names no
                                     surface of the framework or no Kind, and when a covered line
                                     names no rule in force, standing decision, successor or file
                                     here -- every such line at once, and nothing recorded.
            harvest framework [--out <file>]
                                     What of the harvests may be handed to the framework: every
                                     note for the framework without its evidence, and each closed
                                     cycle's release, rounds, verdicts, what each reader raised and
                                     what it cost, without its id, files or commits. --out writes it
                                     as JSON. Sends nothing.
            harvest close            Close every completed cycle whose five aspects have all been
                                     answered: record what later harvests need, and on a new
                                     harvest/<date> branch commit the removal of their folders with
                                     the ledger and the records a person placed, and a series'
                                     folder with the last cycle its record lists. Pushes nothing.
                                     Refuses, naming what each cycle still needs, while nothing can
                                     close; while a draft is still beside its file; and anywhere
                                     but the integration branch.
            harvest read --dir <directory> [--aspect <aspect>] [--cycles <ids>]
                                     Write one prompt per completed cycle and document with findings
                                     in the aspect's sitting, constraints unless given, each that
                                     document's findings and the question that groups them, and
                                     start one fresh reader for each, its answer written beside its
                                     prompt (D-183). Run it again after a reader failed: only the
                                     readers with no answer yet are started. run.log in that
                                     directory says how each one went (D-214).
            harvest review <aspect> --dir <directory> [--proposals <file>]
                                     Write and start the two readers that review one aspect's
                                     sitting: one handed the marked proposal file, the aspect's
                                     draft and solution.md; one handed the aspect's report and the
                                     proposal file. The newest of each in .sdlc/reports unless
                                     --proposals names the file.
            harvest summary <proposal file> [--all]
                                     What one proposal file asks of a person, in a few lines: each
                                     proposal numbered, with its mark; the Declined, Covered and Ignored
                                     answers counted by the '### <theme>' each stands under, with
                                     what each Covered theme relies on; and every rule, decision
                                     and successor:<slug> the file names, with what it says or
                                     'not found'. Past eight themes to an answer it shows the
                                     largest and counts the rest on one line; --all shows every
                                     one (D-225). Writes nothing.
            harvest --history        The harvest ledger: every closed cycle, every sitting with its
                                     aspect and what was accepted, declined and covered, the
                                     concerns watched below the bar of three cycles, the concerns
                                     ignored with the cycles each was ignored in, and every rule,
                                     decision and successor the answers name, with what it says.
            doctor                   Check this installation and this repository: the rules, git,
                                     how many decisions every reader is handed, any command a
                                     file only a person writes names that this release retired --
                                     its line and what to write instead (D-224) -- the build
                                     tools solution.md grants and what this machine adds,
                                     adoption, which release wrote adoption's files against this
                                     binary, line endings, every host's hook config, and the
                                     pipeline that is the guarantee, and asks the platform
                                     through az or gh whether branch policy requires it.
                                     Reports and never repairs. Exits 1 if anything is wrong, a
                                     policy that does not require the check included. What it
                                     cannot see -- whether a host loaded the skills, or the
                                     policy when the CLI is not signed in -- is marked
                                     'elsewhere' and names who to ask. Before the first
                                     cycle it ends with what a person still has to place, and the
                                     one command that is next.
            hook --host <name>       Judge a tool call, or a turn that is ending, or say as a session
                                     starts that its skills are another release. Reads the host's
                                     payload on stdin and writes its decision on stdout.
                                     Hosts: claude, copilot, antigravity.
            version                  Which version of the gate this is, and which versions it
                                     expects beside it. Inside a solution that pins another
                                     release, every command -- this one too -- is answered by
                                     the pinned release. With SDLC_DEV_BUILD set, by that build,
                                     which calls itself <release>-local.
            claude [args]            Start Claude Code with the skills this release carries, which
                                     in a solution that pins a release are that release's. Every
                                     argument after 'claude' is Claude Code's, passed unchanged.
            help                    This text. So does --help after any command.

        Common options
            --solution <path>        The solution to work in. Defaults to the working directory.

        Environment
            SDLC_DEV_BUILD           A directory holding a build of sdlc nobody published. Every
                                     command is handed to it instead of the pinned release, it
                                     calls itself <release>-local, and no cycle it judged opens a
                                     pull request. For testing a change to the framework.
            SDLC_READERS             The most readers a round or a harvest runs at once on this
                                     machine. Defaults to 8.
            SDLC_TRACE               Set, and every reader writes its host's debug log beside its
                                     prompt as <reader>.debug.log: for finding out why a reader
                                     stopped. Large; unset it once you know.

        Options for draft techstack
            --empty                  Write the draft with nothing in it. Renamed into place, it
                                     declares that nothing is pinned: no default for a plan to depart
                                     from, no stack rule in force, every plan choosing freely.

        Options for draft solution
            --approval <setting>     Change whether a cycle waits for a person's approval before its
                                     build: required, or none.
            --coverage-floor <n>     Change the whole-codebase coverage floor: a whole percentage
                                     from 0 to 100, such as 80%.
            --standard <name>        Change which conventions new work follows: profile, or existing.
                                     Like the two above, moved only when asked. profile makes
                                     the framework's patterns the default a plan departs from;
                                     existing makes it the surrounding code. Neither says anything
                                     about the code already there, and neither writes a file -- the
                                     .NET build settings are rows in the declared stack.

        Options for init
            --platform <name>        Where the code lives: github, azure-devops, or local for a
                                     repository with no remote yet. Default: github.

                                     local writes no pipeline, so no pull-request check governs a
                                     merge and nothing mechanical decides what reaches the default
                                     branch. The choice is recorded in solution.md so doctor
                                     reports it as a choice rather than a broken install. Re-run
                                     init with a platform once there is a remote; the pr skill
                                     walks through creating one.

                                     On a repository already governed, re-running writes the
                                     pipeline and prints the solution.md keys for a person to
                                     place, because that file is protected. Until they are placed
                                     the record still says the old platform, and doctor and the pr
                                     skill both read the record.

                                     Omitting the option is not the same as passing github: on a
                                     governed repository it means keep what is recorded, so a
                                     re-run to pick up a new template never proposes moving a
                                     local solution onto a platform nobody asked for.

            --integration-branch <name>
                                     Where approved plans wait and built cycles land. Default:
                                     development. Drafted into solution.md, and created from
                                     adoption's commit when it does not exist yet. Refused when
                                     solution.md already records a different one: only a person
                                     changes that file.

            Any other option is refused before anything is written, rather than
            ignored.

        Options for hook
            --event <name>           Which moment: pre-tool-use, turn-end or session-start.
                                     Defaults to pre-tool-use. Each host's own name for a moment is
                                     accepted too, so a config copied from its documentation works.
                                     A host with no turn-end event is refused by name rather than
                                     given a check that cannot run.
            --plugin <path>          With session-start: the plugin's directory, whose release is
                                     compared with this binary's. Never refuses.
            --source plugin          Says the plugin registered this hook rather than the solution's
                                     own settings. Where adoption's configuration runs the same
                                     check, the plugin's copy answers with nothing, so each check
                                     speaks once (D-172).

        Options for constraints
            --for <artifact>         Narrow to one artifact: intent, spec, plan, diff, verify.
            --brief                  Ids and statements only, without the clauses.
            --cycle <id>             With --for: this solution's own rules outside the areas that
                                     stage of the cycle touches are shown by their headline. From
                                     the plan on; the intent and spec get every rule in full.
                                     'constraints show <id>' prints one rule in full.

        Options for evidence
            --tests <path>           Where the run's results are: one results file, or the directory
                                     holding every one it wrote. Point it at the directory -- each
                                     test project writes its own, and a summary built from one of
                                     them is a verification reading part of the suite.
            --build-log <path>       A build log to keep alongside.
            --coverage <path>        The run's cobertura report, or the directory holding every one
                                     it wrote. Measures the changed lines and the whole codebase,
                                     against the baseline at the base commit and the solution's
                                     coverage_floor, and carries the rate forward when it holds.


        Options for cycles
            --stage <artifact>       Only cycles whose furthest document is this one.
            --approved               Only cycles a person has approved.
            --verified               Only cycles whose verification passed.
            --pr-ready               Every cycle, saying which may open one and why not.
            --claims                 The claim graph: which cycles' pull requests are likely to
                                     conflict over a file, and a merge order. It advises; every
                                     cycle builds independently (D-86).

        Newest first, always. The order a person scans is the order the work happened in, and a
        second order would be a second way to read one answer.

        Options for decisions
            --brief                  Ids and statements only, without the clauses.
            --all                    Include the reversed entries, which stay on the page so a cycle
                                     that cited one is still readable. Without it, what stands.
            --for <stage> --cycle <id>
                                     Every decision's headline, and in full only the ones with no
                                     area or in an area that stage touches: none for the intent and
                                     spec, the plan's declared files from the plan, the change's
                                     files on a verify. Nothing narrows without an areas.md.
            --area <name>            Only the decisions carrying one area.

        Options for findings
            --stage <artifact>       One document: intent, spec, plan or verify. Defaults to all four.
            --round <n>              One round. Defaults to every round. A finding is still shown at
                                     the disposition the latest round gave it, so asking about round
                                     one never reports an answered blocker as open.
            --brief                  One line per finding, without the statement or the remedy.
            --blocking               Only the open blocking findings: what stops the cycle now.
            --finding <id>           One finding, such as F_13 or security.F_04. With --stage, one
                                     artifact's; without it, that id in every artifact that has one.

        Options for status
            --stage <artifact>       Which panel: intent, spec, plan or verify. Defaults to
                                     whichever artifact the cycle is waiting on, or the
                                     furthest one written once all three are clear.
            --brief                  Four lines: the cycle, its stage, the blocker and suggestion
                                     counts, the gate, what the artifact says, and the next
                                     command. The same next command as the full panel.

        Options for draft approval
            --by <name>              Who is deciding. Defaults to git's configured user name.
            --changes-requested      Draft a send-back rather than an approval.
            --deny                   Draft a refusal.
            --reopen                 Draft a withdrawal of a standing approval, which returns the
                                     cycle to unapproved so the documents can be rewritten. Once
                                     the plan is on the integration branch, refused on the cycle's
                                     build branch: reopen on its plan branch instead (D-123).

        A refusal is drafted on the same terms as an approval, and leaves the reason line empty for
        the person to write. The gate rejects a refusal that says nothing about why.

        Deviations are not answered here: the pull request leads with them and merging it accepts
        them (D-181). A reopen takes in every deviation the build recorded, so once the amended plan
        is approved they are history.

        The draft is a complete file named for its decision -- approval.approved.draft.md and so on
        -- written beside the ledger and never onto it. Renaming it is what records the decision,
        and no command does that: every agent write to the ledger is denied, and so is every agent
        command that would move anything onto it. A draft nobody renamed records nothing.

        Where a decision already stands, the draft reproduces it above the new entry, so the rename
        replaces the ledger without losing what it held.

        Draft and harvest, split by who made the decision
            'draft' is for a decision you have already taken: it hands back a finished file and the
            rename or the paste that places it. 'harvest' is for one you have not: it reads what
            the completed cycles settled, one aspect at a time, and argues. A tool may propose a
            rule when it brings the evidence, and may not shape a rule somebody just typed -- which
            is why there is no way to pass wording in.

            'suggestions' is neither. It lists what a reader already raised and nobody acted on,
            and forms no opinion of its own.

        Three records, and what each stops
            'constraints' stops a cycle doing something. 'decisions' stops it re-deciding
            something. 'theme' stops it inventing a colour. All three are rendered on demand and
            never copied into an artifact, because a copy is a second place the truth lives.

            'stack' is read beside them and is not a fourth: it prints the declared stack, which
            CON_15 already judges a plan against, and adds the one comparison a file listing can
            decide -- which build settings the stack takes against which are on disk.

            A plan may depart from any of the three. Departing from a rule is impossible, from a
            recorded decision it is legal but CON_27 asks it to be declared where it arises, and
            from the theme nothing in governance objects at all -- that one is a linter's job,
            because it is mechanical. Silence is what the rules catch, never the departure.

        Reports
            'suggestions', 'harvest <aspect>' and 'report --run' print their answer and keep a copy
            under .sdlc/reports/, because a person works through one of these rather than reading it
            once. Nothing reads one back, ever: the directory ignores itself, and a report found
            later is already out of date if a cycle has run since. Re-run the command rather than
            trusting one.

        The stages
            Writing an intent, a spec or a plan, judging one against the rules, implementing,
            verifying and opening the pull request are skills rather than commands: they need
            language, so your agent runs them and this binary checks what they produced. Typing one
            here says so, and names the invocation. 'build' is the exception: 'sdlc build' starts the
            build's own process, which runs those skills. 'sdlc help' lists what the binary does on
            its own.

        Exit codes
            0  the command did what was asked
            1  a rule refused it
            2  the command line could not be understood
            3  the gate itself failed

        """;
}
