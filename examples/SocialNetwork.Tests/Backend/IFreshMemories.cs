using Apia.Memory;

namespace SocialNetwork.Tests.Backend;

/// <summary>Memories of a social network, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory holding no members yet.</summary>
    IMemory Membership();

    /// <summary>A memory in which nobody follows anybody yet.</summary>
    IMemory SocialGraph();

    /// <summary>A memory holding no posts yet.</summary>
    IMemory Content();
}
