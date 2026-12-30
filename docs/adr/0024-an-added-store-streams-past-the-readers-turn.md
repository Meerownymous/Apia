---
status: accepted
---

# An added store keeps streaming after the readers' turn

## Decision

On the file backend, `All` and `Matching` of an added store keep the readers' turn, `.apia.visible`, until the store
returns its first entity. The rest streams after the turn. So an added store must keep the state of its first entity
readable while the rest streams, as `FileStore` does with its marks
([ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md)). Point reads and `Versions` keep the turn for the
whole call.

A stream reads 64 lines of the index first. Each later read takes twice as many, up to a block of 4 096 lines.

This amends [ADR-0012](0012-a-read-waits-for-a-publication.md), where an added store read everything inside the turn.

## Why

A publication needs the turn to itself, so it waited until an added store had read everything. While readers streamed,
only 8–9 commits a second went through. Plain File kept about 240.

## Consequences

- The first entity needs a short read inside the turn.
- `PublicationFinishingStoreTests` checks that a commit can merge during such a read.

## Rejected

- Read everything inside the turn: every publication waits until the read is complete.
- Give the turn to the added store in its composition: everyone who writes a store would have to take the turn.
- Read a full block of the index first: a mebibyte of bodies would be read inside the turn.

## Measured

Posts of 280 characters. Readers stream `All()` in a loop while one writer commits one new post at a time. Debug build,
macOS, 10 s per run, three runs per figure, two sessions for the last row. Each cell shows commits a second, then the
longest commit in milliseconds:

| | 5 000 posts | 50 000 posts |
| --- | --- | --- |
| Plain File | 227–267, 24–27 | 237–240, 29–35 |
| Added store that reads everything inside the turn | 4–7, 865–1 450 | 9–16, 633–1 216 |
| Added store that streams the rest after the turn | 112–123, 21–25 | 208–209, 28–32 |
| The same with the short first read | 153–161, 25–26 | 209–245, 27–39 |

- The slowest commit while readers streamed took up to 1,6 s.
- At 5 000 posts, plain File is still faster: a `DirectoryGuard` sleeps 5 ms if it finds the turn taken.
- A read keeps the turn for 2,4 ms on the added store, 2,1 ms on plain File.
- With a sleep of 1 ms: 214–216 commits a second on the added store, 240–243 on plain File.
