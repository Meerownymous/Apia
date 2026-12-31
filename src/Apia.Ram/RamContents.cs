using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;

namespace Apia.Ram;

/// <summary>In-process contents.</summary>
public sealed class RamContents : ContentsEnvelope
{
    private const int CHUNK_BYTES = 80 * 1024;

    public RamContents()
        : this(new ConcurrentDictionary<Guid, MemoryStream>(), new ConcurrentDictionary<Guid, RamParts>())
    {
    }

    private RamContents(ConcurrentDictionary<Guid, MemoryStream> held, ConcurrentDictionary<Guid, RamParts> uploads)
        : base(
            async (location, raw) => held[location] = await Copied(raw),
            location =>
                held.TryGetValue(location, out var raw)
                    ? Task.FromResult<Stream>(new MemoryStream(raw.GetBuffer(), 0, (int)raw.Length, writable: false))
                    : uploads.TryGetValue(location, out var parts) && parts.IsComplete.Value
                        ? Task.FromResult(
                            JoinedParts(parts)
                        )
                        : throw MissingRawDataException(location),
            (location, size) =>
                new SizeVerifyingUpload(
                    new RamUpload(uploads, location, size),
                    size
                ),
            locations =>
            {
                foreach (var location in locations)
                {
                    held.TryRemove(location, out _);
                    uploads.TryRemove(location, out _);
                }
                return Task.CompletedTask;
            }
        )
    {
    }

    private static Stream JoinedParts(RamParts parts) =>
        new ReopeningStream(
            parts.Size.Bytes,
            System.IO.Stream.Null,
            position =>
                Task.FromResult(
                    PartFromPosition(parts, position)
                )
        );

    private static Stream PartFromPosition(RamParts parts, long position)
    {
        var raw = parts.Arrived[(int)(position / parts.Size.PartBytes)];
        var skippedBytes = (int)(position % parts.Size.PartBytes);
        return new MemoryStream(raw.GetBuffer(), skippedBytes, (int)raw.Length - skippedBytes, writable: false);
    }

    private static InvalidOperationException MissingRawDataException(Guid location) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again."
        );

    private static async Task<MemoryStream> Copied(Stream raw)
    {
        var copy = new MemoryStream();
        var chunk = new byte[CHUNK_BYTES];
        int readBytes;
        while ((readBytes = await raw.ReadAsync(chunk)) > 0)
            await copy.WriteAsync(
                chunk.AsMemory(0, readBytes)
            );
        return copy;
    }

    /// <summary>Parts of one upload, and whether it is complete.</summary>
    private sealed record RamParts(AwaitedSize Size, ConcurrentDictionary<int, MemoryStream> Arrived, StrongBox<bool> IsComplete);

    /// <summary>Upload that keeps its parts in the process.</summary>
    private sealed class RamUpload(ConcurrentDictionary<Guid, RamParts> uploads, Guid location, AwaitedSize size)
        : UploadEnvelope(
            () =>
            {
                uploads[location] = new RamParts(size, new(), new(false));
                return Task.CompletedTask;
            },
            async (part, raw) =>
            {
                var copy = await Copied(raw);
                var openParts = PartsOrThrow(uploads, location);
                lock (openParts.IsComplete)
                    openParts.Arrived[part] = openParts.IsComplete.Value ? throw ClosedUploadException(location) : copy;
            },
            () =>
                PartsOrThrow(uploads, location)
                    .Arrived
                    .Select(arrived => new ArrivedPart(arrived.Key, arrived.Value.Length))
                    .ToAsyncEnumerable(),
            () =>
            {
                var openParts = PartsOrThrow(uploads, location);
                lock (openParts.IsComplete)
                    openParts.IsComplete.Value = true;
                return Task.CompletedTask;
            }
        )
    {
        private static RamParts PartsOrThrow(ConcurrentDictionary<Guid, RamParts> uploads, Guid location) =>
            uploads.TryGetValue(location, out var parts) ? parts : throw ClosedUploadException(location);

        private static InvalidOperationException ClosedUploadException(Guid location) =>
            new($"The upload to {location} takes no parts: it is complete, or a commit has replaced or aborted it.");
    }
}
