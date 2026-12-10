using Apia.Identity;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>One backend at one location, in which a theory builds the memories it runs against.</summary>
public interface ITheoryMemory
{
    /// <summary>A memory of the identified types at this location, which holds what an earlier memory there committed.</summary>
    IMemory Memory(params IIdentities[] identities);
}
