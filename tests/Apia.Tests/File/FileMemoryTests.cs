using Apia.File;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>The file backend's own promises around failing writes and two memories over one directory.</summary>
public sealed class FileMemoryTests
{
    [Fact]
    public async Task Commit_Throws_WhenAnEntityCannotBeSerialised()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );

        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await branch.Commit());
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheEarlierEntity_WhenALaterWriteFailed()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var measured = new Measurement(Guid.NewGuid(), 21.5);
        var earlier = memory.Branches()
            .Branch();
        await earlier.Save(measured);
        await earlier.Commit();
        var later = memory.Branches()
            .Branch();
        await later.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await later.Commit(); } catch (ArgumentException) { }

        Assert.Equal(
            measured,
            await memory.Recall()
                .Vault<Measurement>()
                .Entity(measured.MeasurementId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsNotFound_WhenTheCommitFailedOnALaterEntityType()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(user);
        await branch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await branch.Commit(); } catch (ArgumentException) { }

        Assert.True(
            await memory.Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [Fact]
    public async Task Commit_LeavesTheStoredFormOfAnUntouchedEntityAsItWas()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var touched = new User(Guid.NewGuid(), "touched");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(touched);
        await seeding.Save(
            new User(Guid.NewGuid(), "untouched")
        );
        await seeding.Commit();
        // The untouched entity's bytes are spoiled where they lie: a commit that rewrote them would have to
        // parse them first and fail, or write them back in a form that no longer holds the mark.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"untouched\"", "###########")
            );
        var touching = memory.Branches()
            .Branch();
        await touching.Save(touched with { Username = "touched again" });
        await touching.Commit();

        Assert.Contains(
            "###########",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Commit_LeavesTheStoredFormOfAnUntouchedEntityAsItWas_WhenTheTypeIsCompacted()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var touched = new User(Guid.NewGuid(), "touched");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(touched);
        await seeding.Save(
            new User(Guid.NewGuid(), "untouched")
        );
        await seeding.Commit();
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"untouched\"", "###########")
            );
        // Every rewrite leaves the earlier bytes behind, so these commits outgrow the live entities many
        // times over and the type's file is compacted along the way. Each one changes more entities than the
        // log holds, so each one is merged into the index.
        var beside = Enumerable.Range(0, 300)
            .Select(_ => Guid.NewGuid())
            .ToList();
        foreach (var round in Enumerable.Range(0, 8))
        {
            var touching = memory.Branches()
                .Branch();
            await touching.Save(touched with { Username = $"touched in round {round}" });
            foreach (var id in beside)
                await touching.Save(
                    new User(id, $"beside in round {round}")
                );
            await touching.Commit();
        }

        Assert.Contains(
            "###########",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Commit_LeavesNoTraceOfADeletedEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var deleted = new User(Guid.NewGuid(), "a name to forget");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(deleted);
        // The entities that stay outweigh the deleted one, so the type's file is not copied afresh.
        foreach (var kept in Enumerable.Range(0, 10))
            await seeding.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {kept}")
            );
        await seeding.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<User>(deleted.UserId);
        await deleting.Commit();

        Assert.DoesNotContain(
            "a name to forget",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Commit_LeavesNoTraceOfTheEarlierStateOfAChangedEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var changed = new User(Guid.NewGuid(), "a name to forget");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(changed);
        // The entities that stay outweigh the earlier state, so the type's file is not copied afresh.
        foreach (var kept in Enumerable.Range(0, 10))
            await seeding.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {kept}")
            );
        await seeding.Commit();
        var changing = memory.Branches()
            .Branch();
        await changing.Save(changed with { Username = "a name to keep" });
        await changing.Commit();

        Assert.DoesNotContain(
            "a name to forget",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheLatestEntity_WhenTheTypeIsCompacted()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var user = new User(Guid.NewGuid(), "first");
        foreach (var round in Enumerable.Range(0, 50))
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(user with { Username = $"round {round}" });
            await branch.Save(
                new User(Guid.NewGuid(), $"beside round {round}")
            );
            await branch.Commit();
        }

        Assert.Equal(
            user with { Username = "round 49" },
            await memory.Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsEveryEntity_WhenACommitChangesTheIndexAtItsBlockBorders()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        // Even ids in index order, ten thousand of them, so the index spans more than two blocks of 4096 lines
        // and an odd id falls between two neighbours.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seeding = memory.Branches()
            .Branch();
        foreach (var (id, name) in users)
            await seeding.Save(
                new User(id, name)
            );
        await seeding.Commit();
        var changing = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"changed {index}"
                )
            );
        }
        foreach (var index in new[] { 4094, 8192 })
        {
            users.Remove(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
            await changing.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changing.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.Recall()
                    .Vault<User>()
                    .All()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsEveryEntity_WhenTheLogIsMergedIntoTheIndexAtItsBlockBorders()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        // Even ids in index order, ten thousand of them, so the index spans more than two blocks of 4096 lines
        // and an odd id falls between two neighbours.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seeding = memory.Branches()
            .Branch();
        foreach (var (id, name) in users)
            await seeding.Save(
                new User(id, name)
            );
        await seeding.Commit();
        var changing = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"changed {index}"
                )
            );
        }
        foreach (var index in new[] { 4094, 8192 })
        {
            users.Remove(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
            await changing.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changing.Commit();
        // More changes than the log holds: this commit merges the log, the changes at the borders among them,
        // into the index.
        var merging = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1000, 300))
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"merged {index}";
            await merging.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"merged {index}"
                )
            );
        }
        await merging.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.Recall()
                    .Vault<User>()
                    .All()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsEveryEntity_WhenACompactionChangesTheIndexAtItsBlockBorders()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"short {index}");
        // Every entity is written long, then short, so the bodies hold more than twice the live bytes and the
        // next merge compacts the type.
        foreach (var round in new[] { "seeded with a name long enough to outweigh the short one", "" })
        {
            var writing = memory.Branches()
                .Branch();
            foreach (var (id, name) in users)
                await writing.Save(
                    new User(id, $"{name}{round}")
                );
            await writing.Commit();
        }
        var changing = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"changed {index}"
                )
            );
        }
        foreach (var index in new[] { 4094, 8192 })
        {
            users.Remove(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
            await changing.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changing.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changing.Commit();
        // More changes than the log holds: this commit merges the log, the changes at the borders among them,
        // into the index.
        var merging = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1000, 300))
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"merged {index}";
            await merging.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"merged {index}"
                )
            );
        }
        await merging.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.Recall()
                    .Vault<User>()
                    .All()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Vault_All_HandsOutTheFirstEntitiesBeforeReadingTheLast()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var seeding = memory.Branches()
            .Branch();
        foreach (var (index, name) in new[] { (1, "first"), (2, "second"), (3, "third") })
            await seeding.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    name
                )
            );
        await seeding.Commit();
        // The last entity in index order is spoiled in place, so it cannot be parsed and nothing else moves.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"third\"}", "\"third\",")
            );
        var received = 0;
        try
        {
            await foreach (var _ in
                memory.Recall()
                    .Vault<User>()
                    .All()
            )
                received++;
        }
        catch (System.Text.Json.JsonException)
        {
        }

        Assert.Equal(2, received);
    }

    [Fact]
    public async Task Commit_GoesAhead_WhileAnAllIsOpen()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var seeding = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1, 10))
            await seeding.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"seeded {index}"
                )
            );
        await seeding.Commit();
        await using var reading = memory.Recall()
            .Vault<User>()
            .All()
            .GetAsyncEnumerator();
        await reading.MoveNextAsync();
        var changing = memory.Branches()
            .Branch();
        await changing.Save(
            new User(
                Guid.ParseExact($"{5:x32}", "N"),
                "changed"
            )
        );

        Assert.IsType<Committed>(
            (
                await changing.Commit()
                    .WaitAsync(
                        TimeSpan.FromSeconds(5)
                    )
            ).Value
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsTheStateItStarted_WhenACommitChangesAndDeletesDuringTheRead()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var seeded = Enumerable.Range(1, 10)
            .Select(index =>
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"seeded {index}"
                )
            )
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var user in seeded)
            await seeding.Save(user);
        await seeding.Commit();
        var read = new List<User>();
        await using (var reading = memory.Recall()
            .Vault<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            read.Add(reading.Current);
            // Both entities lie behind the reader: their old bytes have to stay readable until it ends.
            var changing = memory.Branches()
                .Branch();
            await changing.Save(seeded[4] with { Username = "changed" });
            await changing.Delete<User>(seeded[9].UserId);
            await changing.Commit();
            while (await reading.MoveNextAsync())
                read.Add(reading.Current);
        }

        Assert.Equal(
            seeded,
            read.OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Commit_LeavesNoTraceOfADeletedEntity_OnceTheReadersOfItsStateHaveFinished()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var deleted = new User(Guid.NewGuid(), "a name to forget");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(deleted);
        foreach (var kept in Enumerable.Range(0, 10))
            await seeding.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {kept}")
            );
        await seeding.Commit();
        await using (var reading = memory.Recall()
            .Vault<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deleting = memory.Branches()
                .Branch();
            await deleting.Delete<User>(deleted.UserId);
            await deleting.Commit();
        }
        var next = memory.Branches()
            .Branch();
        await next.Save(
            new User(Guid.NewGuid(), "a later entity")
        );
        await next.Commit();

        Assert.DoesNotContain(
            "a name to forget",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Commit_LeavesNoTraceOfADeletedEntity_WhenAMemoryOverTheDirectoryStartsAfresh()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var deleted = new User(Guid.NewGuid(), "a name to forget");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(deleted);
        foreach (var kept in Enumerable.Range(0, 10))
            await seeding.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {kept}")
            );
        await seeding.Commit();
        await using (var reading = memory.Recall()
            .Vault<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deleting = memory.Branches()
                .Branch();
            await deleting.Delete<User>(deleted.UserId);
            await deleting.Commit();
        }
        // A fresh memory knows nothing of the first one: the erasure it owes stands in the directory alone.
        var next = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await next.Save(
            new User(Guid.NewGuid(), "a later entity")
        );
        await next.Commit();

        Assert.DoesNotContain(
            "a name to forget",
            string.Concat(
                await Task.WhenAll(
                    Directory.EnumerateFiles(directory)
                        .Select(stored => System.IO.File.ReadAllTextAsync(stored))
                )
            )
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsTheEntitiesOfTheCommitsAroundAFailedOne()
    {
        var memory = new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            new EmptyWarps()
        );
        var earlier = memory.Branches()
            .Branch();
        await earlier.Save(
            new User(Guid.NewGuid(), "before")
        );
        await earlier.Commit();
        // The failing commit writes a user before it reaches the unserialisable measurement.
        var failing = memory.Branches()
            .Branch();
        await failing.Save(
            new User(Guid.NewGuid(), "failed")
        );
        await failing.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await failing.Commit(); } catch (ArgumentException) { }
        var later = memory.Branches()
            .Branch();
        await later.Save(
            new User(Guid.NewGuid(), "after")
        );
        await later.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await memory.Recall()
                    .Vault<User>()
                    .All()
                    .ToListAsync()
            )
                .Select(user => user.Username)
                .Order()
        );
    }

    [Fact]
    public async Task Commit_ReportsOneCommitted_WhenMemoriesOverOneDirectoryRaceToWriteOneEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "seeded");
        var seeding = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var committed = new List<int>();
        foreach (var round in Enumerable.Range(0, 10))
        {
            var racing = Enumerable.Range(0, 4)
                .Select(_ =>
                    new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
                        .Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racing)
            {
                await branch.Recall()
                    .Vault<User>()
                    .Entity(user.UserId);
                await branch.Save(user with { Username = $"round-{round}" });
            }
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racing
                .Select(branch => Task.Run(async () =>
                {
                    await released.Task;
                    return await branch.Commit();
                }))
                .ToList();
            released.SetResult();
            committed.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(_ => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, committed.Distinct());
    }

    [Fact]
    public async Task Commit_IsReadByOtherMemories_WhenItsMemoryStoodIdleThroughTwoMerges()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var idle = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var busy = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var early = idle.Branches()
            .Branch();
        await early.Save(
            new User(Guid.NewGuid(), "early")
        );
        await early.Commit();
        // A commit of more than 256 entities merges the log at once, so each round starts a log of its own.
        foreach (var round in Enumerable.Range(0, 2))
        {
            var merging = busy.Branches()
                .Branch();
            foreach (var index in Enumerable.Range(0, 257))
                await merging.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await merging.Commit();
        }
        var late = new User(Guid.NewGuid(), "late");
        var committing = idle.Branches()
            .Branch();
        await committing.Save(late);
        await committing.Commit();

        Assert.Equal(
            late,
            await new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
                .Recall()
                .Vault<User>()
                .Entity(late.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsWhatAnotherMemoryCommitted_WhenItStoodIdleThroughTwoMerges()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var idle = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var busy = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var user = new User(Guid.NewGuid(), "early");
        var early = idle.Branches()
            .Branch();
        await early.Save(user);
        await early.Commit();
        foreach (var round in Enumerable.Range(0, 2))
        {
            var merging = busy.Branches()
                .Branch();
            await merging.Save(user with { Username = $"changed in round {round}" });
            foreach (var index in Enumerable.Range(0, 256))
                await merging.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await merging.Commit();
        }

        Assert.Equal(
            user with { Username = "changed in round 1" },
            await idle.Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }
}
