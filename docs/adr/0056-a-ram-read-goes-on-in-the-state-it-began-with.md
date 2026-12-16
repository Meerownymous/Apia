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

- The first stream after a commit pays for sorting its changes.
- A log that has a quarter of the stored entities begins anew, and the next stream sorts all entities.
- An added store that reads for long leaves the reads of other entities free (`RamMemoryTests`).

## Rejected

- Readers that share a turn: point reads halved, and commits beside a count stayed at 1 100 a second
  ([ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md)).
- A stream over the latest entities without a turn: it sees half a commit.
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
| 8 counts of their likes | 2 959 | 10 161 |
| 8 writers beside 8 counts, commits then counts | 1 803, 1 626 | 14 838, 639 |

- Beside counts the longest commit took 57 to 724 ms, against 6 ms before. Commits there are eight times as many.
- Writers beside readers that never pause share the processor with 54 times as many reads.
- A commit of one entity allocated 18 600 bytes before and 13 800 after.
- An immutable state at each commit: 23 µs for an insert, against 10 µs with the entities of before.
