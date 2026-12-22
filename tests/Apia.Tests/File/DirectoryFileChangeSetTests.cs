using Apia.File;
using Apia.Memory.Store;
using OneOf;
using Xunit;

namespace Apia.Tests.File;

/// <summary>The change set of one directory finishes what it recorded, whatever stopped it part-way.</summary>
public sealed class DirectoryFileChangeSetTests
{
    [Fact]
    public async Task Resume_FinishesThePublication_WhenAMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new DirectoryGuard(
                directory,
                ".apia.visible",
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var firstPath = Path.Combine(directory, "first.pending");
        var secondPath = Path.Combine(directory, "second.pending");
        // A directory stands where the second file lands, so the move onto it fails after the first has gone out.
        var blockedPath = Directory.CreateDirectory(
            Path.Combine(directory, "second")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(firstPath, "first");
        await System.IO.File.WriteAllTextAsync(secondPath, "second");
        changeSet.Stage(
            [
                new PendingMove(
                    firstPath,
                    Path.Combine(directory, "first")
                )
            ]
        );
        changeSet.Stage(
            [
                new PendingMove(secondPath, blockedPath)
            ]
        );
        try { await changeSet.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        // Discarded, as after a commit that fails.
        await changeSet.Discard();
        Directory.Delete(blockedPath);
        await changeSet.Resume();

        Assert.Equal(
            "second",
            await System.IO.File.ReadAllTextAsync(blockedPath)
        );
    }

    [Fact]
    public async Task Publish_ErasesTheNamedBytes_WhenAnEarlierMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new DirectoryGuard(
                directory,
                ".apia.visible",
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var keptPath = Path.Combine(directory, "kept");
        var pendingPath = Path.Combine(directory, "next.pending");
        // A directory stands where the moved file lands, so the publication fails before it erases.
        var blockedPath = Directory.CreateDirectory(
            Path.Combine(directory, "next")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(keptPath, "visible secret");
        await System.IO.File.WriteAllTextAsync(pendingPath, "next");
        changeSet.Stage(
            [
                new PendingMove(pendingPath, blockedPath)
            ]
        );
        changeSet.Stage(
            [
                new Erasure(
                    keptPath,
                    8,
                    6,
                    new Readers(directory, "Kept", 1)
                )
            ]
        );
        try { await changeSet.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        await changeSet.Discard();
        Directory.Delete(blockedPath);
        await changeSet.Resume();
        // The next publication settles what the interrupted one kept.
        await changeSet.Publish();

        Assert.Equal(
            "visible       ",
            await System.IO.File.ReadAllTextAsync(keptPath)
        );
    }

    [Fact]
    public async Task Publish_LeavesTheReplacedBytes_UntilTheFrameIsFlushed()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        await new StagedErasureChangeSet(directory)
            .Publish();

        Assert.Equal(
            "visible secret",
            await System.IO.File.ReadAllTextAsync(
                Path.Combine(directory, "kept")
            )
        );
    }

    [Fact]
    public async Task Publish_ErasesTheReplacedBytes_WhenTheChangeSetIsEmpty()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var changeSet = new StagedErasureChangeSet(directory);
        await changeSet.Publish();
        await changeSet.Publish();

        Assert.Equal(
            "visible       ",
            await System.IO.File.ReadAllTextAsync(
                Path.Combine(directory, "kept")
            )
        );
    }

    [Fact]
    public async Task Publish_LeavesTheReplacedBytes_ToAStreamThatBeganWhileItWaitedForTheReaders()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var changeSet = new StagedErasureChangeSet(
            directory,
            new MarkGuard(
                Path.Combine(directory, "Kept.1.reading"),
                []
            )
        );
        await changeSet.Publish();
        await changeSet.Publish();

        Assert.Equal(
            "visible secret",
            await System.IO.File.ReadAllTextAsync(
                Path.Combine(directory, "kept")
            )
        );
    }

    [Fact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public async Task Resume_Throws_WhenTheRecordCannotBeMoved()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var keptPath = Path.Combine(directory, "kept");
        await System.IO.File.WriteAllTextAsync(keptPath, "visible secret");
        // A finished record; left standing, it would finish its steps again on every later run.
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.publication"),
            $"E\t{keptPath}\t8\t6\t{directory}\tKept\t1\n.\n"
        );
        // The lock file stands before the directory turns read-only, so the turn can still be taken.
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.visible"),
            ""
        );
        // A directory that refuses to change its entries keeps the record where it is.
        System.IO.File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() =>
                new DirectoryFileChangeSet(
                    directory,
                    new DirectoryGuard(
                        directory,
                        ".apia.visible",
                        new SemaphoreSlim(1, 1)
                    ),
                    new FileCommitLog(directory)
                ).Resume()
            );
        }
        finally
        {
            System.IO.File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Theory]
    [InlineData("M\tone field too many\tnext\tbeside")]
    [InlineData("E\tkept\tno number\t6\tfolder\tKept\t1")]
    [InlineData("L\tan unknown letter behind the escape \u001bx\tfolder\tKept\t1")]
    [InlineData("an unknown kind")]
    public async Task Resume_Throws_WhenALineOfTheRecordNamesNoStep(string damagedLine)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.publication"),
            $"{damagedLine}\n.\n"
        );

        await Assert.ThrowsAsync<InvalidOperationException>(
            new DirectoryFileChangeSet(
                directory,
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                ),
                new FileCommitLog(directory)
            ).Resume
        );
    }

    [Fact]
    public async Task Resume_LeavesTheRecordAndItsFiles_WhenALineNamesNoStep()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var pendingPath = Path.Combine(directory, "next.pending");
        await System.IO.File.WriteAllTextAsync(pendingPath, "next");
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.publication"),
            $"M\t{pendingPath}\t{Path.Combine(directory, "next")}\nan unknown kind\n.\n"
        );
        await Record.ExceptionAsync(
            new DirectoryFileChangeSet(
                directory,
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                ),
                new FileCommitLog(directory)
            ).Resume
        );

        Assert.Equal(
            [".apia.publication", "next.pending"],
            Directory.GetFiles(directory)
                .Select(Path.GetFileName)
                .Order()
        );
    }

    [Fact]
    public async Task Resume_DiscardsTheRecordAndItsFiles_WhenItEndsWithinALine()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var pendingPath = Path.Combine(directory, "next.pending");
        await System.IO.File.WriteAllTextAsync(pendingPath, "next");
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.publication"),
            $"M\t{pendingPath}\t{Path.Combine(directory, "next")}\nE\tkept\t8\t6\tfolder\tKept\t"
        );
        await new DirectoryFileChangeSet(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        ).Resume();

        Assert.Empty(
            Directory.GetFiles(directory)
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1025)]
    public async Task Publish_WritesNoFile_WhenALineOfTheWaitingStepsNamesNoStep(int changeCount)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.deferred"),
            "a kind that is unknown\n"
        );
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        // One change goes into the log, and more than it holds are merged.
        changeSet.Stage(
            Enumerable.Range(0, changeCount)
                .Select<int, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(_ =>
                    new EntitySave(
                        directory,
                        "Post",
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        [(byte)'1']
                    )
                ).ToList()
        );
        await Record.ExceptionAsync(changeSet.Publish);

        Assert.Equal(
            [".apia.deferred"],
            Directory.GetFiles(directory)
                .Select(Path.GetFileName)
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1025)]
    public async Task Publish_Throws_WhenALineOfTheWaitingStepsNamesNoStep(int changeCount)
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.deferred"),
            "a kind that is unknown\n"
        );
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        // One change goes into the log, and more than it holds are merged.
        changeSet.Stage(
            Enumerable.Range(0, changeCount)
                .Select<int, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(_ =>
                    new EntitySave(
                        directory,
                        "Post",
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        [(byte)'1']
                    )
                ).ToList()
        );

        await Assert.ThrowsAsync<InvalidOperationException>(changeSet.Publish);
    }
}
