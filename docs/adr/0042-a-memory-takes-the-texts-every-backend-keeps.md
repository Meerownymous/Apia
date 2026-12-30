---
status: accepted
---

# A memory only takes texts that every backend can keep

## Decision

A branch refuses to save an entity if one of its texts contains a NUL or half of a surrogate pair. Its
`InvalidOperationException` names the entity and where in it the text is. A condition with such a text is refused too
([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)).

`TextVerifyingMemory` writes each saved entity as JSON and throws the output away. Its converters check every text on
the way. `ImprintedMemory` puts it around the memory of every backend.

## Why

Postgres' `jsonb` can't store a NUL. The commit threw Marten's `MartenCommandException`, while Ram and File kept the
text. Half of a surrogate pair came back from File and Postgres as another character. Any client can cause the first
case by sending `\u0000` in a JSON string.

## Consequences

- Ram needs the same from an entity as File and Postgres: a shape that System.Text.Json can write.
- The check covers the keys of a dictionary and single characters.
- If a use case wants its own outcome for these characters, it refuses them itself.
- `TextTests` checks this on every backend.

## Rejected

- Storing the characters escaped: Marten translates conditions and warps read the tables, and both would see the escaped
  texts.
- A check in each backend when it writes: Ram writes nothing and would keep such a text.

## Measured

- The check costs 0,18 µs per entity with a text of 200 characters.
- On Ram, a commit of one entity takes 5,0 µs with the check and 4,4 µs without.
- On File and Postgres, the runs show no difference.
