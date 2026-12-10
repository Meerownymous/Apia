using Apia.Identity;

namespace Apia.Memory.Blueprints;

/// <summary>An ability an entity has beyond being stored.</summary>
public interface IFeature
{
    /// <summary>The given identities, and those of what this feature stores for an entity.</summary>
    IIdentities Extended<T>(IIdentities identities);

    /// <summary>The given memory, offering this feature for an entity whose id the given identities state.</summary>
    IMemory Imprinted<T>(IIdentities identities, IMemory memory);
}
