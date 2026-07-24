**Status:** DONE · Single-phase · Suggested build branch `feature/feature-5a79-solution-scaffolding`

# FEATURE-5A79 — Solution scaffolding & shared config

## Objective

Stand up the empty, buildable `Enigma.Logging` repository skeleton: initialize the git repo,
create the solution file and the shared build configuration (SDK pin, MSBuild defaults, Central
Package Management), copy in the text-hygiene config, and write the root-level documentation
(README landing page, LICENSE, RELEASENOTES skeleton, CLAUDE.md). No product code is written here.
The deliverable is a solution that **builds clean with zero projects** and a set of well-formed
config/doc files that every later feature builds on.

## Context

This is the **first** build of the solution and is special in two ways (both must be honored at
`/build` time):

1. **No git repo exists yet.** The working tree currently contains only `docs/` (the SPEC, the
   reference snapshots, `roadmap.md`, and the `plan/`+`done/` folders), carried in by the user.
   The very first action of this build is `git init -b main`, which creates the repository **and**
   its `main` branch. This satisfies the normal dev-workflow "branch from HEAD" rule — the init
   *is* the branch creation. **No separate `feature/...` sub-branch is cut for this bootstrap
   item; all work happens directly on `main`.** The `feature/feature-5a79-solution-scaffolding`
   name in the header is the nominal dev-workflow name only; it is not created, because there is no
   pre-existing HEAD to branch from. Every *subsequent* feature does cut its own `feature/...`
   branch from HEAD as usual.

2. **`docs/` is committed by this bootstrap.** The plans, SPEC, and reference snapshots already
   present in the working tree are picked up by `git init` and land in the first commit alongside
   the scaffolding produced here.

The end-state solution is three sibling NuGet packages (`Enigma.Logging.Abstractions`,
`Enigma.Logging.NLog`, `Enigma.Logging.Serilog`) plus two test projects — see the target repo tree
in SPEC §1 and the work-item map in SPEC §14. This item builds none of them; it lays the ground.

## Scope

### In scope
- `git init -b main` (repo + branch creation; see Context).
- Root config: `global.json`, `Directory.Build.props`, `Directory.Packages.props` (exact contents
  per SPEC §3.1 / §3.2 / §3.3).
- `Enigma.Logging.slnx` in its **initial, project-less** form (the `/src/` and `/tests/` solution
  folders present, **zero** `<Project>` entries — see the incremental-growth contract in Design).
- Copy `.gitignore` / `.gitattributes` / `.editorconfig` verbatim from the snapshots (SPEC §3.5).
- Root `README.md` landing page (SPEC §11).
- `LICENSE.md` — exact MIT text (SPEC §12).
- `RELEASENOTES.md` — skeleton, one section per package (SPEC §11).
- `CLAUDE.md` — short, mirrors Enigma.Cryptography's (SPEC §11).
- Empty `src/` and `tests/` directories.

### Out of scope (deferred to the features that own them)
- **Any `.csproj`, `.cs`, or test project** — created by FEATURE-5C7B / FEATURE-4AF5 / FEATURE-3C3D.
- **Appending `<Project>` entries to the slnx** — each later feature appends its own (see contract below).
- **Per-package `README.md` files** (packed docs) — created by their respective adapter/abstractions features.
- **`RELEASENOTES.md` body content** and per-csproj `<PackageReleaseNotes>` — filled in FEATURE-0C65.
- **`docs/RELEASE.md`** (the `dotnet-release` runbook, SPEC §11) — produced in FEATURE-0C65.
- **Any refinement of the root README** beyond the initial landing page — polished in FEATURE-0C65.

## Design

All files are written to the **repo root** unless a path says otherwise. Every text file uses **LF**
line endings and a **final newline** (enforced conceptually by the `.editorconfig` / `.gitattributes`
being added in this same item — SPEC §2, §3.5).

### 1. `git init -b main`
First action. Verify afterward: `git rev-parse --abbrev-ref HEAD` prints `main`. Do **not** create a
`feature/...` branch (see Context). Do not commit — per dev-workflow the user owns all commits; this
build stages the tree and prints a suggested commit message at the end.

