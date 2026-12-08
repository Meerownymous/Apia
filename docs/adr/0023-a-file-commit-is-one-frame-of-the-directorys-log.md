---
status: accepted
---

# A file commit is one frame of the directory's log

A File commit appends one frame to the directory's log, `.apia.<generation>.log`, and flushes it to the disk
once. The frame holds the commit's sequence, every entity it saved with its bytes, every id it removed, the
steps that wait on readers, and the first half of a SHA-256 over all of it. A frame counts once it stands
whole and its checksum holds; only the last frame of a log can be cut short, so a reader asks the checksum
of the last frame alone. A read takes the log together with the type's index under the readers' turn: an id
the log names answers from the log, every other id from the index, and `All()` streams the index and then
what the log saved for the type. Every memory keeps what it read of the log and reads on from where it
stopped.

Once the log holds more than 256 changed entities or a mebibyte, the commit that would outgrow it merges the
log and its own changes into the index and bodies of each type, as [ADR-0019](0019-a-file-commit-appends-what-it-changed.md)
writes them, and starts the log of the next generation, empty. The merge goes out as a publication record,
so it stays all or nothing across types and a run that finds the record finishes it. The old log goes once
no stream reads it, which streams show by a mark of their own, `.apia.<generation>.reading`. Old logs go
oldest first, and one the system keeps holds every newer one back. A memory therefore holds the newest log
while its own stands without a successor, and one that finds its log gone looks the newest up among the
directory's files.

What a frame replaced or deleted is overwritten without a flush, after every point read of an earlier state
has ended. The log names those erasures until the merge, which flushes the bodies they lie in; a memory that
starts afresh carries out every erasure of the log again, which leaves the same bytes. An erasure that still
waits for a stream when the log is merged moves into the record and from there into `.apia.deferred`.

This amends ADR-0019: a commit writes the index and bodies only when it merges the log, the index of two
levels named there is the index and the log, and the generation of a state is the sequence of the last
commit that changed its type.

## Why

A one-entity commit of ADR-0019 cost 12–30 ms, and its flushes to the disk took most of it. On macOS .NET
flushes with `F_FULLFSYNC`, which took 4,0 ms for 300 bytes on the machine measured, against 0,02 ms for the
write alone. An update flushed four times: the appended bodies, the index, the record and the erasure; an
insert three times. Copying the index added 17–21 ms at 200 000 entities. A log answers both: one flush per
commit, and the index copied once per merge.

Posts of about 240 bytes, three alternating runs of the code before (PR #103, ee1d212) and after, both built
in Release, each in a process of its own that ran every path once on a small memory first; 300 commits per
figure, so each figure holds one merge; milliseconds:

| Entities | Update one, median | Update one, p99 | Insert one, median | Seeding them in one commit | 200 point reads | `All()` |
| --- | --- | --- | --- | --- | --- | --- |
| 1 000, before | 16,9–17,2 | 52–54 | 13,0–13,7 | 15–17 | 29–31 | 9 |
| 1 000, after | 4,0–4,1 | 6–8 | 4,1–4,9 | 21–31 | 28–31 | 8 |
| 50 000, before | 19,4–20,0 | 26–79 | 16,0–17,0 | 88–115 | 23–35 | 82–86 |
| 50 000, after | 3,9–4,0 | 6–9 | 4,0 | 193–198 | 24–35 | 63–81 |
| 200 000, before | 30,0–30,7 | 41–43 | 26,3–27,2 | 359–425 | 26–36 | 242–293 |
| 200 000, after | 3,6–4,0 | 6–9 | 3,9–4,1 | 635–736 | 32–34 | 241–264 |

Eight commits at once on 1 000 posts, five seconds, three alternating runs: 54–58 commits a second before,
217–244 after, one flush each.

A commit now costs its one flush, however large its type. The seeding column measures the JIT as much as the
code: the warm-up's 600 commits each run the whole write path of the code before, which the runtime then
compiles fully, where the code after merges once every 256 changes and seeds with code that still carries the
probes of dynamic PGO. With `DOTNET_TieredPGO=0`, three alternating runs seeded 200 000 in 367–418 ms before
and in 322–328 ms after. `MethodImplOptions.AggressiveOptimization` on the merge's methods took 5 % off,
since it reaches neither the state machines of async methods nor lambdas, and stays out of the code. Four seedings of 200 000 in
one process took 313–631 ms before and 332–668 ms after; the disk sets much of the spread. Point reads and
`All()` stay within the runs' spread.

## Consequences

- A one-entity commit costs one flush to the disk, whatever the size of its type. On macOS .NET flushes
  with `F_FULLFSYNC`, about 4 ms on the machine measured, and that flush is now the cost of a commit.
- Every 256 changed entities, or every mebibyte of log, one commit also merges the log: it costs what a commit
  of ADR-0019 cost, the copy of the index included, plus the flush of the empty next log.
- A commit of more than 256 entities goes straight to the merge, so seeding writes each body once.
- A read opens the log's directory entry beside the index: it asks whether a next log exists, whether the
  current one stands and how long it is, and reads only frames it has not read yet.
- A memory whose log is gone lists the directory to find the newest: once after standing idle through two
  merges or more, and on every read of a directory that has no log yet, until its first commit. A listing took
  9 µs in a directory of five files, beside a point read of 60 µs.
- The order of deletion holds where every process over a directory runs a version that keeps it. An earlier
  one deletes newer logs first and writes on to a log it fell behind on.
- A memory holds what the log says of every type, at most 256 entities and their places.
- A frame's erasures reach the disk with the merge or a later flush of the same file. Until then the log
  names them, and a memory that starts afresh carries them out again.
- The checksum is asked of the last frame alone. A frame whose bytes an erasure has overwritten is never
  the last one, since the erasure follows a later frame.
- `FileCommitLogTests` holds a frame cut short, or one whose checksum fails, to counting for nothing, and
  a commit of one entity to leaving the index as it stands.
- The bytes of a type now lie in the log as well, so `FileMemoryTests` looks for a trace in every file of the
  directory.
- A reader's mark names the directory of its type, so an erasure in a store of its own folder waits for
  the readers there.

## Considered Options

- Fewer flushes inside the shape of ADR-0019 — the bodies, the index and the record each need a flush of their
  own before the record may name them, so three remain, about 12 ms.
- Flushing with `fsync` alone, as SQLite does on macOS unless `fullfsync` is set — 0,1–2 ms a commit, and a
  commit acknowledged before a power cut can be gone after it. .NET offers no such flush; it would need
  P/Invoke.
- Commits that share one flush — eight commits at once reach 217–244 a second, one flush each. Sharing a
  flush needs commits to wait for each other inside the turn, which the one commit step of
  [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md) gives each commit alone.
- Keeping the whole index in memory, keyed by its generation — a read would skip the binary search, at the
  price of the index in every memory over the directory; the search costs a few microseconds per read
  already.
