---
status: accepted
---

# A path is escaped in the lines of a publication

## Decision

On the file backend one format writes every line of the commit log, the publication record and the list of waiting
steps.

- A field may hold any text. Tabs and line breaks in it are escaped.
- A line that names no change or step throws `InvalidOperationException`. A complete record that an earlier run left
  is read whole before its first move, and it stays where it is.
- An incomplete record is discarded.

This amends [ADR-0019](0019-a-file-commit-appends-what-it-changed.md) and
[ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md).

## Why

We do not want a commit to answer `Committed` while its entities are gone. A tab in the path of the directory split
a line into too many fields, and the reader skipped it. A carriage return lost each merge.

## Consequences

- A directory under a usual path opens as before, and its lines keep their bytes.
- A directory whose path has a tab, a newline or U+001B, written by an earlier version, is not supported. What it lost is not restored.
- A commit reads the list of waiting steps first. A damaged list throws, and nothing of the commit is stored.
- After a carriage return in the path, the list of an earlier version is damaged: reads go on, and commits throw.

## Rejected

- JSON lines: every directory written so far would need a second reader.
- A backslash or a percent sign as the escape: paths of today hold both.
- A refusal of such paths: they are valid on Linux and macOS.

## Format

- A tab stands between two fields, and a newline ends a line.
- The escape is the control character U+001B, followed by a letter: `e` for itself, `t` for a tab, `n` for a newline,
  `r` for a carriage return.

## Measured

Every second of 50 000 posts deleted in one commit, so 25 000 erasures go into the record. Release, macOS, 20 runs
each, median: 213 ms before, 230 ms after. Commits a second at 1, 8 and 64 writers stay as they were.
