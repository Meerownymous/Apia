---
status: accepted
---

# A point read costs the index and the entity

A read of one id on the file backend deserialised the whole of its type's file to answer. Measured over
fifty thousand stored posts of two hundred and eighty characters, two hundred point reads cost 10 699 ms
with the directory idle, where Postgres answered the same two hundred in 51 ms and Ram in under a
millisecond. The cost grew with everything else stored under the type, on the commonest read there is,
and no decision had ever chosen that: ADR-0009 and ADR-0011 priced what a read *waits* for and left what
it *reads* as it found it.

We decided that a point read costs the type's index and the one entity's own bytes, and nothing that
belongs to the other entities. The type's file carries that index at its head:

- a first line of ten digits saying how many entities the file holds;
- one line per entity, all of the same width and sorted by id, naming the id, the version it is stored
  at, the offset its own bytes begin at and how many of them there are;
- then the entities, one JSON object per line, in the index's order.

Fixed width and sorted is the whole mechanism. A read seeks to the middle line of the index, compares
ids, and halves, so it reads about seventeen lines of ninety-seven bytes over fifty thousand entities
and then the one entity. A comparison by version — what a commit asks `Versions` for — is answered from
the index alone and reads no entity at all.

Nothing is held between reads. That is what keeps ADR-0011 untouched: a read takes the publication's
turn, shared with every other read, and a publication moving a new file over this one has no cache to
invalidate, here or in another process over the same directory.

## What was measured

Four shapes, priced at the same fifty thousand stored posts before any of them was built. Milliseconds,
sequential, warm:

| Shape | 200 point reads | 50 reads beside 50 commits | `All()` | commit touching 1 |
| --- | --- | --- | --- | --- |
| One JSON document per type (as it stood) | 9764 | 6129 | 59 | 70 |
| The same, parsed once and held, a stamp file saying whether it still holds | 3 | 3714 | 59 | 70 |
| A file per entity, the id in its name | 39 | 253 | 4974 | 5 |
| Entities over 256 files, a hash of the id choosing one | 62 | 254 | 69 | 6 |
| One file, an index at its head | 8 | 3017 | 78 | 107 |

The index is the only shape whose point read stops growing with the type: two hundred reads cost 8 ms
over fifty thousand stored entities and 6 ms over five hundred thousand, where the sharded shape stays
linear in a two-hundred-and-fifty-sixth of what is stored and the held parse pays the whole parse again
after every commit — which is why the held parse wins the idle column and loses the one beside commits.

## Considered Options

- **A parse held per type, invalidated by the publication that moves a file over it.** Rejected on the
  measurement above: a reader beside a stream of commits is the workload that made this finding, and
  every publication invalidates the parse, so it bought a halving where the index buys two orders of
  magnitude. It also holds a whole entity type in memory, which is what the Ram backend is for.
- **A file per entity, the id in its name.** Rejected: it answers a point read in 39 ms and a write of
  one entity in 5 ms, and it makes `All()` eighty-four times dearer — fifty thousand file opens against
  one. A backend whose aggregate queries collapse to buy its point reads trades one bottleneck for
  another.
- **The entities over a fixed number of files per type, a hash of the id choosing one.** Rejected
  although it reads well in every column: what it chooses is a constant, and the cost it leaves still
  grows with what is stored, divided by that constant. The question this answers is what a point read
  costs, and its answer, "a two-hundred-and-fifty-sixth of everything", is that same cost at a smaller
  scale.
- **Keeping the type in one JSON document and seeking inside it.** Rejected: an offset into a JSON
  document is only meaningful to something that has parsed the document, which is the cost being
  removed. One object per line is what makes an offset enough.

## Consequences

A point read of a file memory now costs 12 ms per two hundred reads over fifty thousand stored entities
against 10 699 ms, and the file backend answers them faster than Postgres does (51 ms), because it
reaches no network. A commit comparing fifty ids its branch read costs 198 ms against 2770 ms, as
`Versions` reads index lines rather than every entity.

What it costs is paid where the whole type is read anyway. `All()` over fifty thousand entities costs
90 ms against 57 ms, and a scoped or conditioned read over all of them the same, because fifty thousand
one-line parses cost more than one parse of one document. A commit writing fifty thousand entities costs
127 ms against 103 ms, for sorting the ids and writing the index. Both were measured; neither grows worse
than linearly with what is stored.

The file a type is stored in is no longer a JSON document, and is named `<Type>.entities` rather than
`<Type>.json` to say so. Its entities are still JSON, one readable object per line. A directory an
earlier version of this backend wrote is refused rather than read as empty and written over:
`IndexedEntityFile` throws where it finds `<Type>.json` beside no `<Type>.entities`, and names both.

Ram and Postgres are untouched: neither ever read more than the entity asked for.
`tests/Apia.Tests/Cost/PointReadTests.cs` holds the decision to a count rather than a clock — one point
read parses one entity, whether the type's file holds one or a thousand — and it also holds the file to
answering for one id while another entity's stored bytes are unparseable, which is what fails against a
backend that reads the whole file to answer.
