using Apia.Memory;
using Apia.Ram;

namespace SocialNetwork.Content.Backend;

/// <summary>The posts with their comments and likes, kept in the process.</summary>
public sealed class RamContentMemory() : MemoryEnvelope(
    new RamMemory(
        new ContentBlueprint()
    )
);
