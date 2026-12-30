---
status: accepted
---

# A Ram read continues in the state it started with

## Decision

On the Ram backend, a commit changes the latest entities and adds its changes to a log of the store.

- A **read by id** asks the latest entities and needs no turn.
- A **stream** sorts the log into an immutable state once and keeps reading it, whatever is committed meanwhile.
- While a commit publishes, a new read waits until it is done.
- A **commit** only takes the turn of the commits.
- An **added store** still reads on the commit turn, because it may change at any point of a commit.

This amends [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md) and
[ADR-0012](0012-a-read-waits-for-a-publication.md), where a Ram read took the turn of the commits.

## Why

A count held the turn while it read, so commits and counts waited for each other. Eight readers of single entities were
slower than one.

## Consequences

- The first stream after a commit sorts its changes, and all others wait for that state.
- When the log reaches a quarter of the stored entities, it starts again, and the next stream sorts all entities.

## Rejected

- Readers that share a turn: point reads halved, and commits during a count stayed at 1 100 a second
  ([ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md)).
- A stream over the latest entities without a turn: it sees half a commit.
- Streams that sort in parallel: the garbage collector halted the process half of the time.
- A new immutable state at each commit: an insert took twice as long, and half of that was the garbage collector.

## Measured

Operations a second, 20 000 likes, 2 s each, Release, macOS. Median of three runs that alternate between before
(58ef142) and after:

| Ram | Before | After |
| --- | --- | --- |
| 1 writer | 65 097 | 79 212 |
| 8 writers | 81 143 | 90 481 |
| 64 writers | 68 348 | 83 282 |
| 8 writers that change entities | 93 447 | 106 547 |
| 1 writer, read-change-commit | 100 395 | 104 694 |
| 8 writers, read-change-commit | 79 316 | 91 666 |
| 1 point reader | 2 151 952 | 2 785 536 |
| 8 point readers | 818 756 | 10 734 565 |
| 8 writers and 8 point readers, commits then reads | 65 022, 74 203 | 34 200, 3 987 366 |

Counts a second, median of seven runs on a busier machine. Each count gives its thread back when it is done:

| Ram | Before | After |
| --- | --- | --- |
| 8 counts of their likes | 2 420 | 6 117 |
| 8 writers and 8 counts, commits then counts | 2 805, 2 048 | 36 421, 557 |
| The same, longest commit | 12 ms | 42 ms |
| 8 writers that change entities, and 8 counts | 3 815, 2 698 | 59 222, 4 838 |
| The same, longest commit | 7 ms | 16 ms |

- The longest commit gets longer as the store grows, because of the garbage collector. Before, writers without any
  readers waited 27 ms at 200 000 entities and 159 ms at 650 000.
- If counts never give their thread back, they fill the thread pool. A commit then waits 0,5 to 1 s for a new thread.
- If readers never pause, the writers now share the processor with 54 times as many reads.
- A commit of one entity allocated 18 600 bytes before and 13 800 after.
- With an immutable state at each commit, an insert takes 23 µs. With the entities as they were before, it takes 10 µs.

Once 16 streams have read a state, it is copied into a list, and later streams read the list:

| One state of 2 000 posts | From the tree | From the list |
| --- | --- | --- |
| One stream | 70 to 200 µs | 36 µs |
| 1 writer and 4 streams, commits a second | 69 000 | 71 800 |
