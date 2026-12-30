---
status: superseded by [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md)
---

# A blueprint is built in a storage

Superseded by [ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md).

## Decision

`Blueprint` lists the identities of a memory and knows nothing about a backend. `In(storage)` builds the memory.
`IStorage` has one member, `Memory(IIdentities)`. `RamStorage`, `FileStorage` and `PostgresStorage` implement it.

```csharp
IMemory memory = new Blueprint(
        new EntityIdentities<Post>(post => post.PostId),
        new EntityIdentities<User>(user => user.UserId))
    .In(new PostgresStorage(connection));
```

## Why

The application decides what a memory stores. Where it stores it is different in a test and in production. One blueprint
works for every backend.

## Consequences

- Warps belong to the storage, because they contain its queries.
- Ram and File save an entity with a hand-written `IIdentity<T>`. A `PostgresStorage` memory refuses the commit
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- Each `In` builds another memory, and on Postgres its own pool. So a process should build only one.
- Memories of the same directory or schema share their entities. Each memory of `RamStorage` starts empty.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): `PostgresMemory` also takes a
  connection string, a schema, identities and warps.
- Amends [ADR-0005](0005-every-backend-behaves-the-same.md).

## Rejected

- `In<PostgresMemory>()`: a class name contains no connection string, and the repository forbids reflection.
