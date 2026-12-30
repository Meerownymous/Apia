# A commutative write

A branch stages saves and deletes. It cannot stage a change that adds to a stored value, such as raising a counter by one.

## Why this is out of scope

We want one way to write. If there were an increment next to `Save`, every use case that changes a number would have to
choose between the two. The wrong choice breaks a rule: an increment reads nothing, so it cannot keep a stock from
falling below zero. For this reason, [ADR-0008](../docs/adr/0008-four-seams-one-transaction.md) rejects a write seam for
hot counters.

We model a hot counter as separate facts. Each like is an entity, and its count is a projection answered through a
warp:

```csharp
// Everybody who likes the post saves their own fact.
await branch.Save(new Like(likeId, memberId, postId));

// The count is a projection.
await recall.Projection(new CountQuery<Like>(like => like.PostId == postId));
```

The facts also tell us what a bare count cannot: whether Ada already liked the post, and which like she takes back.

An increment would not even avoid the conflict. On Postgres, two increments of one row in serializable transactions
conflict too. For a counter that never goes stale, we would have to spread its count over many rows, hidden from the use
case.

We don't keep a count in the store either. A store keeps entities and no rule of the domain
([ADR-0075](../docs/adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

`IBranch` already has five members, and an interface may have five at most.

## Measured

Likes a second on Postgres, from the README:

| Writers | 1 | 8 | 64 |
|---|---|---|---|
| All change the one post | 622 | 316 | 27 |
| Each saves a fact | 419 | 1 843 | 1 880 |

At 64 writers on the one post, 98 of 100 commits were `Stale`. As facts, no commit was `Stale`.

## Prior requests

- #90: "Decide whether a branch may stage a commutative change"
