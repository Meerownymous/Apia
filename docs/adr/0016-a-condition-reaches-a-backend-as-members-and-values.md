---
status: accepted
---

# A backend gets a condition as members and values

Amended by [ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md): the store of each entity checks the
language, and an entity may allow unwarped filtering in its blueprint.

## Decision

This is the condition language of [ADR-0005](0005-every-backend-behaves-the-same.md). `AsRecall` prepares a condition
for a backend in two steps. A scope's condition goes the same way.

1. Every piece without parameters is evaluated, and the backend gets its value.
2. What is left must be in the language. Any other piece stops the read with a message that names it.

| Piece | In the language |
| --- | --- |
| Member | a member of the entity read |
| Comparison | `==`, `!=`, `<`, `<=`, `>`, `>=` |
| Logic | `&&`, `\|\|`, `!` |
| String | `Contains`, `StartsWith`, `EndsWith`, with values as arguments |
| Collection of values | `Contains` |
| Member array | `Any` alone, or with such a `Contains` on an item's `Guid` or `string` member |

## Why

We tried the set on a real Postgres. Marten refused `post.Content.Length`. It could only parse
`new[] {…}.Contains(post.AuthorId)` if the array was already evaluated. Ram and File answered both.

`Any` came with #63. Postgres gave a different answer for `==` on the time of an item, so it only compares keys.

`Any` alone finds an entity that stores a missing value as an empty array. A `byte[]` has no `Any`: Postgres
stores it as text.

## Consequences

- Times in a collection lose their zones, as single times do
  ([ADR-0015](0015-a-conditions-times-reach-a-backend-without-a-zone.md)).
- Npgsql refuses an array of an enum. So a Postgres store compares an enum member with each value of a collection.
- Each read evaluates values once.
- A value that contains a lambda, like `ids.First(id => id != Guid.Empty)`, is refused.
- If the rule of a scope is outside the language, `IScope.Condition` returns `None`, and `CanRead` applies the rule.

## Rejected

- Let the backend filter what it can translate, and filter the rest in process: it reads every entity of the kind. Entities
  can allow it ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).
