# Performance review

The repo's profile for the `performance-review` skill.

Measure every structural change on Ram, File and Postgres, before and after. Then optimise it as far as the numbers
justify. A review runs in a few minutes, because twenty minutes of measuring is too long.

## Backends

| Backend | Infrastructure | Start | Skip signal |
|---|---|---|---|
| Ram (`FreshRamMemories`, `PostStoreRamMemories`) | none | — | — |
| File (`FreshFileMemories`, `PostStoreFileMemories`) | a temp directory | — | — |
| Postgres (`FreshPostgresMemories`, `PostStorePostgresMemories`) | Postgres 16, container `apia-pg` | From the Terminal panel: `colima start`, then `docker start apia-pg`; the `docker run` in [build-and-test.md](build-and-test.md) only if the container is missing. Set `APIA_POSTGRES_CONNECTION`. | `Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set…`; a full run reports `Skipped: 0` |

The `WithPostStore` row of each backend keeps `Post` in a separate store. That way it measures the store seam of
ADR-0008 on every backend.

## Seams

[ADR-0008](../adr/0008-four-seams-one-transaction.md):

> "You can replace four parts: the backend of the whole memory, the store of one entity, a query through a warp,
> and the scope."

There is no write seam:

> "A hot counter is a projection over facts, and a warp counts them."

