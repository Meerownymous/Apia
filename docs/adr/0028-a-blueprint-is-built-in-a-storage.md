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
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): `PostgresMemory` also
  takes a connection string, a schema, identities and warps. `PostgresStorage` brings its settings.
- One identity answers differently: a blueprint holding a hand-written `IIdentity<T>` saves that type on Ram
  and File, and a `PostgresStorage` memory refuses the commit, as ADR-0027 states.
- Each `In` builds another memory, and on Postgres a pool of its own: build one per process. Memories of one
  directory or one schema share their entities.
- A defect of the file backend, older than this composition: a memory idle while another memory of its
  directory merges the log twice answers `Committed` for commits nobody can read. Keep one memory per
  directory until it is mended. Each memory of `RamStorage` starts empty, which
  `RamStorageTests` names and which amends [ADR-0005](0005-every-backend-behaves-the-same.md).
- `Blueprint` is a singular name for a composition, where `IdentitiesWith` and its like are plural: it names
  what the application declares.
- `StorageTests` holds every backend to the same answers.

## Considered Options

- `In<PostgresMemory>()` — a type brings no connection string, and the repository forbids reflection.
