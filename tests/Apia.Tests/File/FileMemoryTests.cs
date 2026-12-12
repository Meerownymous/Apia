using Apia.Memory;
using Apia.File;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.File;

/// <summary>The file backend's own promises around failing writes and two memories over one directory.</summary>
public sealed class FileMemoryTests
{
    [Fact]
    public async Task Commit_Throws_WhenAnEntityCannotBeSerialised()
    {
        var branch = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        )
            .Branches()
            .Branch();
        await branch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );

        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await branch.Commit());
    }

    [Fact]
    public async Task Entities_Entity_ReturnsTheEarlierEntity_WhenALaterWriteFailed()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        var measuredMeasurement = new Measurement(Guid.NewGuid(), 21.5);
        var earlierBranch = memory.Branches()
            .Branch();
        await earlierBranch.Save(measuredMeasurement);
        await earlierBranch.Commit();
        var laterBranch = memory.Branches()
            .Branch();
        await laterBranch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await laterBranch.Commit(); } catch (ArgumentException) { }

        Assert.Equal(
            measuredMeasurement,
            await memory.Entity<Measurement>(measuredMeasurement.MeasurementId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailedOnALaterEntity()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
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
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, notFound => true)
        );
    }

    [Fact]
    public async Task Commit_LeavesTheStoredFormOfAnUntouchedEntityAsItWas()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var touchedUser = new User(Guid.NewGuid(), "touched");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(touchedUser);
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "untouched")
        );
        await seedingBranch.Commit();
        // The untouched entity's bytes are spoiled where they lie: a commit that rewrote them would have to
        // parse them first and fail, or write them back in a form that no longer holds the mark.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"untouched\"", "###########")
            );
        var touchingBranch = memory.Branches()
            .Branch();
        await touchingBranch.Save(touchedUser with { Username = "touched again" });
        await touchingBranch.Commit();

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
    public async Task Commit_LeavesTheStoredFormOfAnUntouchedEntityAsItWas_WhenItsLogIsCompacted()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var touchedUser = new User(Guid.NewGuid(), "touched");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(touchedUser);
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "untouched")
        );
        await seedingBranch.Commit();
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"untouched\"", "###########")
            );
        // Every rewrite leaves the earlier bytes behind, so these commits outgrow the live entities many
        // times over and their file is compacted along the way. Each one changes more entities than the
        // log holds, so each one is merged into the index.
        var otherIds = Enumerable.Range(0, 300)
            .Select(_ => Guid.NewGuid())
            .ToList();
        foreach (var round in Enumerable.Range(0, 8))
        {
            var touchingBranch = memory.Branches()
                .Branch();
            await touchingBranch.Save(touchedUser with { Username = $"touched in round {round}" });
            foreach (var id in otherIds)
                await touchingBranch.Save(
                    new User(id, $"beside in round {round}")
                );
            await touchingBranch.Commit();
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
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var deletedUser = new User(Guid.NewGuid(), "a name to forget");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(deletedUser);
        // The entities that stay outweigh the deleted one, so their file is not copied afresh.
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<User>(deletedUser.UserId);
        await deletingBranch.Commit();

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
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var changedUser = new User(Guid.NewGuid(), "a name to forget");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(changedUser);
        // The entities that stay outweigh the earlier state, so their file is not copied afresh.
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        var changingBranch = memory.Branches()
            .Branch();
        await changingBranch.Save(changedUser with { Username = "a name to keep" });
        await changingBranch.Commit();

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
    public async Task Entities_Entity_ReturnsTheLatestEntity_WhenItsLogIsCompacted()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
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
            await memory.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsEveryEntity_WhenACommitChangesTheIndexAtItsBlockBorders()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        // Even ids in index order, ten thousand of them, so the index spans more than two blocks of 4096 lines
        // and an odd id falls between two neighbours.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var (id, name) in users)
            await seedingBranch.Save(
                new User(id, name)
            );
        await seedingBranch.Commit();
        var changingBranch = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changingBranch.Save(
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
            await changingBranch.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changingBranch.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changingBranch.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.All<User>()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsEveryEntity_WhenTheLogIsMergedIntoTheIndexAtItsBlockBorders()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        // Even ids in index order, ten thousand of them, so the index spans more than two blocks of 4096 lines
        // and an odd id falls between two neighbours.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var (id, name) in users)
            await seedingBranch.Save(
                new User(id, name)
            );
        await seedingBranch.Commit();
        var changingBranch = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changingBranch.Save(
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
            await changingBranch.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changingBranch.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changingBranch.Commit();
        // More changes than the log holds: this commit merges the log, the changes at the borders among them,
        // into the index.
        var mergingBranch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1000, 300))
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"merged {index}";
            await mergingBranch.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"merged {index}"
                )
            );
        }
        await mergingBranch.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.All<User>()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsEveryEntity_WhenACompactionChangesTheIndexAtItsBlockBorders()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"short {index}");
        // Every entity is written long, then short, so the bodies hold more than twice the live bytes and the
        // next merge compacts their file.
        foreach (var round in new[] { "seeded with a name long enough to outweigh the short one", "" })
        {
            var writingBranch = memory.Branches()
                .Branch();
            foreach (var (id, name) in users)
                await writingBranch.Save(
                    new User(id, $"{name}{round}")
                );
            await writingBranch.Commit();
        }
        var changingBranch = memory.Branches()
            .Branch();
        foreach (var index in new[] { 0, 4095, 4096, 8191, 9999 })
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"changed {index}";
            await changingBranch.Save(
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
            await changingBranch.Delete<User>(
                Guid.ParseExact($"{2 * index + 2:x32}", "N")
            );
        }
        foreach (var odd in new[] { 2 * 4096 + 1, 2 * 8192 + 1, 2 * 10_000 + 1 })
        {
            users[Guid.ParseExact($"{odd:x32}", "N")] = $"added {odd}";
            await changingBranch.Save(
                new User(
                    Guid.ParseExact($"{odd:x32}", "N"),
                    $"added {odd}"
                )
            );
        }
        await changingBranch.Commit();
        // More changes than the log holds: this commit merges the log, the changes at the borders among them,
        // into the index.
        var mergingBranch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1000, 300))
        {
            users[Guid.ParseExact($"{2 * index + 2:x32}", "N")] = $"merged {index}";
            await mergingBranch.Save(
                new User(
                    Guid.ParseExact($"{2 * index + 2:x32}", "N"),
                    $"merged {index}"
                )
            );
        }
        await mergingBranch.Commit();

        Assert.Equal(
            users.OrderBy(user => user.Key)
                .Select(user => new User(user.Key, user.Value)),
            (
                await memory.All<User>()
                    .ToListAsync()
            )
                .OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Entities_All_HandsOutTheFirstEntitiesBeforeReadingTheLast()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var (index, name) in new[] { (1, "first"), (2, "second"), (3, "third") })
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    name
                )
            );
        await seedingBranch.Commit();
        // The last entity in index order is spoiled in place, so it cannot be parsed and nothing else moves.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"third\"}", "\"third\",")
            );
        var count = 0;
        try
        {
            await foreach (var _ in
                memory.All<User>()
            )
                count++;
        }
        catch (System.Text.Json.JsonException)
        {
        }

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task Commit_GoesAhead_WhileAnAllIsOpen()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(1, 10))
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"seeded {index}"
                )
            );
        await seedingBranch.Commit();
        await using var reading = memory.All<User>()
            .GetAsyncEnumerator();
        await reading.MoveNextAsync();
        var changingBranch = memory.Branches()
            .Branch();
        await changingBranch.Save(
            new User(
                Guid.ParseExact($"{5:x32}", "N"),
                "changed"
            )
        );

        Assert.IsType<Committed>(
            (
                await changingBranch.Commit()
                    .WaitAsync(
                        TimeSpan.FromSeconds(5)
                    )
            ).Value
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsTheStateItStarted_WhenACommitChangesAndDeletesDuringTheRead()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        var seededUsers = Enumerable.Range(1, 10)
            .Select(index =>
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"seeded {index}"
                )
            )
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var user in seededUsers)
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var readUsers = new List<User>();
        await using (var reading = memory.All<User>()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            readUsers.Add(reading.Current);
            // Both entities lie behind the reader: their old bytes have to stay readable until it ends.
            var changingBranch = memory.Branches()
                .Branch();
            await changingBranch.Save(seededUsers[4] with { Username = "changed" });
            await changingBranch.Delete<User>(seededUsers[9].UserId);
            await changingBranch.Commit();
            while (await reading.MoveNextAsync())
                readUsers.Add(reading.Current);
        }

        Assert.Equal(
            seededUsers,
            readUsers.OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Commit_LeavesNoTraceOfADeletedEntity_OnceTheReadersOfItsStateHaveFinished()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var deletedUser = new User(Guid.NewGuid(), "a name to forget");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(deletedUser);
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        await using (var reading = memory.All<User>()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deletingBranch = memory.Branches()
                .Branch();
            await deletingBranch.Delete<User>(deletedUser.UserId);
            await deletingBranch.Commit();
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
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var deletedUser = new User(Guid.NewGuid(), "a name to forget");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(deletedUser);
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        await using (var reading = memory.All<User>()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deletingBranch = memory.Branches()
                .Branch();
            await deletingBranch.Delete<User>(deletedUser.UserId);
            await deletingBranch.Commit();
        }
        // A fresh memory knows nothing of the first one: the erasure it owes stands in the directory alone.
        var next = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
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
    public async Task Entities_All_ReturnsTheEntitiesOfTheCommitsAroundAFailedOne()
    {
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        );
        var earlierBranch = memory.Branches()
            .Branch();
        await earlierBranch.Save(
            new User(Guid.NewGuid(), "before")
        );
        await earlierBranch.Commit();
        // The failing commit writes a user before it reaches the unserialisable measurement.
        var failingBranch = memory.Branches()
            .Branch();
        await failingBranch.Save(
            new User(Guid.NewGuid(), "failed")
        );
        await failingBranch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await failingBranch.Commit(); } catch (ArgumentException) { }
        var laterBranch = memory.Branches()
            .Branch();
        await laterBranch.Save(
            new User(Guid.NewGuid(), "after")
        );
        await laterBranch.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await memory.All<User>()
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
        var seedingBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 10))
        {
            var racingBranches = Enumerable.Range(0, 4)
                .Select(_ =>
                    new DeterminismVerifyingMemory(
                        new FileMemory(directory, new ExampleBlueprint())
                    )
                        .Branches()
                        .Branch()
                )
                .ToList();
            foreach (var branch in racingBranches)
            {
                await branch.Entity<User>(user.UserId);
                await branch.Save(user with { Username = $"round-{round}" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingBranches
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                }))
                .ToList();
            release.SetResult();
            commitCounts.Add(
                (await Task.WhenAll(commits))
                    .Count(outcome => outcome.Match(committed => true, _ => false))
            );
        }

        Assert.Equal(new[] { 1 }, commitCounts.Distinct());
    }

    [Fact]
    public async Task Commit_IsReadByOtherMemories_WhenItsMemoryStoodIdleThroughTwoMerges()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var idleMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var busyMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var earlyBranch = idleMemory.Branches()
            .Branch();
        await earlyBranch.Save(
            new User(Guid.NewGuid(), "early")
        );
        await earlyBranch.Commit();
        // A commit of more than 256 entities merges the log at once, so each round starts a log of its own.
        foreach (var round in Enumerable.Range(0, 2))
        {
            var mergingBranch = busyMemory.Branches()
                .Branch();
            foreach (var index in Enumerable.Range(0, 257))
                await mergingBranch.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await mergingBranch.Commit();
        }
        var lateUser = new User(Guid.NewGuid(), "late");
        var committingBranch = idleMemory.Branches()
            .Branch();
        await committingBranch.Save(lateUser);
        await committingBranch.Commit();

        Assert.Equal(
            lateUser,
            await new DeterminismVerifyingMemory(
                new FileMemory(directory, new ExampleBlueprint())
            )
                .Entity<User>(lateUser.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsWhatAnotherMemoryCommitted_WhenItStoodIdleThroughTwoMerges()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var idleMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var busyMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var user = new User(Guid.NewGuid(), "early");
        var earlyBranch = idleMemory.Branches()
            .Branch();
        await earlyBranch.Save(user);
        await earlyBranch.Commit();
        foreach (var round in Enumerable.Range(0, 2))
        {
            var mergingBranch = busyMemory.Branches()
                .Branch();
            await mergingBranch.Save(user with { Username = $"changed in round {round}" });
            foreach (var index in Enumerable.Range(0, 256))
                await mergingBranch.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await mergingBranch.Commit();
        }

        Assert.Equal(
            user with { Username = "changed in round 1" },
            await idleMemory.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Recall_Projection_AsksTheQueryOnce()
    {
        var askings = new List<int>();

        await new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleBlueprint()
        )
            .Projection(
                new TimesAskedQuery(askings)
            );

        Assert.Equal([1], askings);
    }
}
