# Verifying an issue is done

These steps come from #41. Each one found a defect after the step before it had passed.

## 1. Hold every backend to the same behaviour

A use case cannot tell the backends apart
([ADR-0005](../adr/0005-every-backend-behaves-the-same.md)). This criterion holds for every change, ahead of all others.

#41 asked for racing commits. Its first solution left three other differences, and the same change closed them:

- A read in the process answered from half a commit.
- A File commit that failed on a later entity left an earlier one written.
- Two File memories over one directory committed over each other.

Done when each difference a use case could observe is closed, or a test names it. A different answer is such a
difference. A different speed is none.

## 2. Run the whole suite against a real Postgres

A local run without `APIA_POSTGRES_CONNECTION` skips the Postgres tests, and most concurrency defects show there. #41
passed five runs on Ram and File. On Postgres it was wrong: eight of eight racing commits reported `Committed`.

Start a database and run against it before you call an issue done. The commands are in
[build-and-test.md](build-and-test.md#postgres-is-skipped-unless-a-database-is-running). Done when the
summary reads `Skipped: 0`.

## 3. Settle a library question by measurement

From its API, Marten's `UpdateExpectedVersion` looked like the whole answer to #41. It does nothing until the document
opts in with `UseOptimisticConcurrency`. We turned the flag on, and the six tests that then failed showed what it does.
So we chose another design.

Where the behaviour of a library decides a design, change one thing, run the suite and read the failures. Done when a
list of failures decided the design.

## 4. Drive a race over many rounds, behind a gate

A race that is asserted once may pass by luck. `RacingCommitTests` shows the form:

- It seeds an entity and lets every branch read it.
- It releases all branches on one `TaskCompletionSource`, built with `RunContinuationsAsynchronously`.
- It counts the committed outcomes over twenty rounds.

Without the gate the commits run one after another, and the test proves nothing. Without the rounds a backend that
sometimes lets two commits through still passes.

Done when the test fails against the code without the fix. Check that first.

## 5. Record a decision that amends an ADR as its own ADR

Guardrail 7 of ADR-0004 promised conditional writes for each entity, and the commit of #41 works in another way.
[ADR-0009](../adr/0009-the-one-commit-step-is-the-mediums-own.md) says what replaced them and amends the guardrail.

A design that departs from an accepted ADR gets an ADR of its own, and the old one gets a line that names it. Done
when both files name each other.
