using Apia.Memory.Store;
using Apia.Memory.Vault;

namespace Apia.Memory.Branch;

/// <summary>The vaults a branch's recall reads: each type's staging over what its store holds.</summary>
public sealed class StagedVaults(IStores stores, IStagings stagings) : IVaults
{
    public IVault<T> Vault<T>() =>
        stagings.Staging<T>()
            .Vault(stores.Store<T>());
}
