# A commutative write

A branch stages saves and deletes. It stages no change that adds to a stored value, such as a counter that grows by one.

## Why this is out of scope

We want one way to write. With an increment beside `Save`, every use case that changes a number chooses between the
two. A wrong choice drops a rule: an increment reads nothing, so it cannot keep a stock from falling below zero.
[ADR-0008](../docs/adr/0008-four-seams-one-transaction.md) rejects a write seam for hot
counters for this reason.

We model a hot counter as facts of its own. Each like is an entity, and its count is a projection answered through a
warp:

```csharp
// Everybody who likes the post saves a fact of their own.
await branch.Save(new Like(likeId, memberId, postId));

// The count is a projection.
await recall.Projection(new CountQuery<Like>(like => like.PostId == postId));
```

The facts answer what a bare count cannot: whether Ada liked the post already, and which like she takes back.

On Postgres, two increments of one row in serializable transactions refuse each other too. A counter that never
goes stale would need its count spread over many rows below the use case.

A count kept in the store is out as well. A store keeps entities and no rule of the domain
([ADR-0075](../docs/adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

`IBranch` has five members, and five is the limit of an interface.

## Measured

Likes a second on Postgres, from the README:

| Writers | 1 | 8 | 64 |
|---|---|---|---|
| All change the one post | 622 | 316 | 27 |
| Each saves a fact | 419 | 1 843 | 1 880 |

At 64 writers on the one post, 98 of 100 commits were `Stale`. As facts, no commit was `Stale`.

## Prior requests

- #90: "Decide whether a branch may stage a commutative change"
