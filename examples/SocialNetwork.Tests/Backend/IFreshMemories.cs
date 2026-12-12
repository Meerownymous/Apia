using Apia.Memory;

namespace SocialNetwork.Tests.Backend;

/// <summary>Memories of a social network, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory holding no members, follows, posts, comments or likes yet.</summary>
    IMemory Memory();
}
