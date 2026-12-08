using Apia.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Memory.Branch;

/// <summary>The write entry of a memory over stores, every branch committing through one step and staging raw data in one contents.</summary>
public sealed class StoreBranches(
    IStores stores,
    IIdentities identities,
    IWarps warps,
    IBlobs blobs,
    IContents contents,
    ICommitStep step
)
    : IBranches
{
    public IBranch Branch() => new StoreBranch(stores, identities, warps, blobs, contents, step);
}
