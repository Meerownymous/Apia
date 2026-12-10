using Apia.Identity;

namespace Apia.Memory.Blueprints;

/// <summary>Entities, each with its id and its features.</summary>
public interface IBlueprint
{
    /// <summary>The identities of these entities, and of what their features store.</summary>
    IIdentities Identities();

    /// <summary>The given memory, offering the features of these entities as well.</summary>
    IMemory Imprinted(IMemory memory);
}
