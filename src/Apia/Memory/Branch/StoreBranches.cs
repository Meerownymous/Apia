using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Memory.Branch;

/// <summary>
/// The write entry of a memory over stores, every unit of work it hands out committing through one step.
/// </summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    IOverrides overrides,
    ICommitStep step)
    : IBranches
{
    public IBranch Branch() => new StoreBranch(stores, identities, overrides, step);
}
