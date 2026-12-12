---
status: accepted
---

# A memory takes the texts every backend keeps

A branch refuses to save an entity with a text that holds a NUL or half of a surrogate pair, with an
`InvalidOperationException` that names the entity and where in it the text stands. A condition asking with such a text
is refused as well, as a construct outside the language of
[ADR-0016](0016-a-condition-reaches-a-backend-as-members-and-values.md).

`TextVerifyingMemory` writes each saved entity as JSON into nothing, and its converters look at every text on the way,
the keys of a dictionary and a single character included. `ImprintedMemory` puts it around the memory of every backend.

## Why

Postgres' `jsonb` holds no NUL: the commit threw Marten's `MartenCommandException` about an aborted transaction, where
Ram and File kept the text. Half of a surrogate pair came back as another character from File and Postgres. Any client
that sends `\u0000` in a JSON string reaches the first.

The check costs 0,18 µs an entity with a text of 200 characters. On Ram a commit of one entity takes 5,0 µs with it and
4,4 µs without; on File and Postgres the runs show no difference.

## Consequences

- Ram asks of an entity what File and Postgres ask: a shape that System.Text.Json can write.
- A use case that takes texts from outside refuses these characters itself where it wants an outcome of its own.
- `TextTests` pins it on every backend.

## Considered Options

- Store the characters escaped: Marten translates conditions and warps read the tables, and both would meet the
  escaped texts.
- Check in each backend where it writes: Ram writes nothing, and would be the one that keeps such a text.
