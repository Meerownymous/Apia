---
status: accepted
---

# A warp narrows by the scopes it is handed

A warp is handed the scopes it answers within and narrows every entity it reads past its recall by the condition of
its scope, its results included and ahead of any limit. Its author applies them, by convention:

```csharp
public interface IAggregateWarp<in TTerms, T>
{
    IAsyncEnumerable<T> Results(TTerms terms, IRecall recall, IScopes scopes);
}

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

`Bypasses` leaves the warps, the queries and `IWarps`; each warp interface keeps the one method that answers. What it
did is done by the scopes a warp asks, since a warp asks them for every entity it reads:

- `ScopedWarps` hands the warp its scopes behind the ones it is asked within. For an entity whose scope keeps its rule
  outside the condition language, the warp is handed a scope that includes no entity, so it reads none of them, and
  the query's own answer stands in place of the warp's.
- `WarpedMemory` hands a branch's warps scopes that note each entity asked for and read it once through the branch's
  recall under the id of all zeroes, so the question rests on its revisions
  ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)). A memory's own recall asks no question and reads
  nothing more.
- `MemberNotingWarps` hands scopes that note the id member and the index members of each entity asked for
  ([ADR-0044](0044-warps-and-added-stores-come-with-a-connection-string.md)).
- `AnswerVerifyingWarps` hands scopes that note each entity asked for, and fails where the query reads an entity that
  the warp neither reads through its recall nor asks its scopes for.

Supersedes [ADR-0006](0006-scopes-hold-for-warps.md) and [ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md).

## Why

A warp behind a scope was switched off wherever it read a scoped entity past its recall. A use case run for its owner,
in a memory scoped to that owner, lost every warp that read what the owner owns, and the warps were written for those
reads. A warp handed the scopes stays as fast within them as outside.

The author already had to name every entity a warp reads, in its `Bypasses`. Asking the scopes for it, with the
condition that comes back, is the same convention in the place it is used, and an interface of one method wears an
envelope of one lambda.

## Considered Options

- The warp states what it bypasses and the query answers within those scopes (ADR-0018) — a scoped memory keeps no warp
  for what its scopes cover.
- The scope filters a warp's results one by one (ADR-0006) — a warp that limits its read answers with fewer than its
  query, and an entity that is no result passes unfiltered.
- A scopes object that throws where a scope states no condition, caught by `ScopedWarps` — an exception carries the
  choice, and a warp that streams may have answered in part when it throws.
- The warp reads with a condition that holds for every entity where the scope states none, and its answer is dropped
  — the first form of this decision. It read the whole of the entity for nothing: 2 to 4 times the query's own read on
  every backend, 983 against 379 ms on Postgres at 50 000 posts.

## Consequences

- A warp that forgets to ask the scopes of an entity reads it past every scope and changes unnoticed in a branch.
  `AnswerVerifyingWarps` finds it on the data a test reaches, as it found a forgotten entity in `Bypasses`.
- Behind a scope that keeps its rule outside the condition language, the warp runs its statement over no entity, and
  the query answers. A scope over details states its condition, so a warp reading blobs by their details keeps its
  speed.
- An aggregate warp's results are gathered ahead of the choice between its answer and the query's.
- Amends [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md),
  [ADR-0044](0044-warps-and-added-stores-come-with-a-connection-string.md) and
  [ADR-0046](0046-a-warp-is-made-for-the-terms-of-its-query.md).
