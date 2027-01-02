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

## Why

Under its short name, `Sales.Customer` overwrites `Shipping.Customer` on File. On Postgres, Marten throws
`AmbiguousDocumentTypeAliasesException`, while Ram stores both.

## Consequences

- If an entity moves to another namespace, it is a new entity to File and Postgres.
- A warp in SQL asks its Marten store for the table: `documents.Options.Schema.For<Like>()`.

- An application with its own Marten store names the tables itself.
- File fails if a name is longer than the disk allows.
- Full names that only differ in capitals share files on a disk that ignores capitals.

## Rejected

- The full name as the table name: Postgres only keeps 63 bytes.
- A digest only if names clash: a second entity would rename the first table.
- The assembly in the name: an entity that moves to another project would lose its data.
- Keeping the ending `.index`: `User.index` could come from an earlier version or from a `User` without a namespace.

## Format

- `<Full name>.ids`: the index.
- `<Full name>.<generation>.bodies` and `<Full name>.<generation>.reading`: the entities and the marks of their readers
  ([ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md)).
- A frame of the log starts with `H`. If the first frame of a log starts with `F` or `G`, the log is refused.
- `mt_doc_<alias>_<digest>`: the alias that Marten gives, cut after 39 letters, and the first eight digits of the
  SHA-256 of the full name.
- Weasel shortens the name of a long index.
