---
status: accepted
---

# A read waits for a publication

Amended by [ADR-0024](0024-an-added-store-streams-past-the-readers-turn.md): an added store streams past the readers' turn.

Amended by [ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md): a waiting publication comes ahead of
later reads.

Amended by [ADR-0056](0056-a-ram-read-goes-on-in-the-state-it-began-with.md): a Ram read takes no turn.

## Decision

On the file backend a read waits for a commit's moves alone.

- A **commit** takes the directory's turn, alone, across its comparison and its write
  ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md)).
- A **publication** takes a second turn, alone, across the moves that make a commit visible.
- A **read** takes the second turn, shared with every other read.

## Why

Each move is indivisible. A reader can only land between the several moves of one commit. Reads on the commit turn
were slow beside commits.

## Consequences

- Reads of one directory run side by side. The second turn is the lock file `.apia.visible`.
- A commit takes both turns in a fixed order: its own first, the publication's within it.
- An added store reads inside the readers' turn. So the store is made in a publication its
  caller has already resumed (`PublicationFinishingStoreTests`).
- Ram keeps reads on the commit turn: its writes are the moves themselves.
- `CommitVisibilityTests` holds all three backends to commit visibility.

## Rejected

- An unguarded read: it lands between a commit's moves.
- One directory swapped by a symbolic link: symbolic links need privileges on Windows.

## Measured

Point reads beside a stream of commits, 50 000 entities:

| Setup | Milliseconds |
| --- | --- |
| File, reads on the commit turn | 6027 |
| File, idle | 474 |
| Postgres | 174 |
