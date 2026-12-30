---
status: accepted
---

# A read only waits for a publication

Amended by [ADR-0024](0024-an-added-store-streams-past-the-readers-turn.md): an added store keeps streaming after the
readers' turn.

Amended by [ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md): a waiting publication goes before later
reads.

Amended by [ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md): a Ram read takes no turn.

## Decision

On the file backend, a read only waits while a commit moves its files into place.

- A **commit** has the directory's turn to itself while it compares and writes
  ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md)).
- A **publication** has a second turn to itself during the moves that make a commit visible.
- A **read** takes the second turn and shares it with every other read.

## Why

Each move is atomic, so a reader can only get in between the moves of one commit. When reads took the commit turn, they
were slow while commits ran.

## Consequences

- Reads of one directory run at the same time. The second turn is the lock file `.apia.visible`.
- A commit takes both turns in a fixed order: first its own, then the publication's inside it.
- An added store reads inside the readers' turn. By the time the store is created, its caller has already finished any
  interrupted publication (`PublicationFinishingStoreTests`).
- On Ram, reads stay on the commit turn, because there the writes themselves are the moves.
- `CommitVisibilityTests` checks on all three backends that a read sees a whole commit or none of it.

## Rejected

- A read without a turn: it can get in between the moves of a commit.
- One directory swapped by a symbolic link: on Windows, symbolic links need privileges.

## Measured

Point reads during a stream of commits, 50 000 entities:

| Setup | Milliseconds |
| --- | --- |
| File, reads on the commit turn | 6027 |
| File, idle | 474 |
| Postgres | 174 |
