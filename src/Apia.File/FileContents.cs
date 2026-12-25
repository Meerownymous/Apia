using Apia.Memory.Blobs;

namespace Apia.File;

/// <summary>Contents that keep the raw data of each location in one file under the given directory.</summary>
public sealed class FileContents(string directory)
    : ContentsEnvelope(
        (location, raw) => Write(directory, location, raw),
        location => Stream(directory, location),
        locations => Remove(directory, locations)
    )
{
    private const int CHUNK_BYTES = 80 * 1024;

    private static async Task Write(string directory, Guid location, Stream raw)
    {
        Directory.CreateDirectory(directory);
        var chunk = new byte[CHUNK_BYTES];
        var filledBytes = await Filled(raw, chunk);
        // Raw data that fits in one chunk is written straight to the drive, and the next flush of any file also empties
        // the drive's cache.
        // Longer raw data is flushed once, after its last chunk.
        var through = filledBytes is > 0 and < CHUNK_BYTES;
        await using var file = new FileStream(
            Placed(directory, location),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            0,
            through ? FileOptions.Asynchronous | FileOptions.WriteThrough : FileOptions.Asynchronous
        );
        while (filledBytes > 0)
        {
            await file.WriteAsync(
                chunk.AsMemory(0, filledBytes)
            );
            filledBytes = filledBytes == CHUNK_BYTES ? await Filled(raw, chunk) : 0;
        }
        if (!through)
            file.Flush(flushToDisk: true);
    }

    private static Task<Stream> Stream(string directory, Guid location)
    {
        try
        {
            return Task.FromResult<Stream>(
                new FileStream(
                    Placed(directory, location),
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read | FileShare.Delete,
                    CHUNK_BYTES,
                    useAsync: true
                )
            );
        }
        catch (FileNotFoundException exception)
        {
            throw Refusal(location, exception);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw Refusal(location, exception);
        }
    }

    /// <summary>The exception for raw data that is no longer there.</summary>
    private static InvalidOperationException Refusal(Guid location, Exception exception) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again.",
            exception
        );

    private static Task Remove(string directory, IReadOnlyCollection<Guid> locations)
    {
        foreach (var location in locations)
            Delete(
                Placed(directory, location)
            );
        return Task.CompletedTask;
    }

    private static string Placed(string directory, Guid location) => Path.Combine(directory, $"{location:N}.content");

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

    /// <summary>How many bytes of raw data were read into the chunk, fewer than a full chunk only at the end.</summary>
    private static ValueTask<int> Filled(Stream raw, byte[] chunk) =>
        raw.ReadAtLeastAsync(chunk, CHUNK_BYTES, throwOnEndOfStream: false);
}
