---
status: accepted
---

# A read only waits for a publication

## Decision

On the file backend, a read only waits while a commit moves its files into place.

- A **commit** has the directory's turn to itself while it compares and writes
  ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md)).
- A **publication** has a second turn to itself during the moves that make a commit visible.
- A **read** takes the second turn and shares it with every other read.

A publication that waits goes before every later read. Two locks in the process order them, before the lock file
`.apia.visible`.

A stream of an added store keeps the turn until its first entity. The rest follows after the turn.

On Ram, a read takes no turn ([ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md)).

## Why

Each move is atomic, so a reader can only get in between the moves of one commit. If readers never pause, a publication
never finds its turn free by chance.

## Consequences

- An added store must keep the state of its first entity readable while the rest streams, as `FileStore` does.
- The order only applies within one memory. Another one meets a publication at the lock file.
- `CommitVisibilityTests` checks on all backends that a read sees a whole commit or none of it.

## Rejected

- One directory swapped by a symbolic link: on Windows, symbolic links need privileges.
- A second lock file for a waiting publication: readers share it. Commits reached 26 a second, and point reads lost
  29 %.
- Everything read inside the turn: every publication waits for it.

## Measured

Point reads during a stream of commits, 50 000 entities:

| Setup | Milliseconds |
| --- | --- |
| File, reads on the commit turn | 6027 |
| File, idle | 474 |
| Postgres | 174 |

### A waiting publication goes first

20 000 likes, 8 writers and 8 readers for 4 s, Release, one run. Commits a second, then reads a second.

| File | Before | After |
| --- | --- | --- |
| only 8 writers | 229 | 229 |
| only 8 point readers | 25 659 | 25 286 |
| 8 writers and 8 point readers | 2, 24 980 | 180, 22 504 |
| 8 writers and 8 counts of their likes | 2, 2 626 | 44, 683 |

A count reads every like of its post inside the turn, and each commit adds likes to the post.

### An added store streams after the turn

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
