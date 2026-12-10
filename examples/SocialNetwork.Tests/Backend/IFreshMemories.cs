using Apia.Memory;

namespace SocialNetwork.Tests.Backend;

/// <summary>Memories of a social network, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>An empty memory of members.</summary>
    IMemory Membership();

    /// <summary>An empty memory of follows.</summary>
    IMemory SocialGraph();

    /// <summary>An empty memory of posts, comments and likes.</summary>
    IMemory Discussion();
}
