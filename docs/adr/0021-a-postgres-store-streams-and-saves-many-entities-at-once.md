---
status: accepted
---

# A Postgres store streams its reads and saves many entities at once

`PostgresStore` hands out `All` and `Matching` row by row through Marten's `ToAsyncEnumerable`. From 64
saves on, a write queues one statement per thousand entities that runs Marten's own upsert function over
`unnest`, so every column is written as Marten writes it. A type whose upsert function takes more than
the document, or a type held per tenant, keeps the session's path. The store takes the type's
`IIdentity`, as the Ram and File stores do, to name each entity's id. Amended by
[ADR-0030](0030-a-bulk-save-reads-each-row-back-by-index.md): a write of 64 or more saves has the function
read each row back by index.

## Why

A single read or commit already costs what raw Npgsql costs: Docker on macOS makes each round trip take
about 200 µs, and Apia adds no round trip to a point read. The gaps were a commit of many entities and a
read that held every entity before handing out the first. Marten's `UnitOfWork.Add` runs `List.RemoveAll`
over every queued operation on each `Store`, so a session storing n documents spends time quadratic in n.

Postgres 16 in Docker on macOS, one thread, `Post` documents. Raw Npgsql runs the statements Apia sends.
A point read and a commit of one entity take the same path before and after this change:

| Operation | Raw Npgsql | Apia |
| --- | --- | --- |
| Point reads a second | 4 388 | 4 357 |
| Read, then commit, a second | 1 219 | 887 |

Many entities, before at `main` 791b5eb, after with this change:

| Operation | Raw Npgsql | Apia before | Apia after |
| --- | --- | --- | --- |
| One commit of 1 000 posts | 54 ms | 38 ms | 13 ms |
| One commit of 5 000 posts | 84 ms | 243 ms | 37 ms |
| One commit of 20 000 posts | 195 ms | 1 771 ms | 176 ms |
| One commit of 50 000 posts | 433 ms | 3 744 ms | 365 ms |
| First of 50 000 posts from `All()` | | 111 ms | 3 ms |

The performance review measured the heap halfway through `All()` over 50 000 posts: it grew 19,5 MB
before and 2,7 MB after.

`Max Auto Prepare=32` in the connection string raised Apia's point reads to 4 970 a second (+14 %) and
its read-then-commit to 936 a second (+6 %). The README recommends it. Amended by
[ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory composed from a
connection string sets it.

## Consequences

- `ChunkUpsert` queues the statement of upserts as an operation of its own, so Marten steps past the rows it
  answers with. Queued as plain SQL, it left them to the next check of reads, and a commit that saved 64 or
  more entities of one type ahead of a writing on a read of another threw `IndexOutOfRangeException`.
  `MemoryTests` holds on every backend that such a commit writes both, and answers Stale for a moved read.
- Removals are set-based too, from 16 of a type on:
  [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md).
- `PostgresStoreTests` holds that a commit of a thousand posts sends one upsert statement, that it names
  each document's type as Marten does, and that `All` and `Matching` read one entity before handing out
  the first. The first and the last two fail against 791b5eb.
- `MemoryTests` holds on every backend that a commit of 1 500 posts stores every one, and that a commit
  of a hundred rewrites each and makes an earlier read of one of them stale.
- `PostgresStore`, `PostgresStores`, `PostgresEntities`, `PostgresEntitiesByType`, `PostgresCommitStep` and
  `PatientCommitStep` take the memory's identities.
- A write of 64 or more saves asks `pg_proc` for the upsert function's signature: one round trip more.
- A Marten version that changes the plain upsert signature sends every write down the session's path,
  which is correct and slower.
- Read, then commit, stays 27 % behind raw Npgsql: the commit asks the versions it read in a statement of
  its own. Folding that check into the write batch gained 28 % on raw Npgsql and changes `IStore`; it is
  left for its own change. Amended by
  [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md), which sends the check in the write batch.

## Considered Options

- Read the id through Marten's internal `IMartenSession.StorageFor<T>()` — a cast to Marten's
  implementation, where the identity is already the library's own way to name an id.
- Marten's `BulkInsertAsync` — it writes outside the session's transaction, so a bulk save would land
  before the commit decides.
- Lower the threshold to one save — a small commit, the common one, keeps the session's path and every
  Marten feature on it.
