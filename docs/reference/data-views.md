# Data views

**Every piece of data the framework keeps, one line each**: what it is, where it lives, the command that shows
it, and who writes it. Read the command's output rather than the file where there is one: the command is what a
stage reads, and it resolves what the file only states — tiers, areas, status worked out from the record.

**Who writes it** is one of three: *a person* (one of the seven files only a person writes, placed from a draft
or by hand — the hook denies every agent write); *the binary* (a command writes it, and the hook denies an agent
writing it directly); or *a stage* (the skill that runs that stage writes it as its document).

| Data | Lives in | See it with | Written by |
|---|---|---|---|
| **The solution's records** | | | |
| [what the solution is, and how it runs](../README.md) | `.sdlc/solution.md` | `sdlc settings` | a person |
| [what it is built from, and which stack rules bind it](../guides/declaring-the-stack.md) | `.sdlc/techstack.md` | `sdlc stack` | a person |
| [the rules in force, every tier](../README.md) | `CONSTRAINTS.md` in the binary, the stack profile, `.sdlc/constraints.md` | `sdlc constraints`; one rule: `sdlc constraints show <id>` | the framework; the solution's own by a person |
| [the decisions settled](../README.md) | `.sdlc/decisions.md` | `sdlc decisions`; one: `sdlc decisions show <id>`; one area's: `sdlc decisions --area <name>` | a person |
| [what a stage reads of them](../README.md) | worked out, never stored | `sdlc decisions --for <stage> --cycle <id>`, `sdlc constraints --for <stage> --cycle <id>` | — |
| [the parts of the code, and what each covers and carries](../README.md) | `.sdlc/areas.md` | `sdlc areas` | a person |
| [the theme](../README.md) | `.sdlc/theme.json` | `sdlc theme` | a cycle that declares it |
| [the perspectives a cycle gets](../mechanisms/perspectives.md) | worked out from the intent and the plan's files | `sdlc perspectives <id>`; one: `sdlc perspective show <name> --for <stage>` | — |
| [the guidance a plan is handed](../mechanisms/guidance.md) | the framework's in the binary; the solution's own under `.sdlc/guidance/` | `sdlc guidance`; one: `sdlc guidance show <name>`; a cycle's: `sdlc guidance <id>` | the framework; the solution's own by a cycle that declares it, or a person |
| [the coverage baseline](../guides/handling-refusals.md) | `.sdlc/coverage.json` | `sdlc evidence <id> --coverage <path>` reports against it, and against `coverage_floor` (`sdlc settings`) | the binary; a person may re-measure it |
| **One cycle** | | | |
| [the intent, spec, plan and verify](../guides/running-a-cycle.md) | `.sdlc/cycles/<id>/` | `sdlc status <id>` | each stage |
| [the approvals](../mechanisms/protected-files.md) | `.sdlc/cycles/<id>/approval.md` | `sdlc status <id>`, `sdlc gate <id>` | a person |
| [why a cycle stopped](../mechanisms/protected-files.md) | `.sdlc/cycles/<id>/abandoned.md` | `sdlc cycles` | a person |
| [what each round found](../guides/handling-blockers.md) | `.sdlc/cycles/<id>/findings/<artifact>.json` | `sdlc findings <id> --stage <artifact>` | the binary, through `sdlc round` |
| [its suggestions, and what became of each, and what its readers raised again of concerns a harvest already answered](../guides/running-a-cycle.md) | `.sdlc/cycles/<id>/findings/suggestions.json` | `sdlc suggestions <id>`; every status: `--all` | the binary, through `sdlc round` |
| [what its readers cost](../../tools/README.md) | `.sdlc/cycles/<id>/findings/usage.json` | `sdlc status <id>` | the binary |
| [the build's evidence](../guides/running-a-cycle.md) | `.sdlc/cycles/<id>/evidence/` | `sdlc evidence check <id>` | the binary, through `sdlc evidence` |
| [where the build bent the approved documents, and what it chose where they were silent](../guides/handling-blockers.md) | `.sdlc/cycles/<id>/deviations.md` — each a deviation or a `choice`, with any change a person asked for recorded on it | `sdlc deviations <id>` | the build and remediate stages |
| [the report a build hands back](../guides/running-a-cycle.md) | worked out from `deviations.md` and the cycle's verify rounds; never a file of its own | `sdlc report <id>` | nobody: the binary renders it |
| [a plan parked behind another's code](../guides/running-a-cycle.md) | `.sdlc/cycles/<id>/parked.md` | `sdlc backlog` | the binary, through `sdlc park` |
| [whether it holds, end to end](../guides/handling-refusals.md) | worked out from all of the above | `sdlc verify-chain <id>` | — |
| **Across cycles** | | | |
| [every cycle and where each stands](../guides/running-a-cycle.md) | `.sdlc/cycles/` | `sdlc cycles` | — |
| [which pull requests will likely conflict, and the order to merge them](../guides/running-the-factory.md) | worked out from the plans' files | `sdlc cycles --claims` | — |
| [what is ready to merge and what needs a person](../guides/setting-up-the-factory.md) | worked out from the cycles and the remote | `sdlc sitrep` | — |
| [work waiting on other work](../guides/running-a-cycle.md) | `.sdlc/successors/<slug>.md` — a blocker a wave found says `blocks: <cycle>` instead of `succeeds:`, and waits on nothing — and the parked cycles | `sdlc backlog`, `sdlc successors` | the intent stage, `sdlc draft harvest`, or `sdlc wave defer` for a blocker a wave found |
| [the open suggestions, every cycle](../guides/running-a-cycle.md) | each cycle's `suggestions.json` | `sdlc suggestions` | the binary |
| [what the completed cycles can still give back](../../skills/README.md#harvest) | read from every completed cycle and the ledger | `sdlc harvest`, `sdlc harvest <aspect>` | — |
| **A series** | | | |
| [a series: the approval setting it started under, its list, the cycle buffer it hands each wave, its waves in order — each wave's id and what it carried, copied from the wave's record once it merged — and why it stopped](commands.md) | `.sdlc/series/<id>/series.json`, committed on `series/<id>` | `sdlc series status [<id>]` | the binary, through `sdlc series start`, which freezes its list, and `sdlc series run`; `sdlc harvest close` deletes the folder with the last cycle it lists |
| [a wave, alone or in a series: its kind — given, blockers or work — its items, its cycle buffer, each cycle it took out with why and its branch, the items it released, the blockers it found with the cycle each blocks, the items it could not plan, the warnings and errors it met, and when it closed](commands.md) | `.sdlc/waves/<id>/wave.json`, committed on `wave/<id>` | `sdlc wave status [<id>]` | the binary, through `sdlc wave run`, which records each blocker `sdlc wave defer` wrote |
| [a run's log: one line per event of a wave or a series — a wave started, a round written, a cycle merged, a usage limit waited out — each with its time and level, every warning and error marked; for a person, read back by nothing](commands.md) | `.sdlc/logs/<wave or series>-<id>.log` in the main checkout, ignored by git; the factory keeps it as the run's `sdlc-logs` artifact | open it, or follow it while the run goes; `sdlc series status` and `sdlc wave status` show the warnings and errors from the records | the binary, through `sdlc wave run` and `sdlc series run` |
| [a run's merge evidence: the commit its last merge made and the summary of the whole suite run on it, which the run's pull-request check reads; never the runner's results files (D-243)](commands.md) | `.sdlc/series/<id>/merge/` or `.sdlc/waves/<id>/merge/`, committed on the run's branch | `sdlc verify-chain` on the run's branch | the binary, after each merge into the run, through `sdlc wave run`, and `sdlc series run` when it merges a wave |
| [why a series stopped, which stops every cycle that exists only in the series](../mechanisms/protected-files.md) | `.sdlc/series/<id>/abandoned.md` | `sdlc series status <id>` | a person, from `sdlc draft abandon --series <id>` |
| [the report a wave or a series hands back](commands.md) | worked out from each cycle the run's branch carries and the series' record; never a file of its own | `sdlc report --run` | nobody: the binary renders it |
| **Harvest** | | | |
| [the aspects each completed cycle has answered, the closed cycles, each sitting with what it declined and covered, what is watched and what was ignored, each concern with its reason, and each time a closed cycle's reader raised an answered concern again](../../skills/README.md#harvest) | `.sdlc/harvested.json` | `sdlc harvest --history` | the binary, through `sdlc harvest record` and `sdlc harvest close` |
| [the notes for the framework every sitting wrote, with the evidence that stays here](../guides/harvesting-the-cycles.md) | `.sdlc/framework-harvest.json` | `sdlc harvest framework`, which prints them without their evidence | the binary, through `sdlc harvest record` |
| [a closed cycle's contents, once its folder is gone](../../skills/README.md#harvest) | git, at the merge commit the ledger names | `git show <merge>:.sdlc/cycles/<id>/<file>` | — |
| [a report a command kept](../guides/running-a-cycle.md) | `.sdlc/reports/` — ignored by git, read back by nothing | the file itself | the binary |

**Not here:** what a whole session cost, which is a host's transcript rather than a solution's file —
`tools/Sdlc.UsageReport`, in [`../../tools/README.md`](../../tools/README.md).

## See also

- [Commands](commands.md) — every command, and what a cycle leaves on disk
- [Protected files](../mechanisms/protected-files.md) — why seven of these are a person's
- [The components](../README.md) — every concept the framework names, defined once
