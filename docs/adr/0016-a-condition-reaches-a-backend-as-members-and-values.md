---
status: accepted
---

# A backend gets a condition as members and values

## Decision

This is the condition language of [ADR-0005](0005-every-backend-behaves-the-same.md). A condition is prepared in two
steps, and so is that of a scope.

1. Every piece without parameters is evaluated, and the backend gets its value. A time becomes its clock time, without
   its kind.
2. What is left must be in the language. For any other piece, the store of the entity stops the read with a message that
   names it.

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

Postgres gave a different answer for `==` on the time of an item in `Any`, so it only compares keys.

Npgsql refuses to compare a UTC `DateTime` with Marten's `timestamp without time zone`. Ram and File ignore the kind, so
every backend does.

## Consequences

- A `byte[]` has no `Any`: Postgres stores it as text.
- Npgsql refuses an array of an enum, so each value is compared.
- Values are evaluated once per read: `DateTime.UtcNow` is the same for every entity.
- A value with a lambda is refused.
- If the rule of a scope is outside, `CanRead` applies it.

## Rejected

- Filtering the rest in process: it reads every entity of the kind. An entity can allow it
  ([ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md)).
- Refusing a UTC time: it is the normal way to write an instant in .NET.
- Storing `DateTimeOffset`, or configuring Marten: the entities and the store belong to the use case.
