---
status: accepted
---

# An entity allows unwarped filtering in its blueprint

Amends [ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md).

## Decision

By default, the store of each entity refuses a condition outside the condition language. `EntityBlueprint` puts a
`ConditionVerifyingStore` beneath its features.

An entity may allow unwarped filtering in its blueprint:

```csharp
new EntityBlueprint<Post>(post => post.PostId)
    .AllowingUnwarpedFiltering()
```

Its store splits each condition at the top-level `&&`, reads by the parts in the language and tests the rest in the app.
If no part is in the language, it reads all entities.

## Why

For some entities, an app prefers a slow answer to a refusal. Reading all posts costs as much as several reads by
author.

## Consequences

- `AsRecall` and `QuestionNotingRecall` evaluate values and check nothing.
- A memory, a branch and a repeated question use the same store.
- The refusal suggests `.AllowingUnwarpedFiltering()` as well as a warp.
- A scope whose condition is `None` still filters by `CanRead` on every memory.
- What a feature stores, such as a blob's location, is read unchecked.

## Rejected

- A function in the constructor of each backend: three memories get another parameter, and all entities share one rule.
- An object around the conditions of one read: a new interface, and it needs the store decorator anyway.
- A decorator around all entities of a memory: again one rule for every entity.
- The word sifting: people with English as a second language rarely know it.
- `.AllowingSlowFiltering()`: on File, a read by author costs the same as reading all.
- Interpreting the tested part: 50 000 posts take 4.5 ms, compared to 0.06 ms compiled.

## Measured

50 000 posts, Release, medians of 11 reads in milliseconds, three runs:

| Read | Ram | File | Postgres |
| --- | --- | --- | --- |
| by the author, 1 000 posts, translated | 4.4–4.6 | 21–56 | 12–14 |
| by the author and the length, the length filtered | 0.6–0.7 | 21–47 | 13.4–13.6 |
| by the length alone, all read and filtered | 11.8–12.1 | 23–32 | 45 |
| all | 6.8–6.9 | 20–22 | 35–43 |
| all, filtered by the caller | 9.3 | 22 | 44 |

- On Postgres, the first full reads after a bulk insert take 89–91 ms, because the database sets its hint bits.
- The default path, before and after: by author on Ram 4.5 and 4.5, on Postgres 13.2 and 13.3–14.6. A point read on
  Postgres 0.27 and 0.29–0.31.
- Compiling the tested part takes 14–18 µs per read, interpreting it 6–12 µs.
