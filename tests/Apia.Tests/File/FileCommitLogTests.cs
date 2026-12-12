using Apia.Memory;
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
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var users = Enumerable.Range(0, 1000)
            .Select(index => new User(Guid.NewGuid(), $"seeded {index}"))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var user in users)
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var indexedBytes = await System.IO.File.ReadAllBytesAsync(
            Path.Combine(directory, "User.index")
        );
        var changingBranch = memory.Branches()
            .Branch();
        await changingBranch.Save(users[500] with { Username = "changed" });
        await changingBranch.Commit();

        Assert.Equal(
            indexedBytes,
            await System.IO.File.ReadAllBytesAsync(
                Path.Combine(directory, "User.index")
            )
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsTheEarlierEntity_WhenTheLastFrameIsCutShort()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "committed");
        var committingBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await committingBranch.Save(user);
        await committingBranch.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await cut.Save(user with { Username = "cut short" });
        await cut.Commit();
        // The system stopped while the frame was written: only its first half reached the disk, and nothing the
        // commit would have done after it.
        var writtenBytes = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. wholeBytes, .. writtenBytes[wholeBytes.Length..(wholeBytes.Length + (writtenBytes.Length - wholeBytes.Length) / 2)]]);

        Assert.Equal(
            user,
            await new DeterminismVerifyingMemory(
                new FileMemory(directory, new ExampleBlueprint())
            )
                .Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsTheEarlierEntity_WhenTheChecksumOfTheLastFrameFails()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var user = new User(Guid.NewGuid(), "committed");
        var committingBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await committingBranch.Save(user);
        await committingBranch.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var spoiledBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await spoiledBranch.Save(user with { Username = "spoiled" });
        await spoiledBranch.Commit();
        // The frame stands at its full length, but the disk holds other bytes than the ones written, and nothing
        // the commit would have done after it.
        var writtenBytes = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(
            log,
            [
                .. wholeBytes,
                .. System.Text.Encoding.UTF8.GetBytes(
                    System.Text.Encoding.UTF8.GetString(writtenBytes[wholeBytes.Length..])
                        .Replace("\"spoiled\"", "\"spoilt!\"")
                )
            ]
        );

        Assert.Equal(
            user,
            await new DeterminismVerifyingMemory(
                new FileMemory(directory, new ExampleBlueprint())
            )
                .Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsTheCommitsAroundAFrameCutShort()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var before = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await before.Save(
            new User(Guid.NewGuid(), "before")
        );
        await before.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await cut.Save(
            new User(Guid.NewGuid(), "cut short")
        );
        await cut.Commit();
        var writtenBytes = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. wholeBytes, .. writtenBytes[wholeBytes.Length..(wholeBytes.Length + (writtenBytes.Length - wholeBytes.Length) / 2)]]);
        // The next commit goes on from the last whole frame.
        var after = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        await after.Save(
            new User(Guid.NewGuid(), "after")
        );
        await after.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await new DeterminismVerifyingMemory(
                    new FileMemory(directory, new ExampleBlueprint())
                )
                    .All<User>()
                    .ToListAsync()
            )
                .Select(user => user.Username)
                .Order()
        );
    }

    [Fact]
    public async Task Entities_Entity_ReturnsTheLatestEntity_WhenAnotherMemoryOverTheDirectoryMergedTheLog()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var readingMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var writingMemory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var user = new User(Guid.NewGuid(), "first");
        var seedingBranch = writingMemory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        await readingMemory.Entity<User>(user.UserId);
        // More changes than the log holds: the other memory merges the log into the index and starts a new one.
        var mergingBranch = writingMemory.Branches()
            .Branch();
        await mergingBranch.Save(user with { Username = "merged" });
        foreach (var index in Enumerable.Range(0, 300))
            await mergingBranch.Save(
                new User(Guid.NewGuid(), $"beside {index}")
            );
        await mergingBranch.Commit();
        var laterBranch = writingMemory.Branches()
            .Branch();
        await laterBranch.Save(user with { Username = "latest" });
        await laterBranch.Commit();

        Assert.Equal(
            user with { Username = "latest" },
            await readingMemory.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }
}
