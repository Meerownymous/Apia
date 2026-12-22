---
status: accepted
---

# A scope says how far it narrows

Amends [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md) and
[ADR-0059](0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md).

## Decision

`IScope<T>.Condition()` answers a condition, `AllIncluded`, `NoneIncluded` or `None`. A warp asks `ScopeNarrowing<T>`,
which answers a condition or `AllIncluded`:

```csharp
new ScopeNarrowing<Follow>(scopes)
    .Condition()
    .Match(
        followInScope => Count(new PostgresRows<Follow>(documents, followInScope)),
        _ => Count(new AllPostgresRows<Follow>(documents))
    )
```

`PostgresRows<T>` gives the rows that meet a condition as SQL, to stand behind `from`.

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

## Rejected

- `PostgresRows<T>` for every scope: a scope that includes everything would pay for a translation.
- A translation of our own from expression to SQL: Marten has one, and the stores read by it.
