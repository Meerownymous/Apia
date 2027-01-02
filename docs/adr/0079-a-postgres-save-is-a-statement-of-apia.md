---
status: accepted
---

# Apia saves to Postgres with its own statement

## Decision

`DirectUpsertOperation` saves entities with `insert … on conflict do update`. It fills each column from the entity, with
the value that Marten would write. 64 saves or more go out in statements of a thousand entities.

Marten's upsert function only saves if `IsUpsertedDirectly` does not hold, for example:

- Marten compares a version or a revision,
- a time, an enum or a collection has its own column,
- the table has more Marten columns, such as headers.

Marten also saves if the session has a listener. A plain bulk save skips the listener.

`All` and `Matching` stream row by row through Marten's `ToAsyncEnumerable`.

## Why

Marten's function reads each row back. Postgres treats that read as a conflict, so it refuses commits even if each one
saves different entities.

Marten's `UnitOfWork.Add` goes through every queued operation, so the time to store n documents grows quadratically.

## Consequences

- Apia names the columns that Marten fills. A new version of Marten may add one, so the tests named `AsMartenWrites`
  compare the rows.
- If a bulk save fails, its connection keeps its prepared statements.
- With foreign keys, Marten sorts a batch and puts deletions first. If a commit moves entities away from a removed one,
  it fails.

## Rejected

- The statement only for soft deleted entities: eight writers would save all other entities at half the speed.
- Marten's `BulkInsertAsync`: it writes outside the session's transaction, before the commit has decided.
- The id from Marten's internal `StorageFor<T>()`: we would have to cast to Marten's implementation.

## Measured

"Before" is Marten's own function.

Commits a second on Postgres 16, Release, pool of 12, 10 000 posts, median of three runs of 1.2 seconds.

| Commit | Writers | Before | After | Soft deleted, before | After |
| --- | --- | --- | --- | --- | --- |
| Save one new | 1 | 2 565 | 2 540 | 3 005 | 2 951 |
| | 8 | 4 409 | 10 176 | 5 155 | 10 567 |
| | 64 | 4 630 | 11 182 | 5 056 | 11 466 |
| Read, save one | 1 | 1 649 | 1 637 | 1 658 | 1 636 |
| | 8 | 3 934 | 3 915 | 3 918 | 3 984 |
| | 64 | 5 445 | 5 289 | 5 418 | 5 212 |
| Save 1 000 | 1 | 99 | 157 | 88 | 142 |

### Many entities at once

These figures come from Marten's function over `unnest`, a thousand entities a statement.

Postgres 16 in Docker on macOS, one thread, `Post` documents. A round trip takes about 200 µs. Raw Npgsql runs the same
statements that Apia sends.

| Operation | Raw Npgsql | Apia |
| --- | --- | --- |
| Point reads a second | 4 388 | 4 357 |
| Read, then commit, a second | 1 219 | 887 |

Before is `main` at 791b5eb:

| Operation | Raw Npgsql | Apia before | Apia after |
| --- | --- | --- | --- |
| One commit of 1 000 posts | 54 ms | 38 ms | 13 ms |
| One commit of 5 000 posts | 84 ms | 243 ms | 37 ms |
| One commit of 20 000 posts | 195 ms | 1 771 ms | 176 ms |
| One commit of 50 000 posts | 433 ms | 3 744 ms | 365 ms |
| First of 50 000 posts from `All()` | | 111 ms | 3 ms |

- Heap growth halfway through `All()` over 50 000 posts: 19,5 MB before, 2,7 MB after.
- `Max Auto Prepare=32`, the default of a memory from a connection string: 4 970 point reads a second (+14 %), 936
  read-then-commits a second (+6 %).
- Read, then commit, was 27 % slower than raw Npgsql while the commit asked for the versions in a separate statement.
