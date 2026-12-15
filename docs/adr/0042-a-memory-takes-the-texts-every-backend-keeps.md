---
status: accepted
---

# A memory takes the texts every backend keeps

## Decision

A branch refuses to save an entity with a text that holds a NUL or half of a surrogate pair. Its
`InvalidOperationException` names the entity and where in it the text stands. A condition that asks with such a text is
refused as well ([ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md)).

`TextVerifyingMemory` writes each saved entity as JSON into nothing, and its converters look at every text.
`ImprintedMemory` puts it around the memory of every backend.

## Why

Postgres' `jsonb` holds no NUL. The commit threw Marten's `MartenCommandException`, where Ram and File kept the text.
Half of a surrogate pair came back as another character from File and Postgres. Any client that sends `\u0000` in a
JSON string reaches the first.

## Consequences

- Ram asks of an entity what File and Postgres ask: a shape that System.Text.Json can write.
- The check covers the keys of a dictionary and a single character.
- A use case that wants an outcome of its own refuses these characters itself.
- `TextTests` holds it on every backend.

## Rejected

- The characters stored escaped: Marten translates conditions and warps read the tables, and both meet the escaped
  texts.
- A check in each backend where it writes: Ram writes nothing and would keep such a text.

## Measured

- The check costs 0,18 µs an entity with a text of 200 characters.
- On Ram a commit of one entity takes 5,0 µs with it and 4,4 µs without.
- On File and Postgres the runs show no difference.
