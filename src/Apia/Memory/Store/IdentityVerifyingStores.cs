using Apia.Identity;

namespace Apia.Memory.Store;

/// <summary>
/// The stores of the entities that the given identities know; any other entity throws InvalidOperationException
/// naming it.
/// </summary>
public sealed class IdentityVerifyingStores(IIdentities identities, IStores inner) : IStores
{
    public IStore<T> Store<T>()
    {
        identities.KnownIdentity<T>();
        return inner.Store<T>();
    }
}
