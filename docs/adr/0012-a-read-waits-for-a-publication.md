---
status: accepted
---

# A read waits for a publication

ADR-0009 made a commit's comparison and its write one step, and in process it is the memory's turn that
makes the step indivisible. Reads took that same turn, which is how a read was kept from falling between
the writes of one commit and seeing one entity type changed and another not. On the file backend that
turn is held across everything a commit does: the serialising of every entity type it touches, the flush
of each of those files to disk, the recording of the moves, and the moves themselves. A read beside a
stream of commits paid for all of it. Measured over fifty thousand stored entities, point reads beside a
commit stream cost 6027 ms against 474 ms with the directory idle — 12.7× — and against 174 ms on
Postgres, 35×.

Only the moves need a read kept out. A type's file is replaced by a move, which is indivisible to a
reader by itself; what a reader can land inside is the run of a commit's several moves, one per entity
type, between which it could see one type changed and another not. We decided that a read waits for
those moves alone:

- A **commit** takes the directory's turn, alone, across its comparison and its write, exactly as
  ADR-0009 says. No read touches that turn.
- A **publication** takes a turn of its own, alone, across the moves it makes visible and across
  finishing moves an earlier run recorded and left behind.
- A **read** takes that same second turn, together with every other read: any number of reads hold it at
  once and none waits for another.

Guardrail 1 of ADR-0004 and the one step of ADR-0009 are untouched, because nothing a read does writes.
What ADR-0009's consequences said about reads taking the commits' turn in process is amended by this:
on the file backend they take the publication's turn instead. `CommitVisibilityTests` is what holds all
three backends to the promise this preserves, and it fails against a file backend whose moves a read can
fall between.

## Considered Options

- **Leave reads on the commit turn.** Rejected: it is the measured cost above, and nothing about a
  read needs the serialising or the flush it waits for.
- **Take no turn for a read at all.** Rejected, and `CommitVisibilityTests` is why: a reader that reads
  one type and then another falls between a commit's moves, and the file backend would answer from half
  a commit where Ram and Postgres do not, which ADR-0005 counts a defect.
- **Make a commit's whole publication one indivisible move**, by writing every entity type into one
  generation directory and swapping a symbolic link over it. Rejected for now: it is the only shape in
  which a read needs no turn whatever, but an atomic swap of a directory has no portable form — a
  symbolic link needs privileges on Windows and no rename of a directory over a non-empty one succeeds.
- **Serialise outside the turn and take it only to compare and publish**, re-serialising where another
  commit published in between. Rejected: under a stream of commits the re-serialising is unbounded, and
  the cost it moves is the cost it repeats.

## Consequences

Reads of one file directory no longer wait for each other at all, where before they took the commit turn
one at a time. A read now takes a second lock file, `.apia.visible`, for as long as it parses a type's
file, which costs it an open and a close it did not pay before. A publication takes that file alone, so
a read still waits for the moves of a commit. A commit now takes both lock files, always in the same
order — the commit's turn first, the publication's within it — so neither waits on the other. Ram keeps
its reads on the commits' turn: the writes a Ram commit makes are the moves themselves.

What a read *reads* is priced separately, and was still the whole of its type's file when this was
decided — see docs/adr/0013-a-point-read-costs-the-index-and-the-entity.md, which keeps the turn this
ADR gives a read and holds nothing between reads for that turn to have to invalidate.
