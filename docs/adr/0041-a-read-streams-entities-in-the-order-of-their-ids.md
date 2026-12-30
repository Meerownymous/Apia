---
status: accepted
---

# A read streams entities in the order of their ids

## Decision

`All` and `Matching` stream entities in ascending order of their ids, compared by their 32 hexadecimal digits. A
Postgres `uuid`, `Guid.CompareTo` and a File index use the same order.

- Ram sorts the entities at each read, after the conditions narrowed them.
- File merges the entities that its log saved into the sorted stream of its index.
- Postgres asks with `order by id`.
- A branch merges each staged save into the stored entities, at the place of its id.

## Why

Each backend had its own order. If a use case listed entities without sorting, its test was green on one backend and the
list was unsorted on another (#95). [ADR-0005](0005-every-backend-behaves-the-same.md) counts every difference as a
defect.

## Consequences

- A use case that shows a list in another order sorts it itself.
- If an application writes its own `IStore`, the store must yield entities in ascending order of their ids.
- An iterator yields right where it gets its elements. A join with only one `yield return` puts another stream between
  the source and the reader.

## Rejected

- `IEntities` documents that its reads have no order: a test would stay green because one backend happens to sort.
- The order of the first commit that saved an entity: every backend would have to keep a sequence for each entity.

## Measured

Medians of five reads in milliseconds, two runs each. 200 000 posts and 150 more in three commits. The branch stages 1
000:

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

- At 50 000 posts, Postgres reads `All` in 86–87 ms. It took 88–89 before.
- If Ram sorts with `OrderBy` before the conditions, `All` takes 115 ms and `Matching` 67 ms at 200 000.

Ways to join two sources that are sorted by id, on a busier machine, 200 000 posts, milliseconds:

| Shape | File `All` | File branch `All` | Postgres branch `All` |
| --- | --- | --- | --- |
| A queue, yielding in three places | 203–206 | 454–455 | 573–577 |
| An enumerator advanced by `for`, yielding in three places | 207–208 | 461–509 | 532–589 |
| One loop with one `yield return`, the join in its own object | 229–232 | 546–549 | 592–611 |
| One `yield return`, each entity through `SelectMany` | 304 | 702–746 | 679–704 |
