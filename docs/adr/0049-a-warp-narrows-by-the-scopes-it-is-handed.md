---
status: accepted
---

# A warp narrows by the scopes it is handed

Amended by [ADR-0080](0080-a-scope-says-how-far-it-narrows.md): a warp may ask `ScopeNarrowing<T>`
and read the rows in SQL.

## Decision

A warp is handed the scopes it answers within. It narrows every entity it reads past its recall by the condition of
its scope, its results included, ahead of any limit. Its author applies them, by convention.

```csharp
public sealed class DocumentPostCountWarp(IDocumentStore documents) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
    {
        await using var session = documents.QuerySession();
        return await session.Query<Post>()
            .Where(
                new IsInScope<Post>(scopes)
                    .Statement()
            ).CountAsync(post => post.AuthorId == terms.AuthorId);
    }
);
```

`Bypasses` leaves the warps, the queries and `IWarps`.

## Why

A warp behind a scope was switched off wherever it read a scoped entity past its recall. A use case run for its owner
lost every warp over what the owner owns.

## Consequences

- Where a scope keeps its rule outside the condition language, the warp gets a scope that includes no entity, and the
  query answers.
- A warp that forgets to ask the scopes of an entity reads it past every scope. `AnswerVerifyingWarps` finds it in a
  test.
- Supersedes [ADR-0006](0006-scopes-hold-for-warps.md) and
  [ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md). Amends
  [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md),
  [ADR-0044](0044-warps-and-added-stores-come-with-a-connection-string.md) and
  [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md).

## Rejected

- The warp states what it bypasses (ADR-0018): a scoped memory keeps no warp for what its scopes cover.
- The scope filters a warp's results one by one (ADR-0006): a limited warp answers with fewer than its query.
- Scopes that throw where one states no condition: a streaming warp may have answered in part.
- The warp reads all and its answer is dropped: 983 against 379 ms on Postgres at 50 000 posts.
