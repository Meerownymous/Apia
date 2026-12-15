---
status: superseded by [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md)
---

# A blueprint is built in a storage

Superseded by [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md).

## Decision

`Blueprint` lists the identities of a memory, free of any backend. `In(storage)` builds the memory. `IStorage` has one
member, `Memory(IIdentities)`. `RamStorage`, `FileStorage` and `PostgresStorage` implement it.

```csharp
IMemory memory = new Blueprint(
        new EntityIdentities<Post>(post => post.PostId),
        new EntityIdentities<User>(user => user.UserId))
    .In(new PostgresStorage(connection));
```

## Why

What a memory holds belongs to the application. Where it holds it changes between a test and production. One blueprint
serves every backend.

## Consequences

- Warps belong to the storage, for they hold its queries.
- A hand-written `IIdentity<T>` saves on Ram and File. A `PostgresStorage` memory refuses the commit
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- Each `In` builds another memory, and on Postgres a pool of its own. A process builds one.
- Memories of one directory or one schema share their entities. Each memory of `RamStorage` starts empty.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): `PostgresMemory` also takes a
  connection string, a schema, identities and warps.
- Amends [ADR-0005](0005-every-backend-behaves-the-same.md).

## Rejected

- `In<PostgresMemory>()`: a class name brings no connection string, and the repository forbids reflection.
