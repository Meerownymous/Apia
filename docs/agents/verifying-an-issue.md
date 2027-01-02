# Verifying an issue is done

These steps come from our work on #41. Each one found a defect after the step before it had passed.

## 1. Hold every backend to the same behaviour

A use case cannot tell the backends apart ([ADR-0005](../adr/0005-every-backend-behaves-the-same.md)). This criterion
applies to every change and comes before all others.

#41 was about racing commits. Its first solution left three other differences, and we fixed them in the same change:

- A read in the process could see half a commit.
- If a File commit failed on a later entity, an earlier one stayed written.
- Two File memories over one directory overwrote each other's commits.

You are done when every difference that a use case could observe is fixed, or a test names it. A different answer is
such a difference. A different speed isn't.

## 2. Run the whole suite against a real Postgres

A local run without `APIA_POSTGRES_CONNECTION` skips the Postgres tests, and that is where most concurrency defects show
up. #41 passed five runs on Ram and File. On Postgres it was wrong: eight of eight racing commits reported `Committed`.

Start a database and run against it before you call an issue done. The commands are in
[build-and-test.md](build-and-test.md#postgres-is-skipped-unless-a-database-is-running). You are done when
the summary says `Skipped: 0`.

## 3. Settle a library question by measurement

Judging by its API, Marten's `UpdateExpectedVersion` looked like the whole solution for #41. But it does nothing until
the document opts in with `UseOptimisticConcurrency`. We turned the flag on, and six tests failed. They showed us what
it really does, so we chose another design.

If a design depends on how a library behaves, change one thing, run the suite and read the failures. You are done when a
list of failures decided the design.

## 4. Run a race many times, behind a gate

If you test a race only once, it may pass by luck. `RacingCommitTests` shows how to do it:

- It plants an entity and lets every branch read it.
- It releases all branches with one `TaskCompletionSource`, created with `RunContinuationsAsynchronously`.
- It counts the committed outcomes over twenty rounds.

Without the gate the commits run one after another, and the test proves nothing. Without the rounds, a backend that
sometimes lets two commits through still passes.

You are done when the test fails against the code without the fix. Check that first.

## 5. Rewrite the ADR that a decision changes

An ADR describes the current state. If a design departs from an accepted ADR, rewrite that ADR. Keep its measurements
and its security reasons, and move the old form to `## Rejected` if somebody could want it back.

Write a new ADR only if all three are true:

- It was a real choice, with good reasons for the rejected option.
- No rule covers it.
- Without it, somebody would undo the decision, because the code doesn't show the reason.

You are done when no ADR contradicts the code.
