---
status: accepted
---

# A condition reaches a backend as members and values

Amended by [ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md): the store of each entity checks the
language, and an entity may allow unwarped filtering in its blueprint.

## Decision

This is the condition language of [ADR-0005](0005-every-backend-behaves-the-same.md). A condition reaches a backend
in two steps, in `AsRecall`. A scope's condition goes the same way.

1. Every piece free of parameters is evaluated and reaches the backend as its value.
2. The language is read off what is left. Any other piece stops the read with a message that names it.

| Piece | In the language |
| --- | --- |
| Member | a member of the entity read |
| Comparison | `==`, `!=`, `<`, `<=`, `>`, `>=` |
| Logic | `&&`, `\|\|`, `!` |
| String | `Contains`, `StartsWith`, `EndsWith`, with value arguments |
| Collection of values | `Contains` |
| Member array | `Any`, asking such a `Contains` of an item's `Guid` or `string` member |

## Why

A real Postgres picked the set. Marten refused `post.Content.Length`. It parsed `new[] {…}.Contains(post.AuthorId)`
only as an evaluated array. Ram and File answered both.

`Any` came with #63. Postgres answered an `==` on an item's time differently, so items are asked for a key alone.

## Consequences

- A collection of times loses its zones as a single time does
  ([ADR-0015](0015-a-conditions-times-reach-a-backend-without-a-zone.md)).
- Npgsql refuses an array of an enum. A Postgres store asks an enum member for each value of a collection.
- Values are evaluated once per read.
- A value with a lambda inside, like `ids.First(id => id != Guid.Empty)`, is refused.
- A scope whose rule is outside the language answers `None` to `IScope.Condition`. `Includes` applies the rule.

## Rejected

- Push the translatable part down and filter the rest in process: it reads every entity of the kind. An entity chooses it
  in its blueprint ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).
