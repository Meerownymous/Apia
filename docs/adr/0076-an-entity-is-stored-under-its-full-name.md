---
status: accepted
---

# An entity is stored under its full name

## Decision

File and Postgres store an entity under a name made of its full name: namespace, name and generic arguments, as
`Type.ToString()` spells them.

- File names its files and its log entries by the full name.
- Postgres names a table by the short name and a digest of the full name. This holds for a memory composed from a
  connection string.
- A file of an earlier version throws `InvalidOperationException` and stays where it is.

This amends [ADR-0019](0019-a-file-commit-appends-what-it-changed.md),
[ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) and
[ADR-0055](0055-a-flushed-file-commit-settles-what-its-log-replaced.md).

## Why

We do not want `Sales.Customer` to overwrite `Shipping.Customer`. On File both shared their files and their log
entries. On Postgres, Marten threw `AmbiguousDocumentTypeAliasesException` where Ram stored both.

## Consequences

- An entity that moves to another namespace is a new entity to File and Postgres.
- A warp in SQL asks its Marten store for the table: `documents.Options.Schema.For<Like>()`.
- Postgres leaves the tables of earlier versions unread.
- An application that hands over its own Marten store names the tables itself.
- Two full names that differ in capitals alone share their files on a disk that ignores capitals.

## Rejected

- The full name in the table: Postgres keeps 63 letters of a name.
- A digest only where two names meet: a second entity would rename the table of the first.
- The assembly in the name: an entity that moves to another project would lose what is stored.
- The ending `.index` kept: `User.index` of an earlier version and of a `User` without a namespace look alike.

## Format

- `<Full name>.ids`: the index, which was `<Entity>.index`.
- `<Full name>.<generation>.bodies` and `<Full name>.<generation>.reading`: as before, under the full name.
- A frame of the log starts with `H`. A log with a frame that starts with `F` or `G` is refused.
- `mt_doc_<alias>_<digest>`: the alias that Marten gives, cut behind 39 letters, and the first eight digits of the
  SHA-256 of the full name.
- The name of an index longer than 63 letters is cut behind 54, and a digest of the whole name follows.
