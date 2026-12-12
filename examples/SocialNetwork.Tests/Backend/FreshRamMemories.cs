using Apia.Memory;
using SocialNetwork.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in process.</summary>
public sealed class FreshRamMemories()
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new RamSocialNetworkMemory()
        )
    );
