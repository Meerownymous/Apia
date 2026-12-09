---
status: accepted
---

# A read waits for a publication

On the file backend a read waits for a commit's moves alone:

- A **commit** takes the directory's turn, alone, across its comparison and its write (ADR-0009).
- A **publication** takes a second turn, alone, across the moves that make a commit visible.
- A **read** takes the second turn, shared with every other read.

## Why

Each move is indivisible, so a reader can only land between the several moves of one commit. With reads
on the commit turn, point reads beside a commit stream over 50 000 entities took 6027 ms, against 474 ms
idle and 174 ms on Postgres.

## Consequences

- Reads of one directory run side by side. The second turn is the lock file `.apia.visible`.
- A commit takes both turns in a fixed order: its own first, the publication's within it.
- A specialised store reads inside the readers' turn, its streams up to their first entity
  ([ADR-0024](0024-a-specialised-store-streams-past-the-readers-turn.md)), so it is made in a publication its
  caller has resumed already: a resume inside the turn waits on that turn. `PublicationFinishingStoreTests` holds it.
- Ram keeps reads on the commit turn, since its writes are the moves themselves.
- `CommitVisibilityTests` holds all three backends to commit visibility.

## Considered Options

- An unguarded read — it lands between a commit's moves.
- One directory swapped by a symbolic link — symbolic links need privileges on Windows.
