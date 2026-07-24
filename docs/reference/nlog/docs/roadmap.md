# Roadmap

Single persistent registry of every work item. Summary only — details live in the linked plan files.

Status vocabulary: `TODO`, `IN PROGRESS`, `DONE`, `ABANDONED`.

| ID              | Title                                      | Status | Plan                         |
|-----------------|--------------------------------------------|--------|------------------------------|
| FEATURE-001     | Repo restructure to house .NET standard    | DONE   | docs/plan/FEATURE-001.md     |
| CODE-REVIEW-001 | Address code review findings               | DONE   | docs/plan/CODE-REVIEW-001.md |
| - PHASE01       | [High] H1 flush/dispose lifetime           | DONE   | (in CODE-REVIEW-001.md)      |
| - PHASE02       | [Medium] M1 expose factory / ILogger&lt;T&gt; | DONE | (in CODE-REVIEW-001.md)      |
| - PHASE03       | [Medium] M3 argument validation            | DONE   | (in CODE-REVIEW-001.md)      |
| - PHASE04       | [Medium] M4 build-once guard               | DONE   | (in CODE-REVIEW-001.md)      |
| - PHASE05       | [Low] L1 logger-name scoping               | DONE   | (in CODE-REVIEW-001.md)      |
| - PHASE06       | [Low] L3 docs polish                       | DONE   | (in CODE-REVIEW-001.md)      |

## Sequencing

FEATURE-001 first (moves files into `src/`), then CODE-REVIEW-001 (fixes land on final paths;
review fixes are allowed to be breaking → library version bumps to **2.0.0**).
