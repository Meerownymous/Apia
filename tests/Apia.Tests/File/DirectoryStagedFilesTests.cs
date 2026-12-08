using Apia.File;
using Xunit;

namespace Apia.Tests.File;

/// <summary>The staged files of one directory finish what they recorded, whatever stopped them part-way.</summary>
public sealed class DirectoryStagedFilesTests
{
    [Fact]
    public async Task Resume_FinishesThePublication_WhenAMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var staged = new DirectoryStagedFiles(
            directory,
            new DirectoryGuard(
                directory,
                ".apia.visible",
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var first = Path.Combine(directory, "first.pending");
        var second = Path.Combine(directory, "second.pending");
        // A directory stands where the second file lands, so the move onto it fails after the first has gone out.
        var blocked = Directory.CreateDirectory(
            Path.Combine(directory, "second")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(first, "first");
        await System.IO.File.WriteAllTextAsync(second, "second");
        staged.Stage(
            [
                new PendingMove(
                    first,
                    Path.Combine(directory, "first")
                )
            ]
        );
        staged.Stage(
            [
                new PendingMove(second, blocked)
            ]
        );
        try { await staged.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        // A failed commit discards its staged files, as FileCommitStep does.
        await staged.Discard();
        Directory.Delete(blocked);
        await staged.Resume();

        Assert.Equal(
            "second",
            await System.IO.File.ReadAllTextAsync(blocked)
        );
    }

    [Fact]
    public async Task Publish_ErasesTheNamedBytes_WhenAnEarlierMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var staged = new DirectoryStagedFiles(
            directory,
            new DirectoryGuard(
                directory,
                ".apia.visible",
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var kept = Path.Combine(directory, "kept");
        var pending = Path.Combine(directory, "next.pending");
        // A directory stands where the moved file lands, so the publication fails before it erases.
        var blocked = Directory.CreateDirectory(
            Path.Combine(directory, "next")
        ).FullName;
        await System.IO.File.WriteAllTextAsync(kept, "visible secret");
        await System.IO.File.WriteAllTextAsync(pending, "next");
        staged.Stage(
            [
                new PendingMove(pending, blocked)
            ]
        );
        staged.Stage(
            [
                new Erasure(
                    kept,
                    8,
                    6,
                    new Readers(directory, "Kept", 1)
                )
            ]
        );
        try { await staged.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        await staged.Discard();
        Directory.Delete(blocked);
        await staged.Resume();
        // The next commit's publication settles what the interrupted one kept.
        await staged.Publish();

        Assert.Equal(
            "visible       ",
            await System.IO.File.ReadAllTextAsync(kept)
        );
    }

    [Fact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public async Task Resume_Throws_WhenTheRecordCannotBeMoved()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
        ).FullName;
        var kept = Path.Combine(directory, "kept");
        await System.IO.File.WriteAllTextAsync(kept, "visible secret");
        // A finished record; left standing, it would finish its steps again on every later run.
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(directory, ".apia.publication"),
            $"E\t{kept}\t8\t6\t{directory}\tKept\t1\n.\n"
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
                new DirectoryStagedFiles(
                    directory,
                    new DirectoryGuard(
                        directory,
                        ".apia.visible",
                        new SemaphoreSlim(1, 1)
                    ),
                    new FileCommitLog(directory)
                )
                    .Resume()
            );
        }
        finally
        {
            System.IO.File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
