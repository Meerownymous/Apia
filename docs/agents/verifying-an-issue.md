# Verifying an issue is done

What #41 cost to get right, as steps. Each one caught a defect that the step before it had declared
green.

## 1. Run the whole suite against a real Postgres

A local run with `APIA_POSTGRES_CONNECTION` unset skips a third of the contract suite by name, and that
third is where concurrency defects live. #41 was green on Ram and File, five stable runs, and wrong on
Postgres: eight of eight racing commits reported `Committed`.

Start a database and run against it before calling an issue done — the commands are in
[build-and-test.md](build-and-test.md#postgres-is-skipped-unless-a-database-is-running). Done when the
summary reads `Skipped: 0`.

## 2. Settle a library question by measurement

Marten's `UpdateExpectedVersion` reads like the whole answer to #41 and delivers nothing until the
document type opts in with `UseOptimisticConcurrency`. Reading the API said one thing; turning the flag
on and reading which six tests broke said what it actually does, and that is what sent the design
elsewhere.

Where behaviour decides a design, change one thing, run the suite, read the failures. Done when a
failure list, not an argument, picked the design.

## 3. Drive a race over many rounds, behind a gate

A race asserted once passes by luck. `RacingCommitTests` seeds an entity, has every branch read it,
releases all of them on one `TaskCompletionSource` built with `RunContinuationsAsynchronously`, and
counts the committed outcomes over twenty rounds. Without the gate the commits run one after another and
the test proves nothing; without the rounds a backend that lets two through still stays green.

Done when the test fails against the code as it stood before the fix. Check that first, with the fix
reverted.

## 4. Record a decision that amends an ADR as its own ADR

The commit step's mechanism contradicts guardrail 7 of ADR-0004, which promised conditional writes per
entity. ADR-0009 states what replaced it, says what was measured, and amends the guardrail in place.

A design that departs from an accepted ADR gets its own ADR and an amended line in the old one. Done
when both files name each other.
