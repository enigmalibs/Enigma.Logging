# FEATURE-5A79 — Solution scaffolding & shared config (completion)

**Status:** DONE · Single-phase · Branch: `main` (bootstrap — see note) · Built 2026-07-24

## Summary

Stood up the empty, buildable `Enigma.Logging` repository skeleton: initialized the git repo on
`main`, created the project-less solution file and the shared build configuration (SDK pin, MSBuild
defaults, Central Package Management), copied in the text-hygiene config byte-identically, and wrote
the root-level documentation (README landing page, LICENSE, RELEASENOTES skeleton, CLAUDE.md). No
product code was written — the deliverable is a solution that builds clean with **zero projects**
plus a set of well-formed config/doc files every later feature builds on.

## Files/modules touched

**Created (repo root unless noted):**
- `.git/` — via `git init -b main` (repo + `main` branch creation).
- `global.json` — SDK `10.0.100` / `rollForward: latestFeature` / MTP test runner (SPEC §3.1, verbatim).
- `Directory.Build.props` — shared metadata, `LangVersion 14`, `Nullable enable`,
  `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` (SPEC §3.2, verbatim).
- `Directory.Packages.props` — CPM on, the exact pinned `PackageVersion` set (SPEC §3.3, verbatim).
  **No** central pins for `Microsoft.Extensions.Logging`,
  `Microsoft.Extensions.DependencyInjection.Abstractions`, or
  `Microsoft.Extensions.Configuration.Abstractions` (transitive-floor strategy, SPEC §3.3/§7).
- `Enigma.Logging.slnx` — **initial project-less form**: `/src/` and `/tests/` folders, zero
  `<Project>` entries.
- `.gitignore`, `.gitattributes`, `.editorconfig` — copied **byte-identical** from
  `docs/reference/config/{gitignore,gitattributes,editorconfig}` (verified with `cmp`, exit 0).
- `README.md` — root landing page: intro, the three packages (one line + NuGet + MIT badges each),
  when-to-use guidance, links to the forthcoming per-package READMEs, license link (SPEC §11).
- `LICENSE.md` — exact MIT text (SPEC §12, verbatim).
- `RELEASENOTES.md` — skeleton: one `## Enigma.Logging.<pkg> v1.0.0 Release Notes` section per
  package (Abstractions, NLog, Serilog), bodies placeholdered (SPEC §11).
- `CLAUDE.md` — build/test/pack commands, Builder/Handle architecture overview, three-package map (SPEC §11).
- `src/`, `tests/` — empty directories (git does not track them until a later feature adds a project).
- `docs/done/FEATURE-5A79.md` — this completion doc.

**Modified:**
- `docs/roadmap.md` — FEATURE-5A79 row `TODO` → `DONE`.
- `docs/plan/FEATURE-5A79.md` — status header `TODO` → `DONE`.

**Carried in by the bootstrap (pre-existing, committed by `git init`):** the `docs/` tree (SPEC,
reference snapshots, plans) and the user's root `todo.txt` brief.

## Deviations & follow-ups

- **git-init-as-first-action (bootstrap exception, on record).** There was no repo to branch from;
  `git init -b main` both created the repository and satisfied the dev-workflow "branch from HEAD"
  rule. **No `feature/...` sub-branch was cut for this item — all work is on `main`.** Every
  *subsequent* feature cuts its own `feature/<id>-<slug>` branch from HEAD as usual. `git symbolic-ref
  --short HEAD` reports `main` (a fresh repo has no commit yet, so `git rev-parse --abbrev-ref HEAD`
  cannot resolve `HEAD` until the user makes the first commit — the branch is correctly `main`).
- **Incremental-slnx contract (honored by later plans).** The slnx here has 0 projects; it grows one
  feature at a time and must always reference only projects that exist, so it stays buildable at
  every step:
  - FEATURE-5A79 (here): folders only, 0 projects.
  - FEATURE-5C7B: appends the Abstractions `<Project>` to `/src/`.
  - FEATURE-4AF5: appends the NLog library `<Project>` to `/src/` and its UnitTests to `/tests/`.
  - FEATURE-3C3D: appends the Serilog library `<Project>` to `/src/` and its UnitTests to `/tests/`
    → reaches the SPEC §3.4 five-project end-state.
  - FEATURE-0C65: adds no projects.
- **Empty directories & git.** `src/` and `tests/` (and the empty `.claude/`) are untracked until a
  later feature adds a file; this is normal git behavior, not a defect. No `.gitkeep` placeholders
  added (not called for by SPEC/plan).
- **Forward-reference README links.** The root README links to `src/Enigma.Logging.{Abstractions,
  NLog,Serilog}/README.md`; those targets are created by the later features and the links resolve
  once they land. Intentional and expected at scaffolding time (plan §Design step 7).
- **Line endings (CRLF).** No CRLF observed — every authored file is LF with a trailing newline, and
  `.gitattributes` (`* text=auto eol=lf`) + `.editorconfig` (`end_of_line = lf`) are added in this
  same item, so LF discipline is self-enforcing from the first commit. No action needed.
- **Root `todo.txt`.** The working tree contained the user's `todo.txt` brief in addition to `docs/`;
  it is picked up by the first commit. Left as-is (user-owned file); not gitignored or removed.

## Build/test evidence

- **Build:** `dotnet build Enigma.Logging.slnx` → **Build succeeded. 0 Error(s).**
  One warning — `NuGet.targets(196,5): warning : Unable to find a project to restore!` — is inherent
  to the mandated project-less form (zero projects → nothing to restore). It is a solution-level
  NuGet notice, not a compiler warning; it does not fail the build and `TreatWarningsAsErrors` only
  applies once projects exist and compile. This is exactly the "0 projects → nothing to build"
  outcome the plan's acceptance criterion describes.
- **Tests:** none — there is no test project in this item (Abstractions/adapters own their tests).
- **Config byte-identity:** `cmp` of `.gitignore` / `.gitattributes` / `.editorconfig` against the
  `docs/reference/config/*` snapshots → exit 0 (byte-for-byte identical) for all three.
- **LF + final-newline:** verified on every authored config/doc file (LF endings, trailing `0a`).
- DoD criteria 1–2 satisfied by "the empty solution builds clean and every config/doc file is
  well-formed by inspection" (code-less item, per the plan's acceptance section); criteria 3–5 met
  normally (acceptance criteria, roadmap+plan flipped to DONE, this completion doc written).
