using Apia.Memory;
using Apia.Ram;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom, kept in the process.</summary>
public sealed class RamSocialGraphMemory() : MemoryEnvelope(
    new RamMemory(
        new SocialGraphBlueprint()
    )
);
