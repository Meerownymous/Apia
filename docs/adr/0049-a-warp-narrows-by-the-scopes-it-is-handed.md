---
status: accepted
---

# A warp narrows by the scopes it is given

## Decision

A warp is given the scopes it must answer within. It narrows every entity that it reads past its recall by the condition
of its scope. This includes its results, and it happens before any limit. Its author applies the scopes, by convention.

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

A warp in SQL reads from `ScopedPostgresRows<T>` ([ADR-0081](0081-a-scope-says-how-far-it-narrows.md)).

A warp runs within every scope above it, also in a branch. Two scopes over one entity become one that includes only what
both include.

## Why

A warp reads directly from the storage, where no scope sees its reads. If it leaks an entity, somebody sees what they
must not see.

## Consequences

- If the rule of a scope is outside the condition language, the warp gets a scope that includes no entity, and the query
  answers.
- If a warp forgets to ask for the scopes of an entity, it reads past them. `AnswerVerifyingWarps` finds this in a test.

## Rejected

- The warp states what it bypasses: a scope would switch it off for everything it covers.
- The scope filters a warp's results: a warp with a limit returns fewer than its query.
- Scopes that throw if they have no condition: a warp may already have returned a part of its answer.
- The warp reads everything and its answer is dropped: 983 against 379 ms on Postgres at 50 000 posts.
- Backends that give a warp one entity at a time: SQL in a string can still read everything.

## Measured

Operations a second at 5 000 posts, one at a time, Release, Postgres 16 in Docker on macOS, one run each. The scope is
one author's posts. The warps read the whole memory, so they are no faster than the query.

| Case | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads within a scope | 500 000 → 666 667 | 19 608 → 20 408 | 3 929 → 4 158 |
| A count through its warp within a scope | 2 703 → 2 703 | 67 → 73 | 243 → 258 |
| All posts through the warp, memory built from a branch | 3 125 → 2 703 | 90 → 92 | 182 → 180 |
| All posts through the warp, scoped twice | 2 326 → 1 887 | 90 → 90 | 168 → 164 |
| Commits of one post within a scope | 100 000 → 100 000 | 244 → 242 | 1 136 → 1 124 |

The arrow goes from fdc04e5e to this change. We timed RAM in whole milliseconds, so its spread is noise. A memory scoped
twice now joins both conditions, which makes RAM a fifth slower.

### Within a scope

Operations a second at 50 000 posts, eight at once, Release, Postgres 16 in Docker on macOS, one run:

| | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads | 401 597 | 22 883 | 10 919 |
| Point reads within a scope | 560 986 | 23 169 | 10 459 |
| Commits of one post | 74 070 | 230 | 2 617 |
| Commits of one post within a scope | 50 517 | 217 | 1 962 |
| A count through its warp | | | 3 669 |
| A count through its warp within a scope | | | 3 940 |

The scoped commits ran after the others, so the memory had more posts by then.

- On Ram, a check of `CanRead` takes 70 ns. The first one of a fresh scope takes 2.5 µs.
- On Postgres, a thousand saves of unread entities commit in 0.6 s with a scope, and in 0.02 s without.
