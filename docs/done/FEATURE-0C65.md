# FEATURE-0C65 — Release preparation & NuGet publish runbook (v1.0.0 ×3) (DONE)

**Branch:** `feature/feature-0c65-release-prep` · **Plan:** `docs/plan/FEATURE-0C65.md` · Single-phase

## Summary

Brought all three `Enigma.Logging` packages to a publishable **1.0.0** and produced the release
collateral, per the `dotnet-release` skill's in-repo-edits-only boundary. There is **no product code
in this dev** — it is packaging metadata, release notes, README finalization, and a runbook.

What was added:

- `<PackageReleaseNotes>` in each of the three library csprojs (SPEC §11 explicitly deferred this
  element to this item), each ending `See RELEASENOTES.md for the full details.`
- `RELEASENOTES.md` filled out — the three `<!-- filled in FEATURE-0C65 -->` placeholders replaced by
  one `## Enigma.Logging.<pkg> v1.0.0 Release Notes` section each, carrying the public surface, the
  supersede-old-package note, and the SPEC §7 MEL-floor Compatibility note.
- "What's new in 1.0" callouts in all four READMEs, plus a *Related packages* cross-link block in each
  of the three packed READMEs, a License badge and a *Supported frameworks* line on the root README,
  and root links to `RELEASENOTES.md` / `docs/RELEASE.md`.
- `docs/RELEASE.md` — the `dotnet-release` runbook template, generalized from one package to the
  three that ship together under a single tag.

What was **confirmed rather than changed**: every SPEC §11 metadata element already present in the
three csprojs (`OutputType`, TFMs, `Version` 1.0.0, ids/titles/descriptions/tags, packed
README + LICENSE, `GenerateDocumentationFile`, symbols/`snupkg`, repository URLs,
`GeneratePackageOnBuild` absent). No TFM normalization fired — the libraries are already
`netstandard2.0;net8.0;net10.0`, which matches the `net8.0`+`net10.0` LTS policy with `netstandard`
preserved. No dependency refresh: the pins are at their SPEC-verified release targets.

## Files/modules touched

**Created**

| File | Purpose |
|---|---|
| `docs/RELEASE.md` | Release runbook, filled for the three packages (bare `X.Y.Z` tag, `main`, Abstractions pushed first) |
| `docs/done/FEATURE-0C65.md` | This completion record |

**Modified**

| File | Change |
|---|---|
| `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj` | `+ <PackageReleaseNotes>` |
| `src/Enigma.Logging.NLog/Enigma.Logging.NLog.csproj` | `+ <PackageReleaseNotes>` |
| `src/Enigma.Logging.Serilog/Enigma.Logging.Serilog.csproj` | `+ <PackageReleaseNotes>` |
| `RELEASENOTES.md` | three placeholder sections → full 1.0.0 notes per package |
| `README.md` (root) | License badge, what's-new callout, *Supported frameworks*, release-notes + runbook links |
| `src/Enigma.Logging.Abstractions/README.md` | what's-new callout, *Related packages* cross-links |
| `src/Enigma.Logging.NLog/README.md` | what's-new callout, *Related packages* cross-links |
| `src/Enigma.Logging.Serilog/README.md` | what's-new callout, *Related packages* cross-links |
| `CLAUDE.md` | doc-freshness sweep — `docs/RELEASE.md` pointer (see *Deviations*) |
| `docs/roadmap.md` | FEATURE-0C65 → `DONE` |
| `docs/plan/FEATURE-0C65.md` | header → `DONE` + branch/completion record; acceptance checkboxes ticked |

**Not touched** (out of scope, as planned): product source, tests, `Directory.Packages.props`,
`Directory.Build.props`, `global.json`, `LICENSE.md`, `Enigma.Logging.slnx`, and the
`docs/reference/` snapshots.

## Deviations & follow-ups

- **D4's de-branding sweep was already complete — nothing to sweep.** The plan (written before the
  adapters were built) anticipated the per-package READMEs still carrying snapshot residue:
  `NLogLoggerBuilder`/`SerilogLoggerBuilder` type names, stale TFM lines
  (`netstandard2.1`/`net472`/`net9.0`), a "Migrating from 1.x to 2.0" section, and pre-SPEC-§8 DI
  guidance (`AddNLog`/`AddSerilog`). FEATURE-5C7B/4AF5/3C3D wrote those READMEs fresh, so none of it
  was present. Verified by inspection; D4 reduced to the callouts, cross-links, and root badge.
- **Supported-TFMs line kept in the repo's existing format.** The plan's D4c prescribed the literal
  line ``Supported target frameworks: `netstandard2.0`, `net8.0`, `net10.0`.`` The per-package READMEs
  already carry a `## Supported frameworks` section reading ``` `netstandard2.0` · `net8.0` ·
  `net10.0` ```. The content is identical and SPEC-correct, so the existing house format was kept
  rather than reworded; the root README gained a matching section.
