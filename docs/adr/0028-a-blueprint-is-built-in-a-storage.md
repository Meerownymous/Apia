---
status: accepted
---

# A blueprint is built in a storage

`Blueprint` lists the identities of a memory's types, free of any backend. `In(storage)` builds the memory:
`IStorage` has the one member `Memory(IIdentities)`, and `RamStorage`, `FileStorage` and `PostgresStorage`
implement it.

```csharp
IMemory memory = new Blueprint(
        new IdentityFor<Post>(post => post.PostId),
        new IdentityFor<User>(user => user.UserId))
    .In(new PostgresStorage(connection));
```

## Why

What a memory holds is the application's, and where it holds it changes between a test and production. The
two are named apart, so one blueprint serves every backend.

## Consequences

- Warps belong to the storage, since they carry its queries.
- `PostgresStorage` brings the settings of
  [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md), and `PostgresMemory` takes a
  connection string, a schema, identities and warps.
- Each `In` builds another memory. Memories of one directory or one schema share their entities; each memory
  of `RamStorage` starts empty. `RamStorageTests` names that.
- `Blueprint` is a singular name for a composition, where `IdentitiesWith` and its like are plural: it names
  what the application declares.
- `StorageTests` holds every backend to the same answers.

## Considered Options

- `In<PostgresMemory>()` — a type brings no connection string, and the repository forbids reflection.
