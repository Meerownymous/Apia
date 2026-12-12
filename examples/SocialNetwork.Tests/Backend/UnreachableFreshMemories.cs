using Apia.Memory;
using Xunit;

namespace SocialNetwork.Tests.Backend;

/// <summary>Fresh memories out of reach: asked for one, they throw a SkipException naming the reason.</summary>
public sealed class UnreachableFreshMemories(string reason)
    : FreshMemoriesEnvelope(
        () => UnreachableMemory(reason),
        () => UnreachableMemory(reason),
        () => UnreachableMemory(reason)
    )
{
    /// <summary>A memory out of reach for the given reason.</summary>
    private static IMemory UnreachableMemory(string reason) =>
        throw new SkipException($"Postgres was not exercised: {reason}");
}
