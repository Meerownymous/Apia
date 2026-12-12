using Apia.Memory;
using SocialNetwork.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in Postgres at the given connection, each memory in a schema of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new PostgresSocialNetworkMemory(
                $"{connection};Maximum Pool Size=12;Connection Idle Lifetime=1;Connection Pruning Interval=1",
                $"social_network_{Guid.NewGuid():N}"
            )
        )
    );
