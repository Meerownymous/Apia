using Apia.Memory;
using Apia.Query;
using Apia.Ram;

namespace Timelines.Backend;

/// <summary>The timelines kept in process: for tests and prototypes.</summary>
public sealed class RamTimelineMemory() : MemoryEnvelope(
    new RamMemory(
        new TimelineIdentities(),
        new EmptyWarps(),
        new TimelineBlobs()
    )
);
