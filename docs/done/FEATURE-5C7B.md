# FEATURE-5C7B — Enigma.Logging.Abstractions (ILoggerHandle / IFlushableLoggerHandle) — DONE

**Branch:** `feature/feature-5c7b-abstractions` (cut from `develop` @ `42c5d02`)
**Plan:** `docs/plan/FEATURE-5C7B.md` · **Spec:** `docs/reference/SPEC.md` §5, §11, §3.3, §3.4

## Summary

Created the shared contract package `Enigma.Logging.Abstractions` — the provider-agnostic foundation
both adapters (FEATURE-4AF5, FEATURE-3C3D) will `<ProjectReference>` and implement. It ships two
interfaces reproduced verbatim from SPEC §5:

- **`ILoggerHandle : IDisposable`** — `Logger` (`ILogger`), `Factory` (`ILoggerFactory`),
  `CreateLogger<T>()` (`ILogger<T>`).
- **`IFlushableLoggerHandle : ILoggerHandle`** — adds `void Flush()` for flush-without-close.

The package carries **no NLog or Serilog dependency**; its single reference is
`Microsoft.Extensions.Logging.Abstractions` (version 8.0.0 from the CPM pin, no local `Version`).
Multi-targets `netstandard2.0;net8.0;net10.0`, packs its own README plus the shared root LICENSE, and
is registered in the solution. No implementation, no DI helper, no test project — all deliberately
out of scope per the plan.

## Files/modules touched

**Created**

| Path | What |
|---|---|
| `src/Enigma.Logging.Abstractions/ILoggerHandle.cs` | The `ILoggerHandle` interface + XML docs, verbatim per SPEC §5. |
| `src/Enigma.Logging.Abstractions/IFlushableLoggerHandle.cs` | The `IFlushableLoggerHandle` interface + XML docs, verbatim per SPEC §5. |
| `src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj` | SDK-style project: three TFMs, SPEC §11 packaging metadata, single CPM `PackageReference`, README/LICENSE pack items. |
| `src/Enigma.Logging.Abstractions/README.md` | Packed package README — badges, contract description, post-dispose semantics, adapter/interface mapping, install, TFMs, license. |
| `docs/done/FEATURE-5C7B.md` | This completion record. |

**Modified**

| Path | What |
|---|---|
| `Enigma.Logging.slnx` | Appended the Abstractions `<Project>` row under `<Folder Name="/src/">` (first project row; the folder element was previously self-closing). |
| `docs/roadmap.md` | FEATURE-5C7B row `TODO → IN PROGRESS → DONE`. |
| `docs/plan/FEATURE-5C7B.md` | Header status `TODO → IN PROGRESS → DONE`. |

**Deleted** — none.

## Acceptance criteria

| # | Criterion | Result |
|---|---|---|
| 1 | Zero-warning build across all three TFMs; no NU16xx on restore | ✅ Met — see evidence below |
| 2 | Tests N/A (interface-only package, no test project) | ✅ N/A, justified below |
| 3 | Interfaces match SPEC §5 exactly (members, namespace, XML docs) | ✅ Met — verified by inspection and against the generated XML doc |
| 4 | Packaging metadata correct; `GeneratePackageOnBuild` **not** set; sole `PackageReference` has no `Version` | ✅ Met — confirmed in the packed `.nuspec` |
| 5 | `dotnet pack` (optional here; full verification deferred to FEATURE-0C65) | ✅ Smoke check **performed** — see below |
| 6 | Registered in `Enigma.Logging.slnx` under `/src/`; loads and builds in the solution | ✅ Met |
| 7 | Roadmap + plan statuses flipped | ✅ Met |
| 8 | Completion doc written | ✅ This file |

## Build/test evidence

**Restore** — `dotnet restore Enigma.Logging.slnx`: succeeded, **no NU16xx** (no NU1605 downgrade /
NU1608 conflict). The single direct MEL.Abstractions 8.0.0 pin resolves cleanly, as SPEC §7 predicts.

**Build (DoD 1)** — clean in both configurations, all three TFMs, `TreatWarningsAsErrors` +
`EnforceCodeStyleInBuild` + `GenerateDocumentationFile` all active:

