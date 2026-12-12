---
status: accepted
---

# A read streams entities in the order of their ids

`All` and `Matching` stream entities ascending by id, as the 32 hexadecimal digits of the ids compare. This is the
order of a Postgres `uuid` and of `Guid.CompareTo`, and the order a File index keeps.

- Ram sorts the entities it holds at each read, after the conditions have narrowed them.
- File joins the entities its log saved into the stream of its index, which is sorted already.
- Postgres asks with `order by id`.
- A branch merges each staged save into the stored entities at the place of its id. Every layer above the store hands
  the stream on as it comes.

## Why

Each backend answered in an order of its own: Ram in the order of its dictionary, File in index order with the log's
entities behind, Postgres in the order of its rows. A use case that listed without sorting was green on one backend and
showed its author an unsorted list on another (#95). [ADR-0005](0005-every-backend-behaves-the-same.md) counts every
divergence as a defect and rejected documented per-backend guarantees, so a documented "no order" was ruled out.

Medians of five reads, milliseconds, two runs each, 200 000 posts and 150 more in three commits, a branch staging
1 000:

| Backend | Read | Before | After |
| --- | --- | --- | --- |
| Ram | `All` | 20–21 | 40–42 |
| | `Matching`, a tenth | 6–7 | 12–20 |
| | branch `All` | 144–145 | 160–212 |
| File | `All` | 108–112 | 108–110 |
| | `Matching`, a tenth | 110–115 | 110–111 |
| | branch `All` | 249–269 | 235–240 |
| Postgres | `All` | 160–189 | 226–328 |
| | `Matching`, a tenth | 33–34 | 28–36 |
| | branch `All` | 318–372 | 321–391 |

At 50 000 posts Postgres reads `All` in 86–87 ms against 88–89. Ram first sorted with `OrderBy` before narrowing:
`All` took 115 ms and `Matching` 67 ms at 200 000; sorting the ids as one array, after the conditions, halved it.

File and a branch each join two id-ordered sources: a stream, and a queue of what the log or the staging holds. Each
yields from the queue while its front goes first, then the stream's entity, then what the queue has left. The shapes of
the join, measured on a busier machine, 200 000 posts, milliseconds:

| Shape | File `All` | File branch `All` | Postgres branch `All` |
| --- | --- | --- | --- |
| A queue, yielding in three places | 203–206 | 454–455 | 573–577 |
| An enumerator advanced by `for`, yielding in three places | 207–208 | 461–509 | 532–589 |
| One loop with one `yield return`, the join an object of its own | 229–232 | 546–549 | 592–611 |
| One `yield return`, each entity through `SelectMany` | 304 | 702–746 | 679–704 |

One `yield return` puts a further stream between the source and the reader, or one for each entity, so an iterator yields
where its elements come from.

## Consequences

- A use case that shows a list in another order sorts it itself, and a test that holds a list to an order holds the
  same order on every backend.
- A read of many entities on Postgres pays for its `order by`: 226–328 ms against 160–189 for 200 000 rows.
- Ram sorts at every read of several entities.
- An `IStore` an application writes yields ascending by id, the order a branch above it merges in.
- Closes a divergence under [ADR-0005](0005-every-backend-behaves-the-same.md).

## Considered Options

- `IEntities` documents that its reads have no order — ADR-0005 rejected documented per-backend guarantees, and a test
  green by the accident of one backend's order stayed green there alone.
- The order of the first commit that saved an entity — every backend would keep a sequence beside each entity.
