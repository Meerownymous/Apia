using System.Text;
using Apia.Memory;
using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>Tests of the commit log of a file memory.</summary>
// Each commit is one frame, and a frame that was cut short does not count.
public sealed class FileCommitLogTests
{
    [Fact]
    public async Task Commit_LeavesTheIndexAsItStands_WhenItChangesOneEntity()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var users = Enumerable.Range(0, 2000)
            .Select(index => new User(Guid.NewGuid(), $"seeded {index}"))
            .ToList();
        var seedingBranch = memory.NewBranch();
        foreach (var user in users)
            await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var indexedBytes = await System.IO.File.ReadAllBytesAsync(
            Path.Combine(directory, "Apia.Tests.Entities.User.ids")
        );
        var changingBranch = memory.NewBranch();
        await changingBranch.Save(users[500] with { Username = "changed" });
        await changingBranch.Commit();

        Assert.Equal(
            indexedBytes,
            await System.IO.File.ReadAllBytesAsync(
                Path.Combine(directory, "Apia.Tests.Entities.User.ids")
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
        ).NewBranch();
        await committingBranch.Save(user);
        await committingBranch.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        await cut.Save(user with { Username = "cut short" });
        await cut.Commit();
        // The system stopped while the frame was written. Only the first half is on the disk, and the commit did
        // nothing after it.
        var writtenBytes = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. wholeBytes, .. writtenBytes[wholeBytes.Length..(wholeBytes.Length + (writtenBytes.Length - wholeBytes.Length) / 2)]]);

        Assert.Equal(
            user,
            await new DeterminismVerifyingMemory(
                new FileMemory(directory, new ExampleBlueprint())
            ).Entities<User>()
                .Entity(user.UserId)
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
        ).NewBranch();
        await committingBranch.Save(user);
        await committingBranch.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var spoiledBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        await spoiledBranch.Save(user with { Username = "spoiled" });
        await spoiledBranch.Commit();
        // The frame has its full length on the disk, but with wrong bytes, and the commit did nothing after it.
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
            ).Entities<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsTheCommitsAroundAFrameCutShort()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var before = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        await before.Save(
            new User(Guid.NewGuid(), "before")
        );
        await before.Commit();
        var log = Directory.EnumerateFiles(directory, ".apia.*.log")
            .Single();
        var wholeBytes = await System.IO.File.ReadAllBytesAsync(log);
        var cut = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        await cut.Save(
            new User(Guid.NewGuid(), "cut short")
        );
        await cut.Commit();
        var writtenBytes = await System.IO.File.ReadAllBytesAsync(log);
        await System.IO.File.WriteAllBytesAsync(log, [.. wholeBytes, .. writtenBytes[wholeBytes.Length..(wholeBytes.Length + (writtenBytes.Length - wholeBytes.Length) / 2)]]);
        // The next commit continues after the last complete frame.
        var after = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        await after.Save(
            new User(Guid.NewGuid(), "after")
        );
        await after.Commit();

        Assert.Equal(
            new[] { "after", "before" },
            (
                await new DeterminismVerifyingMemory(
                    new FileMemory(directory, new ExampleBlueprint())
                ).Entities<User>()
                    .All()
                    .ToListAsync()
            ).Select(user => user.Username)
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
        var seedingBranch = writingMemory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        await readingMemory.Entities<User>()
            .Entity(user.UserId);
        // These are more changes than the log may have, so the other memory merges the log into the index and starts a
        // new one.
        var mergingBranch = writingMemory.NewBranch();
        await mergingBranch.Save(user with { Username = "merged" });
        foreach (var index in Enumerable.Range(0, 1100))
            await mergingBranch.Save(
                new User(Guid.NewGuid(), $"beside {index}")
            );
        await mergingBranch.Commit();
        var laterBranch = writingMemory.NewBranch();
        await laterBranch.Save(user with { Username = "latest" });
        await laterBranch.Commit();

        Assert.Equal(
            user with { Username = "latest" },
            await readingMemory.Entities<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task State_EndsAheadOfAFrameCutShort_ThoughAWholeFrameFollowsIt()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            var log = new FileCommitLog(directory);
            await log.Append(
                await log.State(),
                new PostChanges("first"),
                []
            );
            var firstState = await log.State();
            await log.Append(
                await log.State(),
                new PostChanges("second"),
                []
            );
            var secondState = await log.State();
            await log.Append(
                await log.State(),
                new PostChanges("third"),
                []
            );
            // After a crash, the bytes of the second frame are missing, but the third frame is on the disk.
            await using (var file = new FileStream(firstState.Log, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            {
                file.Seek(secondState.Length - 40, SeekOrigin.Begin);
                file.WriteByte(0);
            }
            Assert.Equal(
                firstState.Sequence,
                (
                    await new FileCommitLog(directory)
                        .State()
                ).Sequence
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Flush_LeavesEveryAppendedFrameReadable()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            var log = new FileCommitLog(directory);
            await log.Append(
                await log.State(),
                new PostChanges("first"),
                []
            );
            await log.Append(
                await log.State(),
                new PostChanges("second"),
                []
            );
            await log.Flush();
            Assert.Equal(
                2,
                (
                    await new FileCommitLog(directory)
                        .State()
                ).ChangeCount
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Entities_Entity_ReturnsTheLatestEntity_WhenAMemoryOverTheDirectoryStartsAfresh()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleBlueprint());
        var user = new User(Guid.NewGuid(), "first");
        // Each commit erases the bytes of the one before it, which are in an earlier frame of the log.
        foreach (var username in new[] { "first", "second", "third" })
        {
            var branch = memory.NewBranch();
            await branch.Save(user with { Username = username });
            await branch.Commit();
        }

        Assert.Equal(
            user with { Username = "third" },
            await new FileMemory(directory, new ExampleBlueprint())
                .Entities<User>()
                .Entity(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Fact]
    public async Task State_EndsAheadOfAFrameWhoseEntityIsSpoiled_WhereNoLaterFrameReplacesIt()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            var log = new FileCommitLog(directory);
            await log.Append(
                await log.State(),
                new PostChanges("first"),
                []
            );
            var firstState = await log.State();
            await log.Append(
                await log.State(),
                new PostChanges("second"),
                []
            );
            await log.Append(
                await log.State(),
                new PostChanges("third"),
                []
            );
            var text = await System.IO.File.ReadAllTextAsync(firstState.Log);
            await System.IO.File.WriteAllTextAsync(
                firstState.Log,
                text.Replace("second", "      ")
            );
            Assert.Equal(
                firstState.Sequence,
                (
                    await new FileCommitLog(directory)
                        .State()
                ).Sequence
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData('F')]
    [InlineData('G')]
    public async Task State_Throws_WhereAFrameOfAnEarlierVersionStands(char letter)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}")
        ).FullName;
        try
        {
            var change = $"R\tposts\tPost\t{Guid.NewGuid():N}\n";
            await System.IO.File.WriteAllTextAsync(
                Path.Combine(directory, ".apia.1.log"),
                $"{0:D19}\n{letter} {1:D19} {change.Length:D19}\n{change}{new string('0', 32)}\n"
            );
            await Assert.ThrowsAsync<InvalidOperationException>(
                new FileCommitLog(directory)
                    .State
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task State_Throws_WhereAWholeFrameHoldsAnUnknownLine()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            // An earlier version wrote the removal like this if the name of the directory had a tab in it.
            await Assert.ThrowsAsync<InvalidOperationException>(
                new OneFrameCommitLog(directory, $"R\tposts of a\ttab\tPost\t{Guid.NewGuid():N}")
                    .State
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task State_ReadsAUsualPathAsAnEarlierVersionWroteIt()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            Assert.Equal(
                ["C:\\new\\tenants 100%"],
                (
                    await new OneFrameCommitLog(directory, $"R\tC:\\new\\tenants 100%\tPost\t{Guid.NewGuid():N}")
                        .State()
                ).EntityLogs.Values
                    .Select(entity => entity.Directory)
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Append_WritesAUsualPathAsItStands()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-log-{Guid.NewGuid():N}");
        try
        {
            var log = new FileCommitLog(directory);
            await log.Append(
                await log.State(),
                [new EntityRemoval("C:\\new\\tenants 100%", "Post", Guid.NewGuid())],
                []
            );
            Assert.Contains(
                "R\tC:\\new\\tenants 100%\tPost\t",
                await System.IO.File.ReadAllTextAsync(
                    (await log.State()).Log
                )
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
