# Load harness

How to measure code under load. Throwaway by design: one file, run, read, delete.

## Where it lives, and why there

Put the harness in an existing test project that already references the code and every backend, as one
test class, and run it through the test runner's filter. A new project needs a package restore, which is
slow or blocked on an agent machine; an existing test project has its packages and build output in place.
Where the repo's profile names a harness home, use it; otherwise read the project's build-and-test docs
first.

Look in that project for what a harness reuses:

- A fixture that runs one test over every backend and reports a backend as skipped where its
  infrastructure is missing.
- A factory for a fresh, isolated store per backend. Find out what one call costs — a schema, a
  directory, a container — and where it is expensive, call it **once per case**, never per round.
- The test's model types and the setup they need (registrations, mappings, identities). Check that every
  type the harness uses is fully set up: test suites often keep one type incomplete on purpose, and a
  harness built on it fails its first operation.

Run it where the test runner may bind local ports and reach the infrastructure. A sandboxed shell often
refuses both; then hand the user the exact command for their own terminal.

Write every number to one file in the temp directory and read that afterwards: test runners swallow or
interleave console output. Append one tab-separated line per measurement:

```
backend	case	workload	concurrency	operations	milliseconds
```

Delete the harness file and rebuild when the review is written.

## Every case carries a budget

A backend that rewrites a whole file or table per write makes sequential writes quadratic in the stored
count: a thousand writes over a thousand items is a million serialisations. Give every case a wall-clock
budget and report what it reached inside it:

```
budget = start stopwatch
done = 0
while done < planned and budget.elapsed < 20 seconds:
    one operation
    done = done + 1
```

Report `done` beside `planned`. A case that ran out of budget is the finding — say which workload and
backend stopped it, so the run never hangs. Discard one warm-up round per case before timing: first
operations build schemas, create directories, open pools and compile code paths.

## Fake data

Generate it in the harness, deterministically, so two runs compare:

- Derive every id from the item's index. A later case then reads back what an earlier one wrote, and two
  runs touch the same keys.
- Give payloads a realistic size, such as a 280-character text field. Serialisation and storage cost
  scale with it, and an empty string flatters every backend that serialises.

## The cases

Measure each against every backend in scope, at each workload size, warm-up discarded.

**Write**

1. **Writes, one item each, sequential.** Report writes per second. This is where a global lock or a
   serialised turn shows.
2. **Writes, one item each, concurrent** at each level. Report writes per second **and the share
   rejected as conflicts** (optimistic-concurrency failures, deadlocks, retries). With distinct items the
   share should be nil, and a share above nil is a lock reaching further than the item it guards.
3. **One write of M items of one type.** Items per second. This shows whether the backend batches.
4. **One write across several types.** Compare against one write per type: the difference is what one
   transaction costs.

**Read**

5. **Point reads by id.** Reads per second.
6. **A full read** over M items. Items per second.
7. **A filtered read** over M items, a condition matching one percent. Compare against the full read: it
   shows whether the condition reaches the backend or runs in process. Settle every operand in a local
   before the condition — a query translator rejects constructs it cannot translate, and that is the
   harness's fault and no finding.
8. **Point reads while a write stream runs**, reader and writer released together. Reads per second
   against case 5's idle number: the ratio is what reads pay for writers.

**Consistency**

9. **A unit of work that reads K items by id, then writes one.** Vary K. The slope is what the
   consistency check costs per read it remembers. Run this case where the code validates reads at write
   time (optimistic concurrency, read-set comparison).

## What to report

A table of backend × case × workload, then:

- the widest spread between backends per case, with the ratio;
- anything whose cost grew worse than linearly as the workload grew tenfold;
- every case that ran out of budget, and at what count;
- concurrency separately: throughput per level and the conflict share.

Name what you could not measure and why. A review that omits a backend and does not say so reads as full
coverage and is worse than none.
