---
status: accepted
---

# A Ram read goes on in the state it began with

## Decision

On the Ram backend a commit changes the latest entities and adds its changes to a log of the store.

- A **read by id** asks the latest entities and needs no turn.
- A **stream** sorts the log into an immutable state once and reads on in it, whatever is committed meanwhile.
- While a commit publishes, a new read waits for its end.
- A **commit** takes the turn of the commits alone.
- An **added store** keeps reading on the commit turn, for it may change at any point of a commit.

This amends [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md) and
[ADR-0012](0012-a-read-waits-for-a-publication.md), where a Ram read took the turn of the commits.

## Why

A count held the turn while it read, so commits and counts waited for each other. Eight readers of single entities
were slower than one.

## Consequences

- The first stream after a commit sorts its changes, and every other one waits for that state.
- A log that has a quarter of the stored entities begins anew, and the next stream sorts all entities.
- A state that 16 streams have read is listed, and later ones read the list. It holds a reference to each entity.

## Rejected

- Readers that share a turn: point reads halved, and commits beside a count stayed at 1 100 a second
  ([ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md)).
- A stream over the latest entities without a turn: it sees half a commit.
- Streams that sort side by side: the garbage collector halted the process half of the time.
- A new immutable state at each commit: an insert took twice as long, half of it in the garbage collector.

## Measured

20 000 likes, 2 s each, Release, macOS, median of three runs that alternate between before (58ef142) and after. A second:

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
| 8 writers beside 8 point readers, commits then reads | 65 022, 74 203 | 34 200, 3 987 366 |

Counts, median of seven runs on a busier machine, each count giving its thread back at its end:

| Ram | Before | After |
| --- | --- | --- |
| 8 counts of their likes | 2 420 | 6 117 |
| 8 writers beside 8 counts, commits then counts | 2 805, 2 048 | 36 421, 557 |
| The same, longest commit | 12 ms | 42 ms |
| 8 writers that change entities beside 8 counts | 3 815, 2 698 | 59 222, 4 838 |
| The same, longest commit | 7 ms | 16 ms |

- The longest commit grows with the store, through the garbage collector. Before, writers alone waited 27 ms at
  200 000 entities and 159 ms at 650 000.
- Counts that never give their thread back fill the thread pool. A commit then waits 0,5 to 1 s for a new thread.
- Writers beside readers that never pause share the processor with 54 times as many reads.
- A commit of one entity allocated 18 600 bytes before and 13 800 after.
- An immutable state at each commit: 23 µs for an insert, against 10 µs with the entities of before.
- A stream over 2 000 posts of one state takes 36 µs from the list. The tree takes 70 to 200 µs.
- One writer beside 4 streams commits 70 000 a second with the list and without it.
