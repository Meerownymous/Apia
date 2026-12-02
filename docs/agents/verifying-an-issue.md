# Verifying an issue is done

What #41 cost to get right, as steps. Each one caught a defect that the step before it had declared
green.

## 1. Hold every backend to the same behaviour

The acceptance criterion above all others, carried in every change: a use case cannot tell the backends
apart (ADR-0005). #41 was asked for racing commits and the mechanism it introduced left three further
differences — a read answering from half a commit in process, a File commit failing on a later entity
type leaving an earlier one written, and two File memories over one directory committing over each
other. All three were part of the same change, not follow-ups.

Done when each difference a use case could observe is either closed or driven by a test that names it.
Throughput is not such a difference; a different answer is.

## 2. Run the whole suite against a real Postgres

A local run with `APIA_POSTGRES_CONNECTION` unset skips a third of the contract suite by name, and that
third is where concurrency defects live. #41 was green on Ram and File, five stable runs, and wrong on
Postgres: eight of eight racing commits reported `Committed`.

Start a database and run against it before calling an issue done — the commands are in
[build-and-test.md](build-and-test.md#postgres-is-skipped-unless-a-database-is-running). Done when the
summary reads `Skipped: 0`.

## 3. Settle a library question by measurement

Marten's `UpdateExpectedVersion` reads like the whole answer to #41 and delivers nothing until the
document type opts in with `UseOptimisticConcurrency`. Reading the API said one thing; turning the flag
on and reading which six tests broke said what it actually does, and that is what sent the design
elsewhere.

Where behaviour decides a design, change one thing, run the suite, read the failures. Done when a
failure list, not an argument, picked the design.

## 4. Drive a race over many rounds, behind a gate

A race asserted once passes by luck. `RacingCommitTests` seeds an entity, has every branch read it,
releases all of them on one `TaskCompletionSource` built with `RunContinuationsAsynchronously`, and
counts the committed outcomes over twenty rounds. Without the gate the commits run one after another and
the test proves nothing; without the rounds a backend that lets two through still stays green.

Done when the test fails against the code as it stood before the fix. Check that first, with the fix
reverted.

## 5. Record a decision that amends an ADR as its own ADR

The commit step's mechanism contradicts guardrail 7 of ADR-0004, which promised conditional writes per
entity. ADR-0009 states what replaced it, says what was measured, and amends the guardrail in place.

A design that departs from an accepted ADR gets its own ADR and an amended line in the old one. Done
when both files name each other.
