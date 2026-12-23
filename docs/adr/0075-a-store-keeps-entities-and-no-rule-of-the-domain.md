---
status: accepted
---

# A store keeps entities and no rule of the domain

Amends [ADR-0008](0008-four-seams-one-transaction.md): a hot counter is counted from its facts.

## Decision

A store of one entity decides where and how its entities are kept. It derives nothing from them. A count, a sum or
any other answer of the domain is a query, and a warp answers it from the stored facts.

```sql
-- The store keeps each like. The warp counts them in the database.
select count(*)::int from mt_doc_like_664886e3 where (data ->> 'PostId')::uuid = @post
```

## Why

We want every rule of the domain in one place, the use cases and their queries. If a store also kept a like count, a
new rule for likes would change the query and the store. A test alone would notice the one we forgot.

We do not want a hot counter back in the database. A count kept in one row for each post is changed by every like of
that post, so concurrent likes compete for it again.

## Consequences

- `LikeCountingStore` is gone from `examples/SocialNetwork`. `CountQuery`
  counts the stored likes ([ADR-0082](0082-a-count-needs-no-warp-of-its-own.md)).
- A count over many facts costs a read of their index on each query.
- A store of our own still keeps an entity in another place, such as an audit table or another system.

## Rejected

- A sum the store keeps beside the facts: the rule of the count stands twice, once in the query and once in the store.
- A commutative write on the branch: [.out-of-scope/commutative-write.md](../../.out-of-scope/commutative-write.md).
