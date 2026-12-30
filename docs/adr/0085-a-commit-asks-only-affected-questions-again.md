---
status: accepted
---

# A commit only asks the affected questions again

Amends [ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md). It restores guardrail 4 of
[ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md): a question is asked again when an entity that
its query read was written.

## Decision

For each question, a branch notes which entities its query read. If a revision has moved, the commit only asks those
questions again that read its entity.

- A question that isn't asked again keeps the revisions of its last answer. The repeated commit depends on them too.
- A question that is asked again notes the entities it reads this time.

## Why

A commit should not pay for a question if nobody wrote its entities. With ADR-0038, all questions of a branch depended
on all its revisions together. So one new user made a branch count its posts again.

## Consequences

- `IStagings` has a method `SharedStagings`, which keeps the reads of some entities.
- If a query asks for a stream and never reads it, nothing is noted.
- A commit without a conflict reads as many revisions as before.

## Rejected

- Separate revisions for each question: ten questions about posts would read 640 revisions, and today the branch reads
  64.

## Measured

Release, macOS, 5 000 entities of each kind. A branch counts one kind that another branch wrote, and more kinds that
nobody wrote. Median milliseconds of the commit over 20 commits, the range of two to four runs, before → after:

| Unwritten kinds | Ram | File | Postgres |
| --- | --- | --- | --- |
| 0 | 1.1–1.6 → 1.1–1.6 | 6.4–8.9 → 5.5–8.9 | 6.0–12.8 → 5.8–12.7 |
| 1 | 2.8–2.9 → 1.6 | 12.1–13.0 → 8.9–9.0 | 23.4–23.5 → 13.4–13.7 |
| 4 | 3.2–3.5 → 1.7 | 29.0–33.0 → 9.0–10.0 | 24.5–24.9 → 9.8–14.3 |
| 8 | 4.3–5.9 → 1.3–1.7 | 30.1–41.7 → 7.0–12.0 | 43.1–44.7 → 8.8–9.5 |
| 8, without a conflict | 0.1 → 0.1 | 3.9–4.5 → 4.1–4.8 | 1.2–1.4 → 1.1–1.9 |