```
dotnet build Enigma.Logging.slnx -c Release
  Enigma.Logging.Abstractions -> bin/Release/netstandard2.0/Enigma.Logging.Abstractions.dll
  Enigma.Logging.Abstractions -> bin/Release/net8.0/Enigma.Logging.Abstractions.dll
  Enigma.Logging.Abstractions -> bin/Release/net10.0/Enigma.Logging.Abstractions.dll
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

`dotnet build Enigma.Logging.slnx` (Debug) likewise: **0 Warning(s), 0 Error(s)**. No CS1591/CS1574 —
every `<see cref=…>` in the SPEC §5 docs resolved to a real type in the generated
`Enigma.Logging.Abstractions.xml` (checked for all three TFMs).

**Tests (DoD 2 — N/A, justified)** — there is deliberately **no `Enigma.Logging.Abstractions`
test project** (plan Acceptance criterion 2; SPEC §13: *"Abstractions has no separate test project —
interface-only; covered via the adapter handle tests"*). An interface declaration has no behaviour to
unit-test; the `ILoggerHandle` / `IFlushableLoggerHandle` contract is exercised where it is
implemented, by the handle tests in FEATURE-4AF5 (NLog) and FEATURE-3C3D (Serilog) — SPEC §9
*"Add new tests: ILoggerHandle contract"*.

Consequently the solution currently contains **zero test projects**, and `dotnet test --solution
Enigma.Logging.slnx` exits 1 with `Get projects properties with MSBuild didn't execute properly with
exit code: 1`. This was **isolated and confirmed to be a no-test-projects condition, not a defect of
this dev**: an equivalent throwaway solution (multi-TFM `netstandard2.0;net8.0;net10.0` library +
one `net10.0` MTP xUnit v3 test project) runs green, and reproduces the exact same error the moment
its test project is removed from the `.slnx`. It resolves itself when the first test project lands in
FEATURE-4AF5. Nothing to fix here.

**Pack (criterion 5)** — the plan made the full pack verification FEATURE-0C65's job and marked a
smoke check optional. A smoke check **was** run and is clean, so 0C65 starts from a known-good base:

```
dotnet pack src/Enigma.Logging.Abstractions/Enigma.Logging.Abstractions.csproj -c Release
  Successfully created package 'Enigma.Logging.Abstractions.1.0.0.nupkg'
  Successfully created package 'Enigma.Logging.Abstractions.1.0.0.snupkg'
```

Package contents verified: `lib/{netstandard2.0,net8.0,net10.0}/` each with its `.dll` **and** `.xml`
doc; `README.md` and `LICENSE.md` embedded at the package root; symbols in a separate `.snupkg`.
The `.nuspec` carries the expected id/title/version/description/tags/copyright/repository metadata and
exactly one dependency — `Microsoft.Extensions.Logging.Abstractions 8.0.0` — in **all three**
framework groups. `PackageReleaseNotes` is absent as intended (added in FEATURE-0C65).

## Deviations & follow-ups

- **No deviations from the plan.** Every file matches the plan's Design section; the interfaces and
  their XML docs are the SPEC §5 text verbatim (no paraphrasing, no added `<typeparam>`/`<returns>`
  tags — none are needed, and adding them would break criterion 3's "verbatim" requirement).
- **`.slnx` edit shape** — the plan says "append the row under `<Folder Name="/src/">`". Since 5A79
  left that element self-closing (`<Folder Name="/src/" />`), it was expanded into an open/close pair
  to hold the row. The result matches SPEC §3.4's end-state shape for the rows added so far; no other
  project row was added, removed, or reordered, and `<Folder Name="/tests/" />` was left untouched.
- **Downstream note for FEATURE-4AF5 / FEATURE-3C3D** — the adapters must implement the post-dispose
  contract this package documents (SPEC §5): `Factory`/`CreateLogger<T>` — and NLog's `Flush()` —
  throw `ObjectDisposedException`, while `Logger` returns its cached reference and does **not** throw.
  The interfaces cannot enforce this; the adapter handle tests must.
- **Doc-command follow-up (pre-existing, not caused by this dev)** — `CLAUDE.md` documents the test
  command as `dotnet test Enigma.Logging.slnx`, which the MTP-native runner rejects with
  *"Specifying a solution for 'dotnet test' should be via '--solution'"*. The working form is
  `dotnet test --solution Enigma.Logging.slnx`. Raised in this dev's documentation freshness sweep;
  the fix was **declined** for this commit, so it remains open — worth folding into a later dev.
- **Line endings** — no CRLF issue observed; the repo is fresh and `.gitattributes` enforces LF. No
  action taken (recommendation-only per the workflow).

## What this unblocks

FEATURE-4AF5 (`Enigma.Logging.NLog`) and FEATURE-3C3D (`Enigma.Logging.Serilog`) — both
`<ProjectReference>` this project and implement its interfaces (SPEC §6.3, §7). Both are now
unblocked and independent of each other.