### 2. `global.json`
Reproduce **verbatim** from SPEC §3.1 (SDK `10.0.100`, `rollForward: latestFeature`, MTP test runner).
Byte-for-byte with the SPEC block; LF + trailing newline.

### 3. `Directory.Build.props`
Reproduce **verbatim** from SPEC §3.2 (shared metadata: `Authors`, `Copyright`, `LangVersion 14`,
`Nullable enable`, `TreatWarningsAsErrors true`, `EnforceCodeStyleInBuild true`). Do not add any
property not in that block. (SPEC §2 rationale: builds fail on any warning, code-style included.)

### 4. `Directory.Packages.props`
Reproduce **verbatim** from SPEC §3.3 — Central Package Management on, with the exact pinned
`PackageVersion` set (Abstractions: MEL.Abstractions 8.0.0; NLog 6.1.4 + NLog.Extensions.Logging
6.1.4 + NLog.Database 6.0.3; Serilog 4.4.0 + its integration/settings/sinks; test packages xunit.v3
3.2.2 + Microsoft.Extensions.Configuration 9.0.0). **Critical:** do **not** add central pins for
`Microsoft.Extensions.Logging`, `Microsoft.Extensions.DependencyInjection.Abstractions`, or
`Microsoft.Extensions.Configuration.Abstractions` — they resolve transitively at the per-TFM floor
(SPEC §3.3 warning box + §7); a direct low pin triggers NU1605 downgrade errors under
`TreatWarningsAsErrors`. The pins are present now even though no project consumes them yet — that is
fine; CPM only *supplies* versions to projects that reference the package.

### 5. `Enigma.Logging.slnx` — **initial project-less form**
The SPEC §3.4 listing is the **end-state** (all five projects), reached only after FEATURE-3C3D.
Scaffolding creates it with the two solution folders and **no `<Project>` children**:

```xml
<Solution>
  <Folder Name="/src/" />
  <Folder Name="/tests/" />
</Solution>
```

**Incremental-growth contract (state clearly in the completion doc, and honored by later plans):**
- FEATURE-5A79 (here): folders only, 0 projects.
- FEATURE-5C7B: appends `<Project Path="src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj" />` to `/src/`.
- FEATURE-4AF5: appends the NLog library `<Project>` to `/src/` and the NLog UnitTests `<Project>` to `/tests/`.
- FEATURE-3C3D: appends the Serilog library `<Project>` to `/src/` and the Serilog UnitTests `<Project>` to `/tests/` → this reaches the SPEC §3.4 end-state (5 projects).
- FEATURE-0C65: adds no projects.

The slnx must always reference **only projects that exist** at that point, so it stays buildable at
every step. (Empty `<Folder>` elements are valid; `dotnet build` reads them without complaint.)

### 6. `.gitignore` / `.gitattributes` / `.editorconfig` (SPEC §3.5)
Copy **byte-identical** from the snapshots (they are the exact `resources/` files) to the dotted
root names:
- `docs/reference/config/gitignore` → `.gitignore`
- `docs/reference/config/gitattributes` → `.gitattributes`
- `docs/reference/config/editorconfig` → `.editorconfig`

Each snapshot's **last byte is LF** (`0a`); `.gitattributes` and `.editorconfig` additionally carry a
trailing blank line (they end `0a 0a`), while `.gitignore` ends with a single `0a`. Copy all three
**byte-identical** and verify with `cmp`/`diff` against the source (exit 0) — that check is the
authority. Do **not** "normalize"/collapse the trailing blank line on `.gitattributes` or
`.editorconfig` to satisfy the separate final-newline criterion; byte-identity wins. Note
`.gitattributes` carries `* text=auto eol=lf`, which governs line endings for the whole repo.

### 7. Root `README.md` — landing page (SPEC §11)
A real landing page (refined later in FEATURE-0C65), containing:
- **Title + one-paragraph intro:** what `Enigma.Logging` is — one umbrella, three sibling packages
  that build `Microsoft.Extensions.Logging` loggers via a fluent builder that returns a disposable
  handle owning the provider lifetime.
