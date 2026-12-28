---
status: accepted
---

# A type argument is an interface or a record

Amended by [ADR-0088](0088-a-query-without-values-names-itself.md): a class may stand where it serves as a name alone.

## Decision

A type argument is an interface or a record. A generic names an object by its interface and data by its record. This
holds for every class of the code, abstract ones included. The classes of packages and of the SDK pass.
SNIP1019_ClassArgument holds the build to it.

```csharp
var found = await recall.Entities<IBlob<Poster>>().Entity(posterId);   // where AsBlob<Poster> stood
await branch.Save<IBlob<Poster>>(new AsBlob<Poster>(poster, new GivenContent(picture)));
```

## Why

A class as a type argument ties the generic to one implementation. A blob read as `AsBlob<Poster>` could only be that
class, and a decorated blob was no blob to the memory.

A warp made for the base class of a query, `AggregateQueryEnvelope<Post>`, would answer every query of posts
([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A blob is saved, read, deleted and scoped as `IBlob<T>`.
- A scope is found by the entity a save names. A save inferred as `AsBlob<T>` finds no scope and is refused.
- A warp of a query that asks with no values is made for its empty `Terms`.
- `KeyedStagings` keeps its copies as a private delegate, and `Action<KeyedStagings>` goes.
- Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md): a blob is read as `IBlob<T>`.
