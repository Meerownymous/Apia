namespace Apia.Memory.Blobs;

/// <summary>Content of a sent file that its storage copies by itself.</summary>
/// <remarks>Ids from Guid.CreateVersion7 tell how old a file is, and writing removes files whose URL expired over a day ago.</remarks>
// The sent file stays, so a use case can save it again after a stale commit. It reads the copy back, because only the
// contents know whether they belong to the same storage.
public sealed class CopiedContent(
    Func<Task<Stream>> rawData,
    Func<Guid, Task> copy,
    Func<Guid, Task> removeCopy,
    Func<Guid, Task> removeFilesBelow,
    TimeSpan validFor
)
    : ContentEnvelope(
        rawData,
        async (contents, location) =>
        {
            await copy(location);
            if (!await IsInContents(contents, location, removeCopy))
                await WriteFromStream(rawData, contents, location, removeCopy);
            await RemoveLeftovers(removeFilesBelow, validFor);
        }
    )
{
    private const int KEPT_DAYS = 1;

    private static async Task<bool> IsInContents(IContents contents, Guid location, Func<Guid, Task> removeCopy)
    {
        var isIn = true;
        try
        {
            await using var raw = await contents.RawData(location);
        }
        catch (MissingRawDataException)
        {
            isIn = false;
        }
        catch
        {
            await removeCopy(location);
            throw;
        }
        return isIn;
    }

    private static async Task WriteFromStream(
        Func<Task<Stream>> rawData, IContents contents, Guid location, Func<Guid, Task> removeCopy
    )
    {
        await removeCopy(location);
        await using var raw = await rawData();
        await contents.Write(location, raw);
    }

    private static async Task RemoveLeftovers(Func<Guid, Task> removeFilesBelow, TimeSpan validFor)
    {
        try
        {
            await removeFilesBelow(
                Guid.CreateVersion7(
                    DateTimeOffset.UtcNow.AddDays(-KEPT_DAYS) - validFor
                )
            );
        }
        catch (Exception)
        {
        }
    }
}
