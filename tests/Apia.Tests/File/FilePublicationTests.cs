using Apia.File;
using Xunit;

namespace Apia.Tests.File;

/// <summary>A publication of one directory finishes what it recorded, whatever stopped it part-way.</summary>
public sealed class FilePublicationTests
{
    [Fact]
    public async Task Resume_FinishesThePublication_WhenAMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")).FullName;
        var publication = new FilePublication(directory);
        var first = Path.Combine(directory, "first.pending");
        var second = Path.Combine(directory, "second.pending");
        // A directory stands where the second file lands, so the move onto it fails after the first has gone out.
        var blocked = Directory.CreateDirectory(Path.Combine(directory, "second")).FullName;
        await System.IO.File.WriteAllTextAsync(first, "first");
        await System.IO.File.WriteAllTextAsync(second, "second");
        publication.Stage(new PendingMove(first, Path.Combine(directory, "first")));
        publication.Stage(new PendingMove(second, blocked));
        try { await publication.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        // A failed commit discards its publication, as FileCommitStep does.
        await publication.Discard();
        Directory.Delete(blocked);
        await publication.Resume();

        Assert.Equal("second", await System.IO.File.ReadAllTextAsync(blocked));
    }

    [Fact]
    public async Task Resume_ErasesTheNamedBytes_WhenAMoveFailedPartWay()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")).FullName;
        var publication = new FilePublication(directory);
        var kept = Path.Combine(directory, "kept");
        var pending = Path.Combine(directory, "next.pending");
        // A directory stands where the moved file lands, so the publication fails before it erases.
        var blocked = Directory.CreateDirectory(Path.Combine(directory, "next")).FullName;
        await System.IO.File.WriteAllTextAsync(kept, "visible secret");
        await System.IO.File.WriteAllTextAsync(pending, "next");
        publication.Stage(new PendingMove(pending, blocked));
        publication.Stage(new Erasure(kept, 8, 6, new Readers("Kept", 1)));
        try { await publication.Publish(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        await publication.Discard();
        Directory.Delete(blocked);
        await publication.Resume();

        Assert.Equal("visible       ", await System.IO.File.ReadAllTextAsync(kept));
    }

    [Fact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public async Task Resume_Throws_WhenTheRecordCannotBeDeleted()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")).FullName;
        var kept = Path.Combine(directory, "kept");
        await System.IO.File.WriteAllTextAsync(kept, "visible secret");
        // A finished record whose erasure is done once; left standing, it would erase again on every later run.
        await System.IO.File.WriteAllTextAsync(Path.Combine(directory, ".apia.publication"), $"E\t{kept}\t8\t6\tKept\t1\n.\n");
        // A directory that refuses to give up its entries keeps the record where it is.
        System.IO.File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => new FilePublication(directory).Resume());
        }
        finally
        {
            System.IO.File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