A store keeps no rule of the domain, such as a count that it derives
([ADR-0075](../adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

If a finding asks for a new way to write, it must name ADR-0008 as the decision it contradicts.

## Priced-in costs

Report these as confirmations, or as regressions against their bound.

- **[ADR-0004](../adr/0004-commit-protects-query-decisions-by-answer-comparison.md), Consequences** "Commits that
  compete for the same entities run one after another." / "Each question asked again makes a commit slower." — bound:
  guardrail 4, "A question is asked again if an entity that its query opened has been written since."
- **[ADR-0009](../adr/0009-the-one-commit-step-is-the-mediums-own.md), Consequences** "Ram and File commits wait for
  each other, whatever they change." — bound: on Ram a read takes no turn of the commits
  ([ADR-0056](../adr/0056-a-ram-read-goes-on-in-the-state-it-began-with.md)).
- **[ADR-0012](../adr/0012-a-read-waits-for-a-publication.md), Measured** before the change, point reads on File took
  6027 ms during a stream of commits, and 474 ms without one — bound: File reads only wait for a publication
  and run in parallel.
- **[ADR-0055](../adr/0055-a-flushed-file-commit-settles-what-its-log-replaced.md), Measured** File commits per
  second — bound: 238 / 1 216 / 2 684 at 1 / 8 / 64 writers, 646 with 8 point readers, 248 with 8 counts. A flush takes
  4 ms. Two memories over one directory commit 43 times a second while others read.
- **[ADR-0056](../adr/0056-a-ram-read-goes-on-in-the-state-it-began-with.md), Measured** Ram — bound: 79 212 /
  90 481 / 83 282 commits a second at 1 / 8 / 64 writers, 10 734 565 point reads for 8 readers, 36 421 commits with
  8 counts running.
- **[ADR-0057](../adr/0057-a-postgres-commit-goes-out-with-its-batch.md), Measured** a Postgres commit is one round
  trip — bound: 1 248 / 3 884 / 3 412 commits a second at 1 / 8 / 64 writers.
- **[ADR-0013](../adr/0013-a-point-read-costs-the-index-and-the-entity.md), Decision** "On the file backend, a point
  read searches the index of its entity and reads the bytes of that one entity." — bound: 200 point reads take 8 ms at
  50 000 entities and 6 ms at 500 000; a commit comparing 50 ids takes 198 ms; `All()` stays linear.
- **[ADR-0017](../adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md), Consequences** "If the turn is
  wider than the pool, throughput collapses." — bound: pool of 40, turn width 40 commits 1 672 a second, width 20
  commits 1 808, unbounded 23,9.
- **[ADR-0021](../adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md), Measured** "Read, then commit,
  is still 27 % slower than raw Npgsql" — bound: point reads match raw Npgsql (4 357 against 4 388 a second); one commit
  of 50 000 posts takes 365 ms.
- **[ADR-0020](../adr/0020-a-postgres-commit-owns-its-transaction.md)** a commit opens its own connection
  and transaction — bound: 8 of 8 concurrent disjoint commits commit.
- **[ADR-0023](../adr/0023-a-file-commit-is-one-frame-of-the-directorys-log.md), Consequences** "A commit costs one
  flush, no matter how many entities are stored." — bound: a one-entity File commit takes 3,9–4,9 ms at 1 000 and at 200
  000 entities on macOS, where one `F_FULLFSYNC` takes 4 ms; eight commits at once run 217–244 a second; seeding 200 000
  in one commit takes 322–328 ms with `DOTNET_TieredPGO=0`, against 367–418 ms for the code before.
- **[ADR-0058](../adr/0058-a-class-wears-the-envelope-of-its-interface.md), Consequences** "A call through an envelope
  costs about 4 ns." — bound: the objects around an entity are created only once, by `AsRecall`, `TurnTakingStores` and
  `RevisionNotingStores`.
- **[ADR-0059](../adr/0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md), Measured** "A memory scoped twice
  now joins both conditions, which makes RAM a fifth slower." — bound: a read of all posts through the warp, scoped
  twice, runs 1 887 times a second on Ram, against 2 326 before. The 90 on File and 164 on Postgres stay as they were.
- **[ADR-0061](../adr/0061-a-postgres-memory-reads-on-a-replica.md), Measured** bound: a stream of 5 000 posts takes
  10,3 ms with a second document store for the recall, 9,5 ms with one.
- **[ADR-0064](../adr/0064-an-indexed-member-has-a-column-on-postgres.md), Measured** "One commit of 50 000 posts takes
  495 ms, compared to 465 ms before." — bound: with 5 million posts, the first start that adds a column takes 41 s until
  it answers, and the second 0,2 s.
- **[ADR-0066](../adr/0066-the-branches-of-a-memory-renew-the-revisions-in-turn.md), Consequences** "A query reads 64
  revisions, as before." — bound: 689 decisions a second, each of which counts the posts of an author in a branch and
  then saves one.
- **[ADR-0067](../adr/0067-a-postgres-connection-goes-back-unreset.md), Consequences** "The warps can use up to the same
  number of connections in addition." — bound: a commit with an added store still resets its connection. Every other
  commit sends no reset.
- **[ADR-0069](../adr/0069-postgres-commits-that-wait-together-write-as-one.md), Consequences** "If a read has moved,
  the bundle costs one round trip, and every member needs a second transaction." — bound: 2 848–2 863 / 10 266–10 326 /
  15 307–15 553 commits of one new post a second at 1 / 8 / 64 writers. A single writer makes 3 % fewer decisions that
  count before they save.
- **[ADR-0071](../adr/0071-a-commit-counts-the-commits-of-each-entity.md), Consequences** "A Postgres commit sends one
  more command for each seldom written entity it writes." — bound: on Ram, a commit takes about 3 µs longer. If every
  entity is counted, Postgres saves 9 230 posts a second, against 9 778.
- **[ADR-0072](../adr/0072-a-store-remembers-its-answers-while-the-commit-count-stands.md), Consequences** "A memory
  remembers for as long as it lives." — bound: all 1 000 posts of a seldom written entity take 0.19–0.20 ms on File and
  0.54–0.59 ms on Postgres as long as its commit count doesn't change.
- **[ADR-0073](../adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md), Consequences** "A caller of
  another process waits about a second for a slot of a busy process." — bound: one connection for the turn, in addition
  to the pool. It reaches 2 706 / 9 067 / 12 007 commits a second with 1 / 8 / 64 at once, the same as with a
  `ProcessGuard`.
- **[ADR-0074](../adr/0074-a-condition-compiles-once-for-each-shape.md), Measured** "With a few thousand entities, a
  first read of a new shape takes 0,15 to 0,3 ms longer than if we compiled at once." — bound: a condition compiles once
  for each shape and store, and a store keeps at most 1 024 shapes.
- **[ADR-0074](../adr/0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md), Measured** bound: an entity with
  `.AllowingUnwarpedFiltering()` is read completely if no part of a condition is in the language. If the condition only
  asks for the length, 50 000 posts take 11.8–12.1 ms on Ram, 23–32 ms on File and 45 ms on Postgres.
- **[ADR-0075](../adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md), Consequences** "Each query that counts
  many facts has to read their index." — bound: the counts of ADR-0082.
- **[ADR-0077](../adr/0077-a-path-is-escaped-in-the-lines-of-a-publication.md), Measured** bound: a commit that
  deletes every second of 50 000 posts takes 230 ms on File, against 213 ms before.
- **[ADR-0078](../adr/0078-a-soft-deleted-entity-is-absent.md), Consequences** "So a commit checks its reads before the
  batch, with one round trip for each entity." — bound: this only happens in a store with foreign keys.
- **[ADR-0079](../adr/0079-a-postgres-save-is-a-statement-of-apia.md), Measured** bound: 10 176 commits of one new
  post a second at 8 writers, 157 commits of 1 000 posts at one, with a pool of 12. If Marten's own function saves, 8
  writers stay near 4 409.
- **[ADR-0081](../adr/0081-a-scope-says-how-far-it-narrows.md), Measured** bound: a count of likes answers
  2 227 / 5 459 times a second with 1 / 8 at work. Within the scope of one member, it is 1 495 / 3 491.
- **[ADR-0082](../adr/0082-a-count-needs-no-warp-of-its-own.md), Decision** "A branch loads the entities it counts,
  because SQL cannot see the changes that the branch has staged." — bound: outside a branch `CountQuery` answers 3 031 /
  9 245 times a second with 1 / 8 at work.
- **[ADR-0083](../adr/0083-a-memory-brings-the-contents-of-its-blobs.md), Consequences** "On Postgres, a large blob uses
  a connection of the memory's pool while it streams or uploads." — bound: one connection for each blob, two for a copy
  of a large stored one.
- **[ADR-0084](../adr/0084-an-answer-compares-by-all-a-caller-reads.md), Measured** bound: a fingerprint of 1 000
  results takes 0.55 ms and 2.5 MB with an ignored member, 0.61 ms and 1.9 MB with their own `Equals`.
- **[StickyObjectSource](../../src/Apia/Sources/StickyObjectSource.cs)** finds a type by its hash if there are more than
  four types — bound: finding the last of 64 types takes at most three times as long as the first. For each, the fastest
  of 1 000 rounds of 1 000 asks counts. An ask took 4,9 / 6,5 / 6,5 / 7,0 ns at 1 / 8 / 32 / 64 types. A
  `ConcurrentDictionary` took 7,4 / 7,9 / 7,5 / 8,0.

## Harness home

- Test project: `tests/Apia.Tests`, one xunit class `LoadHarness`. Its packages and build output are already
  there.
- Fixture over every backend: `Apia.Tests.Backend.FreshMemoriesBundle`, a `TheoryData<IFreshMemories>` of 13 rows.
- Fresh store, and what one call costs: `IFreshMemories.Memory(warps)`, and `Memory<T>(warps, store)` for
  the store seam. On Postgres each call builds a `DocumentStore`, a separate schema and a pool of 12
  connections. So call it once per case, never per round.
- Model types to use: `User`, `Post`, `Comment`, `Measurement` from `Apia.Tests.Entities`.
- Model types to avoid, and why: `Note`. `ExampleIdentities` leaves it out on purpose, so its first commit
  throws `No identity was given for Note`.
- Reusable: `Apia.Tests.Counting` (`IdNotingStore`, `StatementNotingLogger` and others count calls and statements);
  `Apia.Tests.Cost` holds the existing cost tests as a pattern; `Apia.Tests.Sources.ObjectAsks` asks a source for as
  many types as you give it.
- Build in the Bash tool: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. A fresh worktree
  needs one `dotnet restore` with `api.nuget.org` allowed first.
- Run from the Terminal panel, because the sandbox doesn't let VSTest bind its port:

  ```bash
  APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests --no-build --filter LoadHarness --nologo
  ```

- Write the numbers to `$TMPDIR/apia-load-report.tsv`.

## Known traps

These are mistakes in the harness. Don't report them as findings:

1. **An id of all zeroes** ([ADR-0014](../adr/0014-an-id-of-all-zeroes-identifies-nothing.md)): "A save with a default id fails on every backend." Ids derived from
   the index start at 1: `Guid.ParseExact($"{index + 1:x32}", "N")`.
2. **`Note`** has no identity in `ExampleIdentities`; its first save throws.
3. **The condition language** ([ADR-0016](../adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)):
   only members, comparisons, `&&`/`||`/`!`, `Contains`/`StartsWith`/`EndsWith` and `Contains` over values
   reach a backend. Arithmetic on a member such as `post.Content.Length`, and a value with a lambda inside,
   make the read fail with a message. Compute operands in locals first.
4. **`53300: sorry, too many clients already`** ([build-and-test.md](build-and-test.md)): every memory
   has a pool of 12, and a stock `postgres:16` takes 100 clients. Use one memory per case, and get concurrency
   from branches of that one memory.
5. **Warm-up**: the first commit on Postgres builds the schema, the first on File creates the directory.
   Discard one round per case. Marten creates the table at the first write. That commit takes 170–640 ms,
   and every later one of 40 entities takes 2,5–3 ms. The duration that xunit reports for a test includes that
   first commit. So a Postgres test looks two to three times slower than on File, even if its rounds run as fast.
   Measure the speed in operation, when the table already exists: compare only the rounds after the first.
   `RacingCommitTests` in #137 showed this. Never decide anything by the duration of a test.
6. **Turn width** ([ADR-0017](../adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)):
   `FreshPostgresMemories` sets the turn to the pool, 12. Postgres numbers at concurrency 64 measure that turn.
   Judge a collapse there by the ADR-0017 bound.

## Defaults

- Workload sizes: 500, 5 000 and 50 000 entities; 200 000 on request, for the Ram turn of #75.
- Concurrency levels: 1, 8 and 64.
- Budget per case: 10 seconds.
