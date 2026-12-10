using Apia.Blobs;

namespace Apia.File;

/// <summary>The raw data of a memory's blobs, one file per location under the given directory, written and read in bounded chunks.</summary>
public sealed class FileContents(string directory) : IContents
{
    private const int Chunk = 81920;

    public async Task Write(Guid location, Stream raw)
    {
        Directory.CreateDirectory(directory);
        await using var file = new FileStream(
            Placed(location),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            Chunk,
            useAsync: true
        );
        await Copy(raw, file);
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

    /// <summary>Copies the raw data in chunks of at most <see cref="Chunk"/> bytes.</summary>
    private static async Task Copy(Stream raw, Stream target)
    {
        var chunk = new byte[Chunk];
        int read;
        while ((read = await raw.ReadAsync(chunk)) > 0)
            await target.WriteAsync(
                chunk.AsMemory(0, read)
            );
    }
}
