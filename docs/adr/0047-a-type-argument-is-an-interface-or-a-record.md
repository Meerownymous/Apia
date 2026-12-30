---
status: accepted
---

# A type argument is an interface or a record

Amended by [ADR-0088](0088-a-query-without-values-names-itself.md): a class is allowed if it only serves as a name.

## Decision

A type argument is an interface or a record. A generic names an object by its interface, and data by its record. This
applies to every class of the code, including abstract ones. Classes from packages and from the SDK are allowed.
SNIP1019_ClassArgument enforces this in the build.

```csharp
var found = await recall.Entities<IBlob<Poster>>().Entity(posterId);   // was AsBlob<Poster>
await branch.Save<IBlob<Poster>>(new AsBlob<Poster>(poster, new GivenContent(picture)));
```

## Why

A class as a type argument ties the generic to one implementation. A blob read as `AsBlob<Poster>` could only be that
class, and the memory didn't recognize a decorated blob as a blob.

If a warp were made for the base class of a query, `AggregateQueryEnvelope<Post>`, it would answer every query of posts
([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A blob is saved, read, deleted and scoped as `IBlob<T>`.
- A scope is found by the type that a save names. If the compiler infers `AsBlob<T>`, no scope is found and the save is
  refused.
- If a query asks with no values, its warp is made for the empty `Terms`.
- `KeyedStagings` keeps its copies as a private delegate, and `Action<KeyedStagings>` is gone.
- Amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md): a blob is read as `IBlob<T>`.
