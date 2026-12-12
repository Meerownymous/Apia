using Apia.Memory;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>The timelines in process.</summary>
public sealed class FreshRamMemories()
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new RamTimelineMemory()
        )
    );
