using Apia.Memory;
using SocialNetwork.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in files, each memory under a directory of its own.</summary>
public sealed class FreshFileMemories()
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new FileSocialNetworkMemory(
                Path.Combine(Path.GetTempPath(), $"social-network-{Guid.NewGuid():N}")
            )
        )
    );
