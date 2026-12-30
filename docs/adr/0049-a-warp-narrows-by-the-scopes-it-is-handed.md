---
status: accepted
---

# A warp narrows by the scopes it is given

Amended by [ADR-0081](0081-a-scope-says-how-far-it-narrows.md): a warp in SQL reads from `ScopedPostgresRows<T>`.

## Decision

A warp is given the scopes it must answer within. It narrows every entity that it reads past its recall by the condition
of its scope. This includes its results, and it happens before any limit. The author of the warp applies the scopes, by
convention.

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

`Bypasses` is removed from the warps, the queries and `IWarps`.

## Why

If a warp read a scoped entity past its recall, a scope switched it off. When a use case ran for an owner, it lost every
warp over the things that the owner owns.

## Consequences

- If the rule of a scope is outside the condition language, the warp gets a scope that includes no entity, and the query
  answers.
- If a warp forgets to ask for the scopes of an entity, it reads that entity past every scope. `AnswerVerifyingWarps`
  finds this in a test.
- Supersedes [ADR-0006](0006-scopes-hold-for-warps.md) and [ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md).
  Amends [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md),
  [ADR-0044](0044-warps-and-added-stores-come-with-a-connection-string.md) and
  [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md).

## Rejected

- The warp states what it bypasses (ADR-0018): a scoped memory couldn't use a warp for anything its scopes cover.
- The scope filters a warp's results one by one (ADR-0006): a warp with a limit returns fewer results than its query.
- Scopes that throw if they have no condition: a streaming warp may already have returned a part of its answer.
- The warp reads everything and its answer is dropped: 983 against 379 ms on Postgres at 50 000 posts.
