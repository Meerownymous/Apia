using Apia.Memory;
using Apia.Ram;

namespace Timelines.Backend;

/// <summary>The timelines kept in the process.</summary>
public sealed class RamTimelineMemory() : MemoryEnvelope(
    new RamMemory(
        new TimelineBlueprints(new RamContents())
    )
);
