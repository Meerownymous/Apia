using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>The commit log of a file memory: one frame per commit, a frame cut short counts for nothing.</summary>
public sealed class FileCommitLogTests
{
    [Fact]
    public async Task Commit_LeavesTheIndexAsItStands_WhenItChangesOneEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var users = Enumerable.Range(0, 1000)
            .Select(index => new User(Guid.NewGuid(), $"seeded {index}"))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var user in users)
            await seeding.Save(user);
        await seeding.Commit();
        var indexed = await System.IO.File.ReadAllBytesAsync(
            Path.Combine(directory, "User.index")
        );
        var changing = memory.Branches()
            .Branch();
        await changing.Save(users[500] with { Username = "changed" });
        await changing.Commit();

        Assert.Equal(
            indexed,
            await System.IO.File.ReadAllBytesAsync(
                Path.Combine(directory, "User.index")
            )
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheEarlierEntity_WhenTheLastFrameIsCutShort()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "committed");
        var committing = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await committing.Save(user);
        await committing.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var whole = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await cut.Save(user with { Username = "cut short" });
        await cut.Commit();
        // The system stopped while the frame was written: only its first half reached the disk, and nothing the
        // commit would have done after it.
        var written = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. whole, .. written[whole.Length..(whole.Length + (written.Length - whole.Length) / 2)]]);

        Assert.Equal(
            user,
            await new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
                .Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheEarlierEntity_WhenTheChecksumOfTheLastFrameFails()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "committed");
        var committing = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await committing.Save(user);
        await committing.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var whole = await System.IO.File.ReadAllBytesAsync(log);
        var spoiled = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await spoiled.Save(user with { Username = "spoiled" });
        await spoiled.Commit();
        // The frame stands at its full length, but the disk holds other bytes than the ones written, and nothing
        // the commit would have done after it.
        var written = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(
            log,
            [
                .. whole,
                .. System.Text.Encoding.UTF8.GetBytes(
                    System.Text.Encoding.UTF8.GetString(written[whole.Length..])
                        .Replace("\"spoiled\"", "\"spoilt!\"")
                )
            ]
        );

        Assert.Equal(
            user,
            await new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
                .Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Vault_All_ReturnsTheCommitsAroundAFrameCutShort()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var before = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await before.Save(
            new User(Guid.NewGuid(), "before")
        );
        await before.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var whole = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await cut.Save(
            new User(Guid.NewGuid(), "cut short")
        );
        await cut.Commit();
        var written = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. whole, .. written[whole.Length..(whole.Length + (written.Length - whole.Length) / 2)]]);
        // The next commit goes on from the last whole frame.
        var after = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        await after.Save(
            new User(Guid.NewGuid(), "after")
        );
        await after.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
                    .Recall()
                    .Vault<User>()
                    .All()
                    .ToListAsync()
            )
                .Select(user => user.Username)
                .Order()
        );
    }

    [Fact]
    public async Task Vault_Entity_ReturnsTheLatestEntity_WhenAnotherMemoryOverTheDirectoryMergedTheLog()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var reading = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var writing = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
        var user = new User(Guid.NewGuid(), "first");
        var seeding = writing.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        await reading.Recall()
            .Vault<User>()
            .Entity(user.UserId);
        // More changes than the log holds: the other memory merges the log into the index and starts a new one.
        var merging = writing.Branches()
            .Branch();
        await merging.Save(user with { Username = "merged" });
        foreach (var index in Enumerable.Range(0, 300))
            await merging.Save(
                new User(Guid.NewGuid(), $"beside {index}")
            );
        await merging.Commit();
        var later = writing.Branches()
            .Branch();
        await later.Save(user with { Username = "latest" });
        await later.Commit();

        Assert.Equal(
            user with { Username = "latest" },
            await reading.Recall()
                .Vault<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }
}
