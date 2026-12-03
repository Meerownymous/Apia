using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Memory.Branch;

/// <summary>The units of work a memory over stores hands out, every one committing through one step.</summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    IOverrides overrides,
    ICommitStep step)
    : IBranches
{
    public IBranch Branch() => new StoreBranch(stores, identities, overrides, this, step);
}
