---
status: accepted
---

# A store keeps entities and no domain rules

Amends [ADR-0008](0008-four-seams-one-transaction.md): a hot counter is now counted from its facts.

## Decision

The store of an entity decides where and how its entities are kept. It derives nothing from them. A count, a sum or any
other answer about the domain is a query, and a warp answers it from the stored facts.

```sql
-- The store keeps each like. The warp counts them in the database.
select count(*)::int from mt_doc_like_664886e3 where (data ->> 'PostId')::uuid = @post
```

## Why

We want every domain rule in one place: the use cases and their queries. If a store also kept a like count, a new rule
for likes would change both the query and the store. If we forgot one of them, only a test would notice.

A stored count would also bring the hot counter back into the database. Every like of a post would change the same row,
so likes at the same time would compete for it again.

## Consequences

- `LikeCountingStore` is gone from `examples/SocialNetwork`. `CountQuery` counts the stored likes
  ([ADR-0082](0082-a-count-needs-no-warp-of-its-own.md)).
- Each query that counts many facts has to read their index.
- You can still write your own store to keep an entity somewhere else, such as in an audit table or another system.

## Rejected

- A store that keeps a sum next to the facts: the rule for the count would exist twice, in the query and in the store.
- A commutative write on the branch: [.out-of-scope/commutative-write.md](../../.out-of-scope/commutative-write.md).
