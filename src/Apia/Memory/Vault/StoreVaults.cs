using Apia.Memory.Store;

namespace Apia.Memory.Vault;

/// <summary>The vaults of a memory reading straight from its stores.</summary>
public sealed class StoreVaults(IStores stores) : IVaults
{
    public IVault<T> Vault<T>() => new StoreVault<T>(stores.Store<T>());
}
