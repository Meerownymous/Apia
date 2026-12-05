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
}