- **Packed-README link forms applied as specified (D4d).** `LICENSE.md` stays relative (it is packed
  alongside the README); `RELEASENOTES.md`, the root README, and sibling readmes use absolute
  `https://github.com/josueclement/Enigma.Logging/…` URLs so they resolve on nuget.org. This is
  correctness-by-eye, not something the build can catch — worth a re-check after the first publish.
- **`CLAUDE.md` edited via the doc-freshness sweep, though the plan listed it out of scope.** The plan
  excluded it as "owned by FEATURE-5A79"; the `dev-workflow` sweep surfaced it as stale (its closing
  pointer line named `SPEC.md` and `roadmap.md` but not the new `docs/RELEASE.md`, and its `Pack`
  command gave no hint that a real release follows a runbook) and the user accepted the edit. Two
  lines changed; it rides in this dev's commit per the sweep rule.
- **`./artifacts/` left in place** after the verification pack. It is git-ignored scratch (`.gitignore`
  line 66) and is not committed; delete it freely. The publish pack the user runs from the runbook
  regenerates it.
- **Line endings:** all touched files are LF-only — no CRLF churn observed, no recommendation needed.
- **Follow-up (not this dev):** the repo has no git tags yet, so the bare `X.Y.Z` convention is
  established by the first `1.0.0` tag. Once published, re-verify each README's NuGet badge resolves
  and that the adapters' package pages show no direct `Microsoft.Extensions.Logging` dependency.

## Build/test evidence

There is no new product code in this dev; DoD 1–2 are met by a Release-config build, test run, and
pack + package inspection, as the plan states.

**1. Zero-warning Release build** — `dotnet build Enigma.Logging.slnx -c Release`:

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

All nine library outputs (3 packages × 3 TFMs) plus both test assemblies built. Zero NU16xx, which
confirms no direct `Microsoft.Extensions.Logging` pin leaked into a library (SPEC §3.3/§7) —
`TreatWarningsAsErrors` is the gate.

**2. Green test suite** — `dotnet test --solution Enigma.Logging.slnx -c Release`:

```
total: 103   failed: 0   succeeded: 103   skipped: 0
```

No tests were added by this item (it is docs/packaging work).

**3. Pack — 3 nupkg + 3 snupkg**, `dotnet pack <each library> -c Release -o ./artifacts`:

```
Enigma.Logging.Abstractions.1.0.0.nupkg / .snupkg
Enigma.Logging.NLog.1.0.0.nupkg         / .snupkg
Enigma.Logging.Serilog.1.0.0.nupkg      / .snupkg
```

**4. Package inspection** (extracted each `.nupkg`; read each `.nuspec`):

- **Identity/metadata:** correct `id`, `version=1.0.0`, `title`, `description`, `tags`,
  `projectUrl`/`repository`, and a non-empty `<releaseNotes>` matching that csproj's
  `<PackageReleaseNotes>` — all three.
- **Embedded files:** `README.md` and `LICENSE.md` at the package root of all three, with
  `<readme>README.md</readme>` and `<license type="file">LICENSE.md</license>` declared.
- **Contents:** `lib/{netstandard2.0,net8.0,net10.0}/` carries both the `.dll` and the `.xml` doc file
  for each package; each `.snupkg` carries the three matching `.pdb`s.
- **Declared dependencies:** Abstractions → `Microsoft.Extensions.Logging.Abstractions 8.0.0` on all
  three TFMs. NLog → `Enigma.Logging.Abstractions 1.0.0` + NLog 6.1.4 / NLog.Extensions.Logging 6.1.4
  / NLog.Database 6.0.3. Serilog → `Enigma.Logging.Abstractions 1.0.0` + Serilog 4.4.0 /
  Serilog.Extensions.Logging 9.0.2 / Serilog.Settings.Configuration 9.0.0 / Sinks.Console 6.1.1 /
  Sinks.File 7.0.0 / Sinks.Debug 3.0.0. **No direct MEL pin in either adapter**, as intended.

**5. Effective MEL floors verified** — `dotnet list package --include-transitive --framework <tfm>`,
confirming the Compatibility claims written into `RELEASENOTES.md` are measured, not assumed:

| Adapter | `netstandard2.0` | `net8.0` | `net10.0` |
|---|---|---|---|
| `Enigma.Logging.NLog` | MEL **8.0.0** | MEL **8.0.0** | MEL **10.0.0** |
| `Enigma.Logging.Serilog` | MEL **9.0.0** | MEL **9.0.0** | MEL **9.0.0** |

Both match SPEC §7 exactly — NLog tracks its per-TFM floor transitively from
`NLog.Extensions.Logging`; Serilog is uniformly MEL-9, the deliberate deviation documented in the
release notes.

**6. Runbook printed, not run.** The pack/tag/push sequence was printed to the console with the
explicit "the skill prints these; the user runs them" statement. Nothing outward-facing was executed:
no `git tag`, no publish pack, no `dotnet nuget push`, no merge to `main`. No API key was stored or
echoed. The `./artifacts/` pack above is local verification only.
