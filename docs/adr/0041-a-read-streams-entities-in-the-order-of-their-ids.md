---
status: accepted
---

# A read streams entities in the order of their ids

## Decision

`All` and `Matching` stream entities ascending by id, as the 32 hexadecimal digits of the ids compare. This is the
order of a Postgres `uuid`, of `Guid.CompareTo` and of a File index.

- Ram sorts the entities at each read, after the conditions narrowed them.
- File joins the entities its log saved into the sorted stream of its index.
- Postgres asks with `order by id`.
- A branch merges each staged save into the stored entities at the place of its id.

## Why

Each backend answered in an order of its own. A use case that listed without sorting was green on one backend and
unsorted on another (#95). [ADR-0005](0005-every-backend-behaves-the-same.md) counts every divergence as a defect.

## Consequences

- A use case that shows a list in another order sorts it itself.
- An `IStore` an application writes yields ascending by id.
- An iterator yields where its elements come from. A join with one `yield return` puts a further stream between the
  source and the reader.

## Rejected

- `IEntities` documents that its reads have no order: a test stays green by the accident of one backend's order.
- The order of the first commit that saved an entity: every backend keeps a sequence beside each entity.

## Measured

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

- At 50 000 posts Postgres reads `All` in 86–87 ms, 88–89 before.
- Ram sorting with `OrderBy` ahead of the conditions: `All` 115 ms, `Matching` 67 ms at 200 000.

The shapes of the join of two id-ordered sources, on a busier machine, 200 000 posts, milliseconds:

| Shape | File `All` | File branch `All` | Postgres branch `All` |
| --- | --- | --- | --- |
| A queue, yielding in three places | 203–206 | 454–455 | 573–577 |
| An enumerator advanced by `for`, yielding in three places | 207–208 | 461–509 | 532–589 |
| One loop with one `yield return`, the join an object of its own | 229–232 | 546–549 | 592–611 |
| One `yield return`, each entity through `SelectMany` | 304 | 702–746 | 679–704 |
