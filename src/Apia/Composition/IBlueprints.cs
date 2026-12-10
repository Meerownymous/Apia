using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>Entity types, each with its id and the features it has.</summary>
public interface IBlueprints
{
    /// <summary>The identities of everything that is stored for these types.</summary>
    IIdentities Identities();

    /// <summary>The given memory, offering the features of these types as well.</summary>
    IMemory Memory(IMemory inner);
}
