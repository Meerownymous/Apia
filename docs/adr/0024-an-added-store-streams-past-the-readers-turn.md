---
status: accepted
---

# An added store streams past the readers' turn

## Decision

On the file backend, `All` and `Matching` of an added store hold the readers' turn, `.apia.visible`, until the store
yields its first entity. The rest streams after the turn. So an added store keeps the state of its first entity
readable afterwards, as `FileStore` does with its marks
([ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md)). Point reads and `Versions` keep the turn for
the whole call.

An index stream reads 64 lines first and twice as many in each later read, up to the block of 4 096 lines.

This amends [ADR-0012](0012-a-read-waits-for-a-publication.md), where an added store read whole inside the turn.

## Why

A publication takes the turn alone, so it waited for every whole read of an added store. Commits fell to 8–9 a
second beside streaming readers. Plain File kept about 240.

## Consequences

- The first entity costs a short read inside the turn.
- `PublicationFinishingStoreTests` holds that a merging commit goes out during such a read.

## Rejected

- The whole read inside the turn: every publication waits for a whole read.
- The turn given to the added store through its composition: every store author takes the turn.
- A full block as the first index read: a mebibyte of bodies inside the turn.

## Measured

Posts of 280 characters. Readers stream `All()` in a loop while one writer commits one new post at a time. Debug
build, macOS, 10 s per run, three runs per figure, two sessions for the last row. Commits a second, then the longest
commit in milliseconds:

| | 5 000 posts | 50 000 posts |
| --- | --- | --- |
| Plain File | 227–267, 24–27 | 237–240, 29–35 |
| Added store, the whole read inside the turn | 4–7, 865–1 450 | 9–16, 633–1 216 |
| Added store, streaming past the first entity | 112–123, 21–25 | 208–209, 28–32 |
| Added store, with the short first read | 153–161, 25–26 | 209–245, 27–39 |

- The slowest commit beside streaming readers took up to 1,6 s.
- At 5 000 posts a gap to plain File remains: a `DirectoryGuard` sleeps 5 ms after it finds the turn taken.
- A read holds the turn 2,4 ms on the added store, 2,1 ms on plain File.
- With a sleep of 1 ms: 214–216 commits a second on the added store, 240–243 on plain File.
