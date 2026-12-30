---
status: accepted
---

# A path is escaped in the lines of a publication

## Decision

On the file backend, the commit log, the publication record and the list of waiting steps share one line format.

- A field may contain any text. Tabs and line breaks in it are escaped.
- A line that names no change or step throws `InvalidOperationException`. A complete record from an earlier run is read
  whole before its first move, and stays where it is.
- An incomplete record is discarded.

This amends [ADR-0019](0019-a-file-commit-appends-what-it-changed.md) and
[ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md).

## Why

A commit could answer `Committed` although its entities were gone. If the path of the directory had a tab, a line was
split into too many fields, and the reader skipped it. If the path had a carriage return, every merge was lost.

## Consequences

- A directory with a usual path opens as before, and its lines keep their bytes.
- A directory is not supported if its path has a tab, a newline or U+001B and an earlier version wrote it. What it lost
  is not restored.
- A commit reads the list of waiting steps first. If the list is damaged, the commit throws and stores nothing.
- If the path has a carriage return, the list of an earlier version is damaged: reads still work, and commits throw.

## Rejected

- JSON lines: we would need a second reader for every directory written so far.
- A backslash or a percent sign as the escape: existing paths contain both.
- Refusing such paths: they are valid on Linux and macOS.

## Format

- A tab separates two fields, and a newline ends a line.
- The escape is the control character U+001B, followed by a letter: `e` for itself, `t` for a tab, `n` for a newline,
  `r` for a carriage return.

## Measured

One commit deleted every second one of 50 000 posts, so 25 000 erasures go into the record. Release, macOS, 20 runs
each, median: 213 ms before, 230 ms after. Commits a second at 1, 8 and 64 writers didn't change.
