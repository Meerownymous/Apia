using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Branches over the given stores, each writing through the given commit.</summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    ICommit commit
)
    : BranchesEnvelope(() =>
        new StoreBranch(stores, identities, commit)
    );
