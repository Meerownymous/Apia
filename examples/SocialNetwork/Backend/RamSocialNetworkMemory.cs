using Apia.Memory;
using Apia.Ram;

namespace SocialNetwork.Backend;

/// <summary>The social network kept in the process.</summary>
public sealed class RamSocialNetworkMemory() : MemoryEnvelope(
    new RamMemory(
        new SocialNetworkBlueprint()
    )
);
