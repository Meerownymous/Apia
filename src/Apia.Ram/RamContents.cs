using System.Collections.Concurrent;
using Apia.Memory.Blobs;

namespace Apia.Ram;

/// <summary>Contents kept in the process.</summary>
public sealed class RamContents : IContents
{
    private const int CHUNK_BYTES = 80 * 1024;
    private readonly ConcurrentDictionary<Guid, MemoryStream> held = new();

    public async Task Write(Guid location, Stream raw)
    {
        var copy = new MemoryStream();
        await Copy(raw, copy);
        // The copy itself is kept and read through its own buffer, so the raw data lies in process once.
        held[location] = copy;
    }

    public Task<Stream> Stream(Guid location) =>
        held.TryGetValue(location, out var raw)
            ? Task.FromResult<Stream>(
                new MemoryStream(raw.GetBuffer(), 0, (int)raw.Length, writable: false)
            )
            : throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again."
            );

    public Task Remove(IReadOnlyCollection<Guid> locations)
    {
        foreach (var location in locations)
            held.TryRemove(location, out _);
        return Task.CompletedTask;
    }

    /// <summary>Copies the raw data in chunks of at most <see cref="CHUNK_BYTES"/> bytes.</summary>
    private static async Task Copy(Stream raw, Stream target)
    {
        var chunk = new byte[CHUNK_BYTES];
        int readBytes;
        while ((readBytes = await raw.ReadAsync(chunk)) > 0)
            await target.WriteAsync(
                chunk.AsMemory(0, readBytes)
            );
    }
}
