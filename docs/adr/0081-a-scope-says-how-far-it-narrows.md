---
status: accepted
---

# A scope says how far it narrows

Amended by [ADR-0082](0082-a-count-needs-no-warp-of-its-own.md): `PostgresRows<T>` replaces `AllPostgresRows<T>`.

Amends [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md) and
[ADR-0059](0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md).

## Decision

`IScope<T>.Condition()` returns a condition, `AllIncluded`, `NoneIncluded` or `None`. A warp in SQL reads from
`ScopedPostgresRows<T>`. These are the rows within the scope, and you put them after `from`:

```csharp
new PostgresNumber(
    documents,
    new ScopedPostgresRows<Follow>(documents, scopes),
    follows => $"select count(*)::int from {follows} f"
).Value()
```

`ScopeNarrowing<T>` returns a condition or `AllIncluded`. Depending on that, the scoped rows are `PostgresRows<T>` or
`AllPostgresRows<T>`.

## Why

Nobody should have to read an expression tree to write a warp. SQL should be enough, even with a scope.

## Consequences

- The author of a scope still writes a statement, or returns `None`.
- `post => true` written as a statement counts as narrowing. `UnrestrictedScope<T>` returns `AllIncluded`.
- Two scopes are joined by what they return. If one includes nothing, both together include nothing.
- `PostgresRows<T>` refuses a condition outside the condition language, as a store does. A warp over such an entity
  narrows in C# with `IsInScope<T>`.
- Asking for the rows creates the table of an entity, so a warp doesn't handle a missing table.
- Asking for the rows may take a connection from the pool. `PostgresNumber` only opens its own afterwards. Otherwise
  first counts in parallel would wait for each other until they time out.

## Rejected

- Each warp chooses between the two kinds of rows: with a wrong choice, it would read past the scope.
- `PostgresRows<T>` for every scope: a scope that includes everything would pay for the translation of a condition.
- Our own translation from expression to SQL: Marten has one, and the stores use it to read.

## Measured

Counts a second in the social network with 50 000 likes and 50 000 follows, with one and eight workers. Release,
Postgres 16 in Docker on macOS, median of three rounds of 0.4 s, one run each.

| Postgres | One | Eight |
| --- | --- | --- |
| Likes, no scope | 75 → 2 227 | 142 → 5 459 |
| Likes, unrestricted scope | 68 → 2 261 | 154 → 5 816 |
| Likes, scope of one member | 74 → 1 495 | 110 → 3 491 |
| Followers, no scope | 72 → 2 105 | 155 → 5 766 |
| Followers, scope of one member | 61 → 3 863 | 144 → 14 793 |

The arrow goes from dade002d to this change, and the two ran one after the other. The warps now also read the indexed
column of [ADR-0064](0064-an-indexed-member-has-a-column-on-postgres.md), so the numbers include both gains. RAM and
File have no warp here, and their numbers stay within the noise.
