---
status: accepted
---

# A type argument is an interface or a record

A class of the code, abstract or not, never stands as a type argument. Where a generic type or method names an
object, it names the interface the object is learned by; where it names data, the record. The classes of packages and
of the SDK pass. APIA1019 holds the build to it.

```csharp
var found = await recall.Entity<IBlob<Poster>>(posterId);   // where AsBlob<Poster> stood
await branch.Save<IBlob<Poster>>(new AsBlob<Poster>(poster, new GivenContent(picture)));
```

## Why

A class as a type argument ties the generic to one implementation. A blob read as `AsBlob<Poster>` could only ever be
that class, and a decorated blob, a `BlobEnvelope`, was no blob to the memory. A warp made for the base class of a
query, `AggregateWarpEnvelope<AggregateQueryEnvelope<Post>, Post>`, would answer every query of posts
([ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md)).

## Consequences

- A blob is saved, read, deleted and scoped as `IBlob<T>`. A scope is found by the type a save names, so a save of a
  blob names `IBlob<T>`: one inferred as `AsBlob<T>` finds no scope and is refused.
- A warp of a query that asks with no values is made for its empty `Terms`, no longer for the query class.
- `KeyedStagings` keeps its copies as a private delegate in place of `Action<KeyedStagings>`. The test of untyped
  parameters leaves delegates out, whose `BeginInvoke` takes an object because the compiler writes it so.
- This amends [ADR-0025](0025-a-blob-streams-its-own-raw-data.md): a blob is read as `IBlob<T>`.
