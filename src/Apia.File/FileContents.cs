using Apia.Blobs;

namespace Apia.File;

/// <summary>The raw data of a memory's blobs, one file per location under the given directory, written and read in bounded chunks.</summary>
public sealed class FileContents(string directory) : IContents
{
    private const int Chunk = 81920;

    public async Task Write(Guid location, Stream raw)
    {
        Directory.CreateDirectory(directory);
        var chunk = new byte[Chunk];
        var filled = await Filled(raw, chunk);
        // Raw data of one chunk is written through to the drive, and the commit that names it empties the drive's
        // cache for every file at once. Longer raw data is flushed once, behind its last chunk.
        var through = filled is > 0 and < Chunk;
        await using var file = new FileStream(
            Placed(location),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            0,
            through ? FileOptions.Asynchronous | FileOptions.WriteThrough : FileOptions.Asynchronous
        );
        while (filled > 0)
        {
            await file.WriteAsync(
                chunk.AsMemory(0, filled)
            );
            filled = filled == Chunk ? await Filled(raw, chunk) : 0;
        }
        if (!through)
            file.Flush(flushToDisk: true);
    }

    public Task<Stream> Content(Guid location)
    {
        try
        {
            return Task.FromResult<Stream>(
                new FileStream(
                    Placed(location),
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read | FileShare.Delete,
                    Chunk,
                    useAsync: true
                )
            );
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again.",
                missing
            );
        }
    }

    public Task Remove(IReadOnlyCollection<Guid> locations)
    {
        foreach (var location in locations)
            Delete(
                Placed(location)
            );
        return Task.CompletedTask;
    }

    private string Placed(Guid location) => Path.Combine(directory, $"{location:N}.content");

    private static void Delete(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>How many bytes of the raw data fill the chunk, fewer only where the raw data ends.</summary>
    private static ValueTask<int> Filled(Stream raw, byte[] chunk) =>
        raw.ReadAtLeastAsync(chunk, Chunk, throwOnEndOfStream: false);
}
