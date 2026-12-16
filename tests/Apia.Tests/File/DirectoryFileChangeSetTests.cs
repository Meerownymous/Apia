using Apia.File;
using Apia.Memory.Store;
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
        await ErasingChangeSet(directory)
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
        var changeSet = ErasingChangeSet(directory);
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
        var changeSet = ErasingChangeSet(
            directory,
            new MarkLeavingGuard(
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

    /// <summary>A change set that has staged the erasure of the second word in the file kept.</summary>
    private static DirectoryFileChangeSet ErasingChangeSet(string directory) =>
        ErasingChangeSet(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        );

    /// <summary>A change set under the guard that has staged the erasure of the second word in the file kept.</summary>
    private static DirectoryFileChangeSet ErasingChangeSet(string directory, IGuard visible)
    {
        var keptPath = Path.Combine(directory, "kept");
        System.IO.File.WriteAllText(keptPath, "visible secret");
        var changeSet = new DirectoryFileChangeSet(
            directory,
            visible,
            new FileCommitLog(directory)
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
        return changeSet;
    }

    /// <summary>A guard whose turn comes once the last reader ahead of it has left its mark.</summary>
    private sealed class MarkLeavingGuard(string markPath, List<FileStream> marks)
        : GuardEnvelope(
            new LambdaPairGuard(
                () =>
                {
                    marks.Add(
                        new FileStream(markPath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
                    );
                    return Task.CompletedTask;
                },
                () => { }
            )
        );
}
