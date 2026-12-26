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

> "Four parts are replaceable: the backend of the whole memory, the store of one entity, a query through a warp,
> and the scope."

A write seam does not exist:

> "A hot counter is a projection over facts. A warp counts the facts."

A store keeps no rule of the domain, such as a count it derives
([ADR-0075](../adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

A finding that asks for a new way to write names ADR-0008 as the decision it contradicts.

## Priced-in costs

Report these as confirmations, or as regressions against their bound.

- **[ADR-0004](../adr/0004-commit-protects-query-decisions-by-answer-comparison.md), Consequences**
  "Commits that compete for the same entities run one after another." / "A commit costs the questions it
  asks again." — bound: guardrail 4, "A question is asked again when an entity its query opened was written
  since."
- **[ADR-0009](../adr/0009-the-one-commit-step-is-the-mediums-own.md), Consequences** "Ram and File
  commits wait for each other, whatever they touch." — bound: on Ram a read takes
  no turn of the commits ([ADR-0056](../adr/0056-a-ram-read-goes-on-in-the-state-it-began-with.md)).
- **[ADR-0012](../adr/0012-a-read-waits-for-a-publication.md), Measured** point reads beside a commit stream on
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
- **[ADR-0013](../adr/0013-a-point-read-costs-the-index-and-the-entity.md), Decision** "On the
  file backend a point read costs the index of its entity and the bytes of that one entity." — bound: 200 point reads take 8 ms at 50 000 entities and 6 ms at
  500 000; a commit comparing 50 ids takes 198 ms; `All()` stays linear.
- **[ADR-0017](../adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md), Consequences** "A turn
  wider than the pool collapses." — bound: pool of 40, turn width 40 commits 1 672 a second, width 20
  commits 1 808, unbounded 23,9.
- **[ADR-0021](../adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md), Measured** "Read,
  then commit, stays 27 % behind raw Npgsql" — bound: point reads match raw Npgsql (4 357 against 4 388 a
  second); one commit of 50 000 posts takes 365 ms.
- **[ADR-0020](../adr/0020-a-postgres-commit-owns-its-transaction.md)** a commit opens its own connection
  and transaction — bound: 8 of 8 concurrent disjoint commits commit.
- **[ADR-0023](../adr/0023-a-file-commit-is-one-frame-of-the-directorys-log.md), Consequences** "A commit
  costs one flush, whatever the number of stored entities." — bound: a one-entity File commit takes 3,9–4,9 ms at 1 000
  and at 200 000 entities on macOS, where one `F_FULLFSYNC` takes 4 ms; eight commits at once run 217–244 a
  second; seeding 200 000 in one commit takes 322–328 ms with `DOTNET_TieredPGO=0`, against 367–418 ms
  for the code before.
- **[ADR-0058](../adr/0058-a-class-wears-the-envelope-of-its-interface.md), Consequences** "A call through an envelope
  costs about 4 ns." — bound: what stands around an entity is made once, by `AsRecall`, `TurnTakingStores` and
  `RevisionNotingStores`.
- **[ADR-0059](../adr/0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md), Measured** "A memory scoped
  twice now joins both conditions, which costs RAM a fifth." — bound: all posts through the warp, scoped twice: 1 887
  a second against 2 326 on Ram; 90 on File and 164 on Postgres stay as they were.
- **[ADR-0061](../adr/0061-a-postgres-memory-reads-on-a-replica.md), Measured** bound: a stream of 5 000 posts takes
  10,3 ms with a second document store for the recall, 9,5 ms with one.
- **[ADR-0064](../adr/0064-an-indexed-member-has-a-column-on-postgres.md), Measured** "One commit of 50 000 posts
  takes 495 ms, against 465 ms before." — bound: on 5 million posts the first start that adds a column answers after
  41 s, the second after 0,2 s.
- **[ADR-0066](../adr/0066-the-branches-of-a-memory-renew-the-revisions-in-turn.md), Consequences** "A query reads 64
  revisions, as before." — bound: 689 decisions a second that count the posts of an author in a branch, then save one.
- **[ADR-0067](../adr/0067-a-postgres-connection-goes-back-unreset.md), Consequences** "The warps hold up to as many
  connections again." — bound: a commit that an added store takes part in still resets its connection; every other
  commit sends no reset.
- **[ADR-0069](../adr/0069-postgres-commits-that-wait-together-write-as-one.md), Consequences** "A moved read costs
  the bundle a round trip, and every member a second transaction." — bound: 2 848–2 863 / 10 266–10 326 /
  15 307–15 553 commits of one new post a second at 1 / 8 / 64 writers. A lone writer makes 3 % fewer decisions that count
  before they save.
- **[ADR-0071](../adr/0071-a-commit-counts-the-commits-of-each-entity.md), Consequences** "A Postgres commit sends one
  command more for each seldom written entity it writes." — bound: Ram pays about 3 µs a commit. With every entity
  counted, Postgres saves 9 230 posts a second against 9 778.
- **[ADR-0072](../adr/0072-a-store-remembers-its-answers-while-the-commit-count-stands.md), Consequences** "What a
  memory remembers lives as long as it does." — bound: all 1 000 posts of a seldom written entity take 0.19–0.20 ms on
  File and 0.54–0.59 ms on Postgres while its count stands.
- **[ADR-0073](../adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md), Consequences** "A caller of
  another process waits about a second for a slot of a busy one." — bound: one connection for the turn beside the
  pool; 2 706 / 9 067 / 12 007 commits a second at 1 / 8 / 64 at once, as with a `ProcessGuard`.
- **[ADR-0074](../adr/0074-a-condition-compiles-once-for-each-shape.md), Measured** "Over a few thousand entities, a
  first read of a new shape takes 0,15 to 0,3 ms longer than one compiling at once." — bound: once for each shape and
  store, of which a store keeps at most 1 024.
- **[ADR-0074](../adr/0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md), Measured** bound: an entity
  with `.AllowingUnwarpedFiltering()` is read whole where no part of a condition is in the language. By the length
  alone, 50 000 posts take 11.8–12.1 ms on Ram, 23–32 ms on File and 45 ms on Postgres.
- **[ADR-0075](../adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md), Consequences** "A count over many
  facts costs a read of their index on each query." — bound: the counts of ADR-0082.
- **[ADR-0077](../adr/0077-a-path-is-escaped-in-the-lines-of-a-publication.md), Measured** bound: a commit that
  deletes every second of 50 000 posts takes 230 ms on File, against 213 ms before.
- **[ADR-0078](../adr/0078-a-soft-deleted-entity-is-absent.md), Consequences** "So a commit checks its reads ahead of
  it, one round trip for each entity." — bound: in a store with foreign keys alone.
- **[ADR-0079](../adr/0079-a-postgres-save-is-a-statement-of-apia.md), Measured** bound: 10 176 commits of one new
  post a second at 8 writers, 157 of 1 000 posts at one, with a pool of 12. Where Marten's own function saves, 8
  writers stay near 4 409.
- **[ADR-0081](../adr/0081-a-scope-says-how-far-it-narrows.md), Measured** bound: a count of likes answers
  2 227 / 5 459 times a second at 1 / 8 at work, within the scope of one member 1 495 / 3 491.
- **[ADR-0082](../adr/0082-a-count-needs-no-warp-of-its-own.md), Decision** "A branch loads the entities it counts,
  for a statement sees no change the branch has staged." — bound: outside a branch `CountQuery` answers 3 031 / 9 245
  times a second at 1 / 8 at work.
- **[ADR-0083](../adr/0083-a-memory-brings-the-contents-of-its-blobs.md), Consequences** "On Postgres, a large blob
  holds a connection of the memory's pool while it streams or uploads." — bound: one connection for each blob, two for
  a copy of a large stored one.
- **[ADR-0084](../adr/0084-an-answer-compares-by-all-a-caller-reads.md), Measured** bound: a fingerprint of 1 000
  results takes 0.55 ms and 2.5 MB with an ignored member, 0.61 ms and 1.9 MB with an `Equals` of their own.
- **[StickyObjectSource](../../src/Apia/Sources/StickyObjectSource.cs)** finds a type by its hash beyond four types —
  bound: the last of 64 types is found within three times the first; each counts the fastest of 1 000 rounds of
  1 000 asks. An ask took 4,9 / 6,5 / 6,5 / 7,0 ns at 1 / 8 / 32 / 64 types. A `ConcurrentDictionary` took 7,4 /
  7,9 / 7,5 / 8,0.

## Harness home

- Test project: `tests/Apia.Tests`, one xunit class `LoadHarness`. Its packages and build output are in
  place.
- Fixture over every backend: `Apia.Tests.Backend.FreshMemoriesBundle`, a `TheoryData<IFreshMemories>` of 13 rows.
- Fresh store, and what one call costs: `IFreshMemories.Memory(warps)`, and `Memory<T>(warps, store)` for
  the store seam. On Postgres each call builds a `DocumentStore`, a schema of its own and a pool of 12
  connections: call it once per case, never per round.
- Model types to use: `User`, `Post`, `Comment`, `Measurement` from `Apia.Tests.Entities`.
- Model types to avoid, and why: `Note`. `ExampleIdentities` leaves it out on purpose, so its first commit
  throws `No identity was given for Note`.
- Reusable: `Apia.Tests.Counting` (`IdNotingStore`, `StatementNotingLogger` and others count calls and
  statements); `Apia.Tests.Cost` holds the existing cost tests as a pattern;
  `Apia.Tests.Sources.ObjectAsks` asks a source for as many types as given.
- Build in the Bash tool: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. A fresh worktree
  needs one `dotnet restore` with `api.nuget.org` allowed first.
- Run from the Terminal panel, since the sandbox refuses VSTest's port bind:

  ```bash
  APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests --no-build --filter LoadHarness --nologo
  ```

- Numbers go to `$TMPDIR/apia-load-report.tsv`.

## Known traps

These are harness mistakes and no findings:

1. **An id of all zeroes** ([ADR-0014](../adr/0014-an-id-of-all-zeroes-identifies-nothing.md)): "A save
   under a default id, or one counted up from zero, fails on every backend." Ids derived from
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