- **The three packages**, one line each **with NuGet + license badges** per SPEC §11:
  - `Enigma.Logging.Abstractions` — "Shared abstractions (`ILoggerHandle`) for the Enigma.Logging provider builders."
  - `Enigma.Logging.NLog` — "Build NLog-backed Microsoft.Extensions.Logging loggers with a fluent target builder and a disposable handle."
  - `Enigma.Logging.Serilog` — "Build Serilog-backed Microsoft.Extensions.Logging loggers with a fluent sink builder and a disposable handle."
  - Badge template per package (SPEC §11), substituting each `<PackageId>`:
    ```markdown
    [![NuGet](https://img.shields.io/nuget/v/<PackageId>.svg)](https://www.nuget.org/packages/<PackageId>)
    [![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
    ```
- **When to use which:** Abstractions = the contract you code against; NLog vs Serilog = pick the
  backend you prefer (both expose the same builder→handle shape).
- **Links to per-package READMEs:** `src/Enigma.Logging.Abstractions/README.md`,
  `src/Enigma.Logging.NLog/README.md`, `src/Enigma.Logging.Serilog/README.md`. These are **forward
  references** — the target files are created by the later features; the links resolve once those
  land. This is expected and acceptable at scaffolding time.
- **License** line pointing to `LICENSE.md` (MIT).

### 8. `LICENSE.md` (SPEC §12)
Reproduce the **exact** MIT text from SPEC §12 verbatim (copyright line "Copyright (c) 2026 Josué
Clément", the permission paragraph, and the bold all-caps warranty-disclaimer paragraph exactly as
shown). LF + trailing newline.

### 9. `RELEASENOTES.md` — skeleton (SPEC §11)
One file, a heading per package, **structure only** (content filled in FEATURE-0C65). Use the
`## Enigma.Logging.<pkg> v1.0.0 Release Notes` heading form for each of the three packages, in this
order:
```markdown
# Enigma.Logging — Release Notes

## Enigma.Logging.Abstractions v1.0.0 Release Notes

<!-- filled in FEATURE-0C65 -->

## Enigma.Logging.NLog v1.0.0 Release Notes

<!-- filled in FEATURE-0C65 -->

## Enigma.Logging.Serilog v1.0.0 Release Notes

<!-- filled in FEATURE-0C65 -->
```
(FEATURE-0C65 will add the 1.0.0 body per package, including the MEL-floor note from SPEC §7.)

### 10. `CLAUDE.md` — short, mirrors Enigma.Cryptography's (SPEC §11)
Concise agent-instruction file with three parts:
- **Commands:** build (`dotnet build Enigma.Logging.slnx`), test (`dotnet test Enigma.Logging.slnx`),
  pack (`dotnet pack src/<Project>/<Project>.csproj -c Release`). Note zero-warning builds
  (`TreatWarningsAsErrors`) and MTP-native test runner (SPEC §2, §9).
- **Architecture overview — Builder / Handle:** a `LoggerProviderBuilder` (fluent, **single-use**)
  accumulates targets/sinks and builds a `LoggerHandle` that **owns the provider lifetime** and
  exposes `ILogger` / `ILoggerFactory` / `CreateLogger<T>`; disposal flushes and shuts the provider
  down. The `ILoggerHandle` / `IFlushableLoggerHandle` contract lives in Abstractions (SPEC §5, §6).
  Optional DI entry points `Add{NLog,Serilog}LoggerBuilder` register the handle (SPEC §8).
- **Three-package map:** Abstractions (shared contract) ← NLog adapter, Serilog adapter (SPEC §0, §1).

### 11. Empty `src/` and `tests/` directories
Create both. Note: **git does not track empty directories**, so they will not appear in the first
commit until a later feature adds a project file. This is expected — FEATURE-5C7B/4AF5/3C3D populate
them. Do **not** add `.gitkeep` placeholders (not called for by SPEC/brief; keep the tree to exactly
the listed files). `docs/` already exists in the tree.

## Dependencies & ordering

- **No prior FEATURE items.** This is the first work item (roadmap first row; SPEC §14). Nothing to
  build before it.
- It is a hard prerequisite for **all** later features: FEATURE-5C7B (Abstractions), FEATURE-4AF5
  (NLog), FEATURE-3C3D (Serilog), and FEATURE-0C65 (release prep) all depend on the repo, solution,
  shared build config, and root docs created here (roadmap "Sequencing & dependencies", item 1).

