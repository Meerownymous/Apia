using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The write entry of a memory over stores, every branch committing through one step.</summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    ICommit commit
)
    : BranchesEnvelope(() =>
        new StoreBranch(stores, identities, commit)
    );
