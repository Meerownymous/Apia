using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Vault;

namespace Apia.Memory.Branch;

/// <summary>The vaults a branch's recall reads: staged changes layered over what the stores hold.</summary>
public sealed class StagedVaults(IStores stores, IStagings stagings, IIdentities identities) : IVaults
{
    public IVault<T> Vault<T>() =>
        new StagedVault<T>(
            stores.Store<T>(),
            stagings.Entries<T>(),
            new GivenIdentity<T>(identities)
        );
}
