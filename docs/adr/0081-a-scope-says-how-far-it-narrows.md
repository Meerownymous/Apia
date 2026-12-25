---
status: accepted
---

# A scope says how far it narrows

Amended by [ADR-0082](0082-a-count-needs-no-warp-of-its-own.md): `PostgresRows<T>` replaces `AllPostgresRows<T>`.

Amends [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md) and
[ADR-0059](0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md).

## Decision

`IScope<T>.Condition()` answers a condition, `AllIncluded`, `NoneIncluded` or `None`. A warp in SQL reads from
`ScopedPostgresRows<T>`, the rows within the scope, which stand behind `from`:

```csharp
new PostgresNumber(
    documents,
    new ScopedPostgresRows<Follow>(documents, scopes),
    follows => $"select count(*)::int from {follows} f"
).Value()
```

`ScopeNarrowing<T>` answers a condition or `AllIncluded`. By it, the scoped rows are `PostgresRows<T>` or
`AllPostgresRows<T>`.

## Why

We do not want someone who writes a warp to read an expression tree. We want them to write it in SQL, also where a scope
narrows it.

## Consequences

- The author of a scope still writes a statement, or answers `None`.
- `post => true` written as a statement counts as narrowing. `UnrestrictedScope<T>` answers `AllIncluded`.
- Two scopes join by their answers. Where one includes nothing, both together include nothing.
- `PostgresRows<T>` refuses a condition outside the condition language, as a store does. A warp over such an entity
  narrows in C# by `IsInScope<T>`.
- The table of an entity exists once its rows are asked for, so a warp catches no missing table.
- Asking for the rows may take a connection from the pool. `PostgresNumber` opens its own after it, for first counts in
  parallel would wait for each other until they time out.

## Rejected

- The choice between the two rows in each warp: a wrong choice would read past the scope.
- `PostgresRows<T>` for every scope: a scope that includes everything would pay for the translation of a condition.
- A translation of our own from expression to SQL: Marten has one, and the stores read by it.

## Measured

Counts a second in the social network at 50 000 likes and 50 000 follows, one and eight at work. Release, Postgres 16 in
Docker on macOS, median of three rounds of 0.4 s, one run each.

| Postgres | One | Eight |
| --- | --- | --- |
| Likes, no scope | 75 → 2 227 | 142 → 5 459 |
| Likes, unrestricted scope | 68 → 2 261 | 154 → 5 816 |
| Likes, scope of one member | 74 → 1 495 | 110 → 3 491 |
| Followers, no scope | 72 → 2 105 | 155 → 5 766 |
| Followers, scope of one member | 61 → 3 863 | 144 → 14 793 |

The arrow leads from dade002d to this change, run one after the other. The warps now read the indexed column of
[ADR-0064](0064-an-indexed-member-has-a-column-on-postgres.md) as well, and the numbers hold both gains. RAM and File have
no warp here, and their numbers stay within the noise.
