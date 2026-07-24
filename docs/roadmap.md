# Enigma.Logging — Roadmap

Single persistent registry of every tracked work item. Summary only — full details live in the
linked plan files (`docs/plan/<ID>.md`); completion records in `docs/done/<ID>.md`. The shared
build specification every plan references is `docs/reference/SPEC.md`.

Status vocabulary: `TODO`, `IN PROGRESS`, `DONE`, `ABANDONED`.
Row order is the intended build order — `/build` surfaces the topmost `TODO` first.

| ID           | Title                                                          | Status | Plan                        |
|--------------|----------------------------------------------------------------|--------|-----------------------------|
| FEATURE-5A79 | Solution scaffolding & shared config (git init, slnx, props, resources, root docs) | DONE | docs/plan/FEATURE-5A79.md |
| FEATURE-5C7B | Enigma.Logging.Abstractions (ILoggerHandle / IFlushableLoggerHandle) | TODO | docs/plan/FEATURE-5C7B.md |
| FEATURE-4AF5 | Enigma.Logging.NLog + Enigma.Logging.NLog.UnitTests             | TODO   | docs/plan/FEATURE-4AF5.md   |
| FEATURE-3C3D | Enigma.Logging.Serilog + Enigma.Logging.Serilog.UnitTests       | TODO   | docs/plan/FEATURE-3C3D.md   |
| FEATURE-0C65 | Release preparation & NuGet publish runbook (v1.0.0 ×3)         | TODO   | docs/plan/FEATURE-0C65.md   |

## Sequencing & dependencies

1. **FEATURE-5A79** first — creates the repo, solution, shared build config, and root docs that
   everything else builds on.
2. **FEATURE-5C7B** next — the `ILoggerHandle` contract both adapters implement and depend on.
3. **FEATURE-4AF5** and **FEATURE-3C3D** — the two adapters; independent of each other, each
   depends only on 5A79 + 5C7B. May be built in either order (4AF5 first by row order).
4. **FEATURE-0C65** last — finalizes versions/notes/badges and prints the pack/tag/push runbook,
   once all three packages exist and build green.

All items are single-phase FEATUREs. Branches are cut from `HEAD` at `/build` time as
`feature/<id-lowercased>-<slug>` (see each plan's header).