## Acceptance criteria

Definition of Done (dev-workflow) — because there is **no compilable code** in this item, DoD
criteria 1–2 are satisfied by *"the empty solution builds clean and every config/doc file is
well-formed by inspection"*; criteria 3–5 apply normally. There is **no test project** here.

- [ ] **Repo on `main`:** `git init -b main` run; `git rev-parse --abbrev-ref HEAD` == `main`. No
      `feature/...` branch created (bootstrap exception, stated in the completion doc).
- [ ] `global.json`, `Directory.Build.props`, `Directory.Packages.props` present at root and
      **byte-for-byte** identical to SPEC §3.1 / §3.2 / §3.3 respectively.
- [ ] `Directory.Packages.props` contains **no** central pin for `Microsoft.Extensions.Logging`,
      `Microsoft.Extensions.DependencyInjection.Abstractions`, or
      `Microsoft.Extensions.Configuration.Abstractions` (SPEC §3.3 transitive strategy).
- [ ] `Enigma.Logging.slnx` present, well-formed XML, with `/src/` and `/tests/` folders and
      **zero** `<Project>` entries (initial form — not yet the SPEC §3.4 end-state).
- [ ] `.gitignore`, `.gitattributes`, `.editorconfig` at root, **byte-identical** to the
      `docs/reference/config/{gitignore,gitattributes,editorconfig}` snapshots (verify via
      `cmp`/`diff`, exit 0).
- [ ] Root `README.md` present as a landing page: intro, the three packages (one line + NuGet +
      MIT badges each), when-to-use guidance, links to the (forthcoming) per-package READMEs, and a
      license link (SPEC §11).
- [ ] `LICENSE.md` present with the **exact** MIT text of SPEC §12.
- [ ] `RELEASENOTES.md` present with the three `## Enigma.Logging.<pkg> v1.0.0 Release Notes`
      sections (Abstractions, NLog, Serilog), bodies empty/placeholder.
- [ ] `CLAUDE.md` present: build/test/pack commands, Builder/Handle architecture overview, and the
      three-package map (SPEC §11).
- [ ] `src/` and `tests/` directories exist.
- [ ] Every text file uses **LF** line endings and ends with a **final newline**.
- [ ] **`dotnet build Enigma.Logging.slnx` succeeds** (0 projects → "nothing to build"; capture the
      output as build evidence). Satisfies DoD criteria 1–2 for this code-less item.
- [ ] **Roadmap + this plan flipped to `DONE`** (`docs/roadmap.md` FEATURE-5A79 row; this file's
      status header). (DoD criterion 4.)
- [ ] **Completion doc `docs/done/FEATURE-5A79.md` written** — summary, files created, the git-init
      and incremental-slnx notes, and the build evidence. (DoD criterion 5.)

## Notes / risks

- **git-init-as-first-action (special case).** Unlike every other item, there is no repo to branch
  from; `git init -b main` both creates the repo and satisfies the "branch from HEAD" rule. Work
  stays on `main` — do **not** cut a `feature/...` sub-branch for this item. State this in the
  completion doc so the deviation from the usual branch flow is on record.
- **Incremental-slnx contract.** The slnx must reference only existing projects; it grows one
  feature at a time (§Design step 5). A builder who copies the SPEC §3.4 end-state slnx now would
  break `dotnet build` (references to csproj files that don't exist yet). Ship the **project-less**
  form here.
- **LF endings.** `.gitattributes` (`* text=auto eol=lf`) and `.editorconfig`
  (`end_of_line = lf`, `insert_final_newline = true`) are both added in *this* item, so LF/final-
  newline discipline is self-enforcing from the first commit onward. Author all files with LF.
- **`docs/` provenance.** The `docs/` tree (SPEC + reference snapshots + plans) is carried into the
  fresh repo by the user and committed by this bootstrap; it is a planning aid and is never packed
  into any NuGet package (SPEC §1).
- **Empty directories & git.** `src/` and `tests/` will be empty and thus untracked until a later
  feature adds a project; this is normal git behavior and not a defect (no `.gitkeep` added).
- **Forward-reference links** in the root README (to per-package READMEs) are intentional and
  resolve once the later features create those files; they are not broken links to fix here.
