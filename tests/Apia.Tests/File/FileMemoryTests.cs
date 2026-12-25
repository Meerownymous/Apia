using Apia.Memory;
using Apia.File;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.File;

/// <summary>Tests of what only File does, such as after a failed write or with two memories in one directory.</summary>
public sealed class FileMemoryTests
{
    [Fact]
    public async Task All_HoldsThePostAnotherMemoryRewrote_WherePostsAreSeldomWritten()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var reading = new SeldomWrittenFileMemory(directory);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await reading.CommitOrThrow(branch => branch.Save(post));
        await reading.Entities<Post>()
            .All()
            .ToListAsync();
        await new SeldomWrittenFileMemory(directory)
            .CommitOrThrow(branch => branch.Save(post with { Content = "second" }));

        Assert.Equal(
            "second",
            await reading.Entities<Post>()
                .All()
                .Select(stored => stored.Content)
                .SingleAsync()
        );
    }

    [Theory]
    [InlineData("User.index")]
    [InlineData("User.entities")]
    [InlineData("User.json")]
    public async Task Entities_Entity_Throws_WhereAnEarlierVersionWroteTheDirectory(string file)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        // This is the head of an index without entities.
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, file),
            $"{0:D19} {0:D19} {0:D19} {1:D19}\n"
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new FileMemory(directory, new ExampleBlueprint())
                .Entities<User>()
                .Entity(Guid.NewGuid())
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsEachEntity_WhereTwoOfOneNameLeftTheLog()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var id = Guid.NewGuid();
        IMemory memory = new FileMemory(directory, new SharedNameBlueprint());
        // A commit of more than 1024 entities merges the log into the files of the entities.
        await memory.CommitOrThrow(async branch =>
        {
            await branch.Save(
                new Entities.Sales.Customer(id, "Ada")
            );
            await branch.Save(
                new Entities.Shipping.Customer(id, "1 Main Street")
            );
            foreach (var index in Enumerable.Range(0, 1024))
                await branch.Save(
                    new Entities.Sales.Customer(Guid.NewGuid(), $"customer {index}")
                );
        });
        var reopenedMemory = new FileMemory(directory, new SharedNameBlueprint());
        var buyer = await reopenedMemory.Entities<Entities.Sales.Customer>()
            .EntityOrThrow(id);

        Assert.Equal(
            ("Ada", "1 Main Street", 2),
            (
                buyer.Name,
                (
                    await reopenedMemory.Entities<Entities.Shipping.Customer>()
                        .EntityOrThrow(id)
                ).Address,
                Directory.GetFiles(directory, "*.ids")
                    .Count(file => file.EndsWith("Customer.ids", StringComparison.Ordinal))
            )
        );
    }

    [Fact]
    public async Task Commit_Throws_WhenAnEntityCannotBeSerialised()
    {
        var branch = new DeterminismVerifyingMemory(
            new FileMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
                new ExampleBlueprint()
            )
        ).NewBranch();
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
        var earlierBranch = memory.NewBranch();
        await earlierBranch.Save(measuredMeasurement);
        await earlierBranch.Commit();
        var laterBranch = memory.NewBranch();
        await laterBranch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await laterBranch.Commit(); } catch (ArgumentException) { }

        Assert.Equal(
            measuredMeasurement,
            await memory.Entities<Measurement>()
                .Entity(measuredMeasurement.MeasurementId)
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
        var branch = memory.NewBranch();
        await branch.Save(user);
        await branch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await branch.Commit(); } catch (ArgumentException) { }

        Assert.True(
            await memory.Entities<User>()
                .Entity(user.UserId)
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(touchedUser);
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "untouched")
        );
        await seedingBranch.Commit();
        // The bytes of the entity that no commit changes are damaged in place. A commit that rewrote them would have to
        // parse them and fail, or would remove the damage.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllTextAsync(
                stored,
                (await System.IO.File.ReadAllTextAsync(stored))
                    .Replace("\"untouched\"", "###########")
            );
        var touchingBranch = memory.NewBranch();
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
        var seedingBranch = memory.NewBranch();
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
        // Every rewrite leaves the old bytes behind. So these commits make the file many times larger than its current
        // entities, and it is compacted on the way.
        // Each commit changes more entities than the log may have, so each one is merged into the index.
        var otherIds = Enumerable.Range(0, 1100)
            .Select(_ => Guid.NewGuid())
            .ToList();
        foreach (var round in Enumerable.Range(0, 8))
        {
            var touchingBranch = memory.NewBranch();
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(deletedUser);
        // The remaining entities take more bytes than the deleted one, so their file is not copied.
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        var deletingBranch = memory.NewBranch();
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(changedUser);
        // The remaining entities take more bytes than the old state, so their file is not copied.
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        var changingBranch = memory.NewBranch();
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
            var branch = memory.NewBranch();
            await branch.Save(user with { Username = $"round {round}" });
            await branch.Save(
                new User(Guid.NewGuid(), $"beside round {round}")
            );
            await branch.Commit();
        }

        Assert.Equal(
            user with { Username = "round 49" },
            await memory.Entities<User>()
                .Entity(user.UserId)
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
        // These are ten thousand even ids in the order of the index. So the index is longer than two blocks of 4096
        // lines, and each odd id falls between two of them.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seedingBranch = memory.NewBranch();
        foreach (var (id, name) in users)
            await seedingBranch.Save(
                new User(id, name)
            );
        await seedingBranch.Commit();
        var changingBranch = memory.NewBranch();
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
                await memory.Entities<User>()
                    .All()
                    .ToListAsync()
            ).OrderBy(user => user.UserId)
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
        // These are ten thousand even ids in the order of the index. So the index is longer than two blocks of 4096
        // lines, and each odd id falls between two of them.
        var users = Enumerable.Range(0, 10_000)
            .ToDictionary(index => Guid.ParseExact($"{2 * index + 2:x32}", "N"), index => $"seeded {index}");
        var seedingBranch = memory.NewBranch();
        foreach (var (id, name) in users)
            await seedingBranch.Save(
                new User(id, name)
            );
        await seedingBranch.Commit();
        var changingBranch = memory.NewBranch();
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
        // These are more changes than the log may have, so this commit merges the log into the index. The changes at
        // the borders of the blocks are among them.
        var mergingBranch = memory.NewBranch();
        foreach (var index in Enumerable.Range(1000, 1100))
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
                await memory.Entities<User>()
                    .All()
                    .ToListAsync()
            ).OrderBy(user => user.UserId)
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
        // Every entity is written with a long text and then with a short one. So less than half of the bytes are
        // current, and the next merge compacts the file.
        foreach (var round in new[] { "seeded with a name long enough to outweigh the short one", "" })
        {
            var writingBranch = memory.NewBranch();
            foreach (var (id, name) in users)
                await writingBranch.Save(
                    new User(id, $"{name}{round}")
                );
            await writingBranch.Commit();
        }
        var changingBranch = memory.NewBranch();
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
        // These are more changes than the log may have, so this commit merges the log into the index. The changes at
        // the borders of the blocks are among them.
        var mergingBranch = memory.NewBranch();
        foreach (var index in Enumerable.Range(1000, 1100))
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
                await memory.Entities<User>()
                    .All()
                    .ToListAsync()
            ).OrderBy(user => user.UserId)
        );
    }

    [Fact]
    public async Task Entities_All_HandsOutTheFirstEntitiesBeforeReadingTheLast()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var seedingBranch = memory.NewBranch();
        foreach (var (index, name) in new[] { (1, "first"), (2, "second"), (3, "third") })
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    name
                )
            );
        await seedingBranch.Commit();
        // The last entity in the index is damaged in place, so it cannot be parsed and everything else stays as it is.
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
                memory.Entities<User>()
                    .All()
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
        var seedingBranch = memory.NewBranch();
        foreach (var index in Enumerable.Range(1, 10))
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"seeded {index}"
                )
            );
        await seedingBranch.Commit();
        await using var reading = memory.Entities<User>()
            .All()
            .GetAsyncEnumerator();
        await reading.MoveNextAsync();
        var changingBranch = memory.NewBranch();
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
            ).ToList();
        var seedingBranch = memory.NewBranch();
        foreach (var user in seededUsers)
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var readUsers = new List<User>();
        await using (var reading = memory.Entities<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            readUsers.Add(reading.Current);
            // The reader has already passed both entities, but their old bytes must stay until it ends.
            var changingBranch = memory.NewBranch();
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(deletedUser);
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        await using (var reading = memory.Entities<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deletingBranch = memory.NewBranch();
            await deletingBranch.Delete<User>(deletedUser.UserId);
            await deletingBranch.Commit();
        }
        var next = memory.NewBranch();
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(deletedUser);
        foreach (var number in Enumerable.Range(0, 10))
            await seedingBranch.Save(
                new User(Guid.NewGuid(), $"a name that stays, number {number}")
            );
        await seedingBranch.Commit();
        await using (var reading = memory.Entities<User>()
            .All()
            .GetAsyncEnumerator()
        )
        {
            await reading.MoveNextAsync();
            var deletingBranch = memory.NewBranch();
            await deletingBranch.Delete<User>(deletedUser.UserId);
            await deletingBranch.Commit();
        }
        // A new memory knows nothing of the first one, so it finds the waiting erasure only in the directory.
        var next = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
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
        var earlierBranch = memory.NewBranch();
        await earlierBranch.Save(
            new User(Guid.NewGuid(), "before")
        );
        await earlierBranch.Commit();
        // The commit writes a user first, and then fails at a measurement that cannot be written as JSON.
        var failingBranch = memory.NewBranch();
        await failingBranch.Save(
            new User(Guid.NewGuid(), "failed")
        );
        await failingBranch.Save(
            new Measurement(Guid.NewGuid(), double.NaN)
        );
        try { await failingBranch.Commit(); } catch (ArgumentException) { }
        var laterBranch = memory.NewBranch();
        await laterBranch.Save(
            new User(Guid.NewGuid(), "after")
        );
        await laterBranch.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await memory.Entities<User>()
                    .All()
                    .ToListAsync()
            ).Select(user => user.Username)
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
        ).NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var commitCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 10))
        {
            var racingMemorizing = Enumerable.Range(0, 4)
                .Select(_ =>
                    new DeterminismVerifyingMemory(
                        new FileMemory(directory, new ExampleBlueprint())
                    ).NewBranch()
                ).ToList();
            foreach (var branch in racingMemorizing)
            {
                await branch.Entities<User>()
                    .Entity(user.UserId);
                await branch.Save(user with { Username = $"round-{round}" });
            }
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Held in a variable: the commits have to be scheduled and waiting
            // before the gate opens, or they start one after another and never race at all.
            var commits = racingMemorizing
                .Select(branch => Task.Run(async () =>
                {
                    await release.Task;
                    return await branch.Commit();
                })).ToList();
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
        var earlyBranch = idleMemory.NewBranch();
        await earlyBranch.Save(
            new User(Guid.NewGuid(), "early")
        );
        await earlyBranch.Commit();
        // A commit of more than 1024 entities merges the log at once, so each round starts a log of its own.
        foreach (var round in Enumerable.Range(0, 2))
        {
            var mergingBranch = busyMemory.NewBranch();
            foreach (var index in Enumerable.Range(0, 1025))
                await mergingBranch.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await mergingBranch.Commit();
        }
        var lateUser = new User(Guid.NewGuid(), "late");
        var committingBranch = idleMemory.NewBranch();
        await committingBranch.Save(lateUser);
        await committingBranch.Commit();

        Assert.Equal(
            lateUser,
            await new DeterminismVerifyingMemory(
                new FileMemory(directory, new ExampleBlueprint())
            ).Entities<User>()
                .Entity(lateUser.UserId)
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
        var earlyBranch = idleMemory.NewBranch();
        await earlyBranch.Save(user);
        await earlyBranch.Commit();
        foreach (var round in Enumerable.Range(0, 2))
        {
            var mergingBranch = busyMemory.NewBranch();
            await mergingBranch.Save(user with { Username = $"changed in round {round}" });
            foreach (var index in Enumerable.Range(0, 1024))
                await mergingBranch.Save(
                    new User(Guid.NewGuid(), $"round {round} {index}")
                );
            await mergingBranch.Commit();
        }

        Assert.Equal(
            user with { Username = "changed in round 1" },
            await idleMemory.Entities<User>()
                .Entity(user.UserId)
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
        ).Recall()
            .Projection(
                new TimesAskedQuery(askings)
            );

        Assert.Equal([1], askings);
    }

    [Theory]
    [InlineData("a tab\there")]
    [InlineData("a newline\nhere")]
    [InlineData("a return\rhere")]
    [InlineData("an escape\u001bthere")]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public async Task Entities_All_ReturnsEveryCommit_WhateverThePathHolds(string folder)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}", folder);
        var memory = new FileMemory(directory, new ExampleBlueprint());
        var counts = new List<int>();
        // The second commit is too large for the log and merges it, and the third one starts with a new log.
        foreach (var userCount in new[] { 10, 1100, 10 })
        {
            await memory.CommitOrThrow(async branch =>
            {
                foreach (var index in Enumerable.Range(0, userCount))
                    await branch.Save(
                        new User(Guid.NewGuid(), $"user {index}")
                    );
            });
            counts.Add(
                await new FileMemory(directory, new ExampleBlueprint())
                    .Entities<User>()
                    .All()
                    .CountAsync()
            );
        }

        Assert.Equal(
            new[] { 10, 1110, 1120 },
            counts
        );
    }
}
