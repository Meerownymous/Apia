# Performance review

The repo's profile for the `performance-review` skill.

Every structural change is measured on Ram, File and Postgres, before and after, and then optimised as far as the
numbers carry. A review runs in a few minutes, for twenty minutes of measuring is too long.

## Backends

| Backend | Infrastructure | Start | Skip signal |
|---|---|---|---|
| Ram (`FreshRamMemories`, `PostStoreRamMemories`) | none | — | — |
| File (`FreshFileMemories`, `PostStoreFileMemories`) | a temp directory | — | — |
| Postgres (`FreshPostgresMemories`, `PostStorePostgresMemories`) | Postgres 16, container `apia-pg` | From the Terminal panel: `colima start`, then `docker start apia-pg`; the `docker run` in [build-and-test.md](build-and-test.md) only where the container is missing. Set `APIA_POSTGRES_CONNECTION`. | `Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set…`; a full run reports `Skipped: 0` |

The `WithPostStore` row of each backend keeps `Post` in a store of its own: it measures the store seam of
ADR-0008 on every backend.

## Seams

[ADR-0008](../adr/0008-four-seams-one-transaction.md):

> "Parts are replaceable at four seams: the backend of the whole memory; the store of one entity type,
> composable on every backend; a query, through an override; the scope."

A write seam does not exist:

> "A hot counter is a projection over facts. A warp counts the facts."

