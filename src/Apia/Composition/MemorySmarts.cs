using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>
/// Fluent composition of <see cref="IMemory"/>:
/// <c>new Blueprint(new IdentityFor&lt;Post&gt;(post => post.PostId)).In(new RamStorage())</c>.
/// </summary>
public static class MemorySmarts
{
    /// <summary>A memory of these identities, built in the given storage.</summary>
    public static IMemory In(this IIdentities identities, IStorage storage) => storage.Memory(identities);
}
