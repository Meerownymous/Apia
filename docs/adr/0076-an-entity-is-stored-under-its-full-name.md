---
status: accepted
---

# An entity is stored under its full name

## Decision

File and Postgres store an entity under a name made from its full name: namespace, name and generic arguments, as
`Type.ToString()` writes them.

- File uses the full name for its files and its log entries.
- Postgres names a table by the short name and a digest of the full name. This applies to a memory composed from a
  connection string.
- A file of an earlier version throws `InvalidOperationException` and stays where it is.

This amends [ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md),
[ADR-0019](0019-a-file-commit-appends-what-it-changed.md),
[ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) and
[ADR-0055](0055-a-flushed-file-commit-settles-what-its-log-replaced.md).

## Why

`Sales.Customer` could overwrite `Shipping.Customer`. On File, both used the same files and log entries. On Postgres,
Marten threw `AmbiguousDocumentTypeAliasesException`, but Ram stored both.

## Consequences

- If an entity moves to another namespace, it is a new entity to File and Postgres.
- A warp in SQL asks its Marten store for the table: `documents.Options.Schema.For<Like>()`.
- Postgres doesn't read the tables of earlier versions.
- An application with its own Marten store names the tables itself.
- File fails if a name is longer than the disk allows.
- Full names that only differ in capitals share files on a disk that ignores capitals.

## Rejected

- The full name as the table name: Postgres only keeps 63 bytes.
- A digest only if names clash: a second entity would rename the first table.
- The assembly in the name: an entity that moves to another project would lose its data.
- Keeping the ending `.index`: `User.index` could come from an earlier version or from a `User` without a namespace.

## Format

- `<Full name>.ids`: the index, which was `<Entity>.index`.
- `<Full name>.<generation>.bodies` and `<Full name>.<generation>.reading`: as before, under the full name.
- A frame of the log starts with `H`. If the first frame of a log starts with `F` or `G`, the log is refused.
- `mt_doc_<alias>_<digest>`: the alias that Marten gives, cut after 39 letters, and the first eight digits of the
  SHA-256 of the full name.
- Weasel shortens the name of a long index.
