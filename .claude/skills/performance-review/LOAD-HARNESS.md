# Load harness

How to measure the library under load in this repo. Throwaway by design: one file, run, read, delete.

## Where it lives, and why there

Put the harness in `tests/Apia.Tests` as one xunit class and run it with `--filter`. A new project of its
own needs `dotnet restore`, which hangs for five minutes against `api.nuget.org` on an agent machine;
`tests/Apia.Tests` already has every package and a built asset file. See
[build-and-test.md](../../../docs/agents/build-and-test.md).

That project already carries what a harness needs:

- `Apia.Tests.Backend.Backends` — `ClassData` over all three backends, Postgres reported as skipped by
  name where `APIA_POSTGRES_CONNECTION` is unset.
- `Apia.Tests.Backend.IBackend.Memory()` — a fresh memory. On Postgres each call creates a schema of its
  own with `AutoCreateSchemaObjects`, so call it **once per case**, never per round.
- `Apia.Tests.Entities` — `User(UserId, Username)`, `Post(PostId, AuthorId, Content, LikeCount, CreatedAt)`,
  `Comment`, `Measurement(MeasurementId, Value)`, `Note(NoteId, Text)`.
- `Apia.Tests.Identity.ExampleIdentities` — the identities of `User`, `Post`, `Comment` and `Measurement`.
  **`Note` is deliberately absent**: it is the entity a commit cannot identify, so a harness built on it
  throws `No identity was given for Note` on its first commit. Measure with the other four.

Run it from the user's own terminal, not a sandboxed shell: `dotnet test` needs to bind a local port for
its testhost and a sandbox refuses that.

```bash
APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests --filter LoadHarness --nologo
```

Write every number to one file and read that afterwards, rather than fighting xunit over console output:

```csharp
private static readonly string Report =
    Path.Combine(Path.GetTempPath(), "apia-load-report.tsv");
```

Append `backend \t case \t workload \t concurrency \t operations \t milliseconds` per measurement.
Delete the harness file and rebuild when the review is written.

## Every case carries a budget

A whole-file rewrite per commit on `Apia.File` makes sequential commits quadratic in the stored count, so
a thousand commits over a thousand entities is a million serialisations. Give every case a wall-clock
budget and report what it reached inside it:

```csharp
var budget = Stopwatch.StartNew();
var done = 0;
while (done < planned && budget.Elapsed < TimeSpan.FromSeconds(20))
{
    // one operation
    done++;
}
```

Report `done` beside `planned`. A case that ran out of budget is the finding — say which workload and
backend stopped it, rather than letting the run hang. Discard one warm-up round per case before timing:
the first commit on Postgres builds the schema and the first on File creates the directory.

## Fake data

Generate it in the harness, deterministically, so two runs compare:

```csharp
private static IReadOnlyList<User> Users(int count)
    => Enumerable.Range(0, count)
        .Select(index => new User(
            Guid.ParseExact($"{index:x32}", "N"),
            $"user-{index}"))
        .ToList();

private static IReadOnlyList<Post> Posts(int count, Guid author)
    => Enumerable.Range(0, count)
        .Select(index => new Post(
            Guid.ParseExact($"{index + count:x32}", "N"),
            author,
            new string('c', 280),
            index,
            DateTime.UnixEpoch.AddSeconds(index)))
        .ToList();
```

Ids derived from the index rather than `Guid.NewGuid()` let a later case read back what an earlier one
wrote. A post body of 280 characters keeps the JSON and the JSONB column honest; an empty string makes
`Apia.File` look faster than it is.

## The cases

Measure each against every backend in scope, at each workload size, warm-up discarded.

**Write**

1. **Commits, one entity each, sequential.** Report commits per second. This is where the memory's turn
   shows on Ram and File.
2. **Commits, one entity each, concurrent** at each level. Report commits per second **and the share that
   came back `Stale`** — with distinct entities the share should be nil, and a share above nil is a lock
   reaching further than the entity it guards.
3. **One commit, M entities of one type.** Entities per second. On File this is one file write; on
   Postgres one transaction of M upserts.
4. **One commit across five entity types.** Compare against five commits of one type each: the difference
   is what the one step costs.

**Read**

5. **`Vault<T>().Entity(id)`, point reads.** Reads per second. On File every read deserialises the whole
   type's file and opens the directory's lock file, so this is the number ADR-0009 priced in.
6. **`Vault<T>().All()`** over M entities. Entities per second.
7. **`Vault<T>().Matching(condition)`** over M entities, a condition matching one percent. Compare against
   `All()`: on Postgres the condition should reach the database, in process it cannot. Settle every
   operand in a local before the lambda — Marten raises `BadLinqExpressionException: Unsupported nested
   operator 'Divide'` for arithmetic inside a where clause, which is the harness's fault and not a
   finding.
8. **Point reads while a commit stream runs**, reader and committer released together. Reads per second
   against case 5's idle number: the ratio is what reads pay for the turn.

**Commit comparison**

9. **A branch that reads K entities by id, then commits one.** Vary K. The slope is what the comparison
   costs per read the branch remembered, and it is the number answer comparison (ADR-0004) will add to.

## What to report

A table of backend × case × workload, then:

- the widest spread between backends per case, with the ratio;
- anything whose cost grew worse than linearly as the workload grew tenfold;
- every case that ran out of budget, and at what count;
- concurrency separately: throughput per level and the `Stale` share.

Name what you could not measure and why. A review that omits Postgres and does not say so reads as full
coverage and is worse than none.