A store keeps no rule of the domain, such as a count it derives
([ADR-0075](../adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

A finding that asks for a new way to write names ADR-0008 as the decision it contradicts.

## Priced-in costs

Report these as confirmations, or as regressions against their bound.

- **[ADR-0004](../adr/0004-commit-protects-query-decisions-by-answer-comparison.md), Consequences**
  "Commits competing for the same entity types run one after another." / "A commit costs the questions it
  asks again." — bound: guardrail 4, a question is asked again only for types written since it was first
  asked.
- **[ADR-0009](../adr/0009-the-one-commit-step-is-the-mediums-own.md), Consequences** "Ram and File
  commits wait for each other whatever types they touch" — bound: on Ram a read takes
  no turn of the commits ([ADR-0056](../adr/0056-a-ram-read-goes-on-in-the-state-it-began-with.md)).
- **[ADR-0012](../adr/0012-a-read-waits-for-a-publication.md), Why** point reads beside a commit stream on
  File took 6027 ms against 474 ms idle before the change — bound: File reads wait for a publication alone
  and run side by side.
- **[ADR-0055](../adr/0055-a-flushed-file-commit-settles-what-its-log-replaced.md), Measured** File commits a
  second — bound: 238 / 1 216 / 2 684 at 1 / 8 / 64 writers, 646 beside 8 point readers, 248 beside 8 counts. A flush is
  4 ms. Two memories over one directory commit 43 a second beside readers.
- **[ADR-0056](../adr/0056-a-ram-read-goes-on-in-the-state-it-began-with.md), Measured** Ram — bound: 79 212 /
  90 481 / 83 282 commits a second at 1 / 8 / 64 writers, 10 734 565 point reads for 8 readers, 36 421 commits beside
  8 counts.
- **[ADR-0057](../adr/0057-a-postgres-commit-goes-out-with-its-batch.md), Measured** a Postgres commit is one round
  trip — bound: 1 248 / 3 884 / 3 412 commits a second at 1 / 8 / 64 writers.
- **[ADR-0013](../adr/0013-a-point-read-costs-the-index-and-the-entity.md), What was measured** "A point
  read costs the index and the entity" — bound: 200 point reads take 8 ms at 50 000 entities and 6 ms at
  500 000; a commit comparing 50 ids takes 198 ms; `All()` stays linear.
- **[ADR-0017](../adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md), Why** "A turn
  wider than the pool collapses" — bound: pool of 40, turn width 40 commits 1 672 a second, width 20
  commits 1 808, unbounded 23,9.
- **[ADR-0021](../adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md), Why** "Read,
  then commit, stays 27 % behind raw Npgsql" — bound: point reads match raw Npgsql (4 357 against 4 388 a
  second); one commit of 50 000 posts takes 365 ms; from 64 saves a write costs one round trip more, to
  `pg_proc`.
- **[ADR-0020](../adr/0020-a-postgres-commit-owns-its-transaction.md)** a commit opens its own connection
  and transaction — bound: 8 of 8 concurrent disjoint commits commit.
- **[ADR-0023](../adr/0023-a-file-commit-is-one-frame-of-the-directorys-log.md), Why** "A commit now
  costs its one flush, however large its type" — bound: a one-entity File commit takes 3,9–4,9 ms at 1 000
  and at 200 000 entities on macOS, where one `F_FULLFSYNC` takes 4 ms; eight commits at once run 217–244 a
  second; seeding 200 000 in one commit takes 322–328 ms with `DOTNET_TieredPGO=0`, against 367–418 ms
  for the code before.
- **[KeptKindValues](../../src/Apia/Kinds/KeptKindValues.cs)** finds a kind by its hash beyond four kinds —
  bound: the last of 64 kinds is found within three times the first; each counts the fastest of 1 000 rounds of
  1 000 asks. An ask took 4,9 / 6,5 / 6,5 / 7,0 ns at 1 / 8 / 32 / 64 kinds. A `ConcurrentDictionary` took 7,4 /
  7,9 / 7,5 / 8,0.
- **[README](../../README.md), the commit atomicity and racing tables** what each backend promises —
  bound: racing commits end as one commit and one `Stale`.

## Harness home

- Test project: `tests/Apia.Tests`, one xunit class `LoadHarness`. Its packages and build output are in
  place.
- Fixture over every backend: `Apia.Tests.Backend.FreshMemoriesBundle`, a `TheoryData<IFreshMemories>` of six rows.
- Fresh store, and what one call costs: `IFreshMemories.Memory(warps)`, and `Memory<T>(warps, store)` for
  the store seam. On Postgres each call builds a `DocumentStore`, a schema of its own and a pool of 12
  connections: call it once per case, never per round.
- Model types to use: `User`, `Post`, `Comment`, `Measurement` from `Apia.Tests.Entities`.
- Model types to avoid, and why: `Note`. `ExampleIdentities` leaves it out on purpose, so its first commit
  throws `No identity was given for Note`.
- Reusable: `Apia.Tests.Counting` (`IdNotingStore`, `StatementNotingLogger` and others count calls and
  statements); `Apia.Tests.Cost` holds the existing cost tests as a pattern;
  `Apia.Tests.Kinds.KindAsks` asks values of as many kinds as given.
- Build in the Bash tool: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. A fresh worktree
  needs one `dotnet restore` with `api.nuget.org` allowed first.
- Run from the Terminal panel, since the sandbox refuses VSTest's port bind:

  ```bash
  APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests --no-build --filter LoadHarness --nologo
  ```

- Numbers go to `$TMPDIR/apia-load-report.tsv`.

## Known traps

These are harness mistakes and no findings:

1. **An id of all zeroes** ([ADR-0014](../adr/0014-an-id-of-all-zeroes-identifies-nothing.md)): "A use
   case saving under a default id, or one counted up from zero, fails on every backend." Ids derived from
   the index start at 1: `Guid.ParseExact($"{index + 1:x32}", "N")`.
2. **`Note`** has no identity in `ExampleIdentities`; its first save throws.
3. **The condition language** ([ADR-0016](../adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)):
   only members, comparisons, `&&`/`||`/`!`, `Contains`/`StartsWith`/`EndsWith` and `Contains` over values
   reach a backend. Arithmetic on a member such as `post.Content.Length`, and a value with a lambda inside,
   stop the read with a message. Compute operands in locals first.
4. **`53300: sorry, too many clients already`** ([build-and-test.md](build-and-test.md)): every memory
   brings a pool of 12, a stock `postgres:16` takes 100 clients. One memory per case; concurrency comes
   from branches of that one memory.
5. **Warm-up**: the first commit on Postgres builds the schema, the first on File creates the directory.
   Discard one round per case. Marten creates the table at the first write: that commit takes 170–640 ms,
   every later one of 40 entities 2,5–3 ms. The duration xunit reports for a test holds that first commit, so
   a Postgres test looks two to three times slower than on File where its rounds run as fast. A measurement
   holds the speed in operation, where the table stands: it compares the rounds after the first, as
   `RacingCommitTests` in #137 showed, and the duration of a test decides nothing.
6. **Turn width** ([ADR-0017](../adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)):
   `FreshPostgresMemories` sets the turn to the pool, 12. Postgres numbers at concurrency 64 measure that turn;
   a collapse there is held to the ADR-0017 bound.

## Defaults

- Workload sizes: 500, 5 000 and 50 000 entities; 200 000 on request, for the Ram turn of #75.
- Concurrency levels: 1, 8 and 64.
- Budget per case: 10 seconds.
