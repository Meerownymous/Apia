using Apia.Blobs;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Timelines.UseCases.Photos;

namespace Timelines.Backend;

/// <summary>The timelines kept in process: for tests and prototypes.</summary>
public sealed class RamTimelineMemory() : MemoryEnvelope(
    new BlobMemory<Photo>(
        new RamContents(),
        new EmptyWarps(),
        new RamMemory(
            new TimelineIdentities(),
            new EmptyWarps()
        )
    )
);
