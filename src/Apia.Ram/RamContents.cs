using System.Collections.Concurrent;
using Apia.Blobs;

namespace Apia.Ram;

/// <summary>The raw data of a memory's blobs kept in process, copied in and handed out in bounded chunks.</summary>
public sealed class RamContents : IContents
{
    private const int Chunk = 81920;
    private readonly ConcurrentDictionary<Guid, byte[]> held = new();

    public async Task Write(Guid location, Stream raw)
    {
        await using var copy = new MemoryStream();
        await Copied(raw, copy);
        held[location] = copy.ToArray();
    }

    public Task<Stream> Content(Guid location)
        => held.TryGetValue(location, out var raw)
            ? Task.FromResult<Stream>(new MemoryStream(raw, writable: false))
            : throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again.");

    public Task Remove(IReadOnlyCollection<Guid> locations)
    {
        foreach (var location in locations)
            held.TryRemove(location, out _);
        return Task.CompletedTask;
    }

    /// <summary>Copies the raw data in chunks of at most <see cref="Chunk"/> bytes.</summary>
    private static async Task Copied(Stream raw, Stream target)
    {
        var chunk = new byte[Chunk];
        int read;
        while ((read = await raw.ReadAsync(chunk)) > 0)
            await target.WriteAsync(chunk.AsMemory(0, read));
    }
}
