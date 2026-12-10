---
status: accepted
---

# A specialised store streams past the readers' turn

On the file backend, All and Matching of a specialised store hold the readers' turn, `.apia.visible`, until
the store yields its first entity, and stream the rest once the turn is let go. A specialised store therefore
takes the state it streams by its first entity and keeps that state readable after the turn, as `FileStore`
does with its marks (ADR-0023). Point reads and `Versions` keep the turn for the whole call.

An index stream reads 64 lines first and twice as many in each read after, up to the block of 4 096 lines,
so the first entity costs a short read, and the turn with it.

This amends [ADR-0012](0012-a-read-waits-for-a-publication.md), whose consequence held a specialised store's
reads inside the readers' turn whole.

## Why

A publication takes the turn alone, so it waited for every whole read of a specialised store. While readers
streamed `Entities<Post>().All()` in a loop, commits that saved one post each fell to 8–9 a second, with up to
1,6 s per commit; plain File kept about 240.

Posts of 280 characters, kept in a `FileStore` of their own (`FileTheoryMemoriesWithPostStore`) and on plain File
(`FileTheoryMemories`); readers stream `All()` in a loop while one writer commits one new post at a time. Debug
build, macOS, 10 s per run, three runs per figure, two sessions for the last row; commits a second, then the
longest commit in milliseconds:

| | 5 000 posts | 50 000 posts |
| --- | --- | --- |
| Plain File | 227–267, 24–27 | 237–240, 29–35 |
| Specialised, the whole read inside the turn | 4–7, 865–1 450 | 9–16, 633–1 216 |
| Specialised, streaming past the first entity | 112–123, 21–25 | 208–209, 28–32 |
| Specialised, with the short first read | 153–161, 25–26 | 209–245, 27–39 |

Streaming past the first entity brings 50 000 posts near plain File. At 5 000 the first entity read 4 096
index lines and a mebibyte of bodies inside the turn, two thirds of the type; the short first read takes
most of that out. A read then holds the turn 2,4 ms on the specialised store and 2,1 ms on plain File. What
remains at 5 000 is the 5 ms a `DirectoryGuard` sleeps after finding the turn taken: a commit erases what
the last read named once that read ends, which is when the next read takes the turn. With a sleep of 1 ms
the specialised store ran 214–216 commits a second beside plain File's 240–243.

`PublicationFinishingStoreTests` holds that a merging commit goes out while a full read of a specialised store streams.

## Considered Options

- The whole read inside the turn, as ADR-0012 stood — every publication waits for a whole read.
- The readers' turn handed to the specialised store through its composition — every store author takes the
  turn, and the composition names a lock file of the backend.
- The first read of an index stream at a full block — the first entity costs a mebibyte of bodies inside
  the turn.
