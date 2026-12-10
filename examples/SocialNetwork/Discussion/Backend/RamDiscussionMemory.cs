using Apia.Memory;
using Apia.Ram;

namespace SocialNetwork.Discussion.Backend;

/// <summary>The posts with their comments and likes, kept in the process.</summary>
public sealed class RamDiscussionMemory() : MemoryEnvelope(
    new RamMemory(
        new DiscussionBlueprint()
    )
);
