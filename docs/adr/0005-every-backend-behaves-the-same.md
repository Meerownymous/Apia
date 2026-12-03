---
status: accepted
---

# Every backend behaves the same for a use case

The point of Apia is that a use case green in RAM is green on File and on Postgres. Two places broke
that promise:

- File was not atomic across entity types.
- RAM evaluated a `Matching` condition as code in process, while Postgres had Marten translate it, so a
  condition Marten cannot translate passed in tests and threw in production.

We decided that behavioural equivalence is a promise, not a wish, and that every divergence is a defect.
File becomes atomic across entity types. Apia owns its condition language, the subset every backend
translates. A condition outside it fails the same way on every backend, RAM included. RAM, as the test
backend, is deliberately stricter than it needs to be: it also asks every query twice and fails when the
answers differ, so nondeterminism is caught in tests.

## Considered Options

- **Same API, documented per-backend guarantees.** Rejected: "test in RAM, run on Postgres" would hold
  only for authors who know the table of differences, and the use-case author is meant to know almost
  nothing about Apia.

## Consequences

RAM refuses some conditions it could run perfectly well. The condition language is Apia's to define
and extend, and no longer whatever Marten happens to translate.

Two further divergences were found later, both where an entity's id or a condition's times reached
Postgres differently, and both closed under this ADR rather than written down as limits — see
docs/adr/0013-an-id-of-all-zeroes-identifies-nothing.md and
docs/adr/0014-a-conditions-times-reach-a-backend-without-a-zone.md.
