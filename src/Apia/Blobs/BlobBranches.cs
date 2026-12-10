using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>The write entry of the given memory, whose branches save and delete blobs over details of type TDetails as well.</summary>
public sealed class BlobBranches<TDetails>(IContents contents, IWarps warps, IMemory inner)
    : BranchesEnvelope(() =>
        new BlobBranch<TDetails>(
            contents,
            warps,
            inner.Recall(),
            inner.Branches()
                .Branch()
        )
    );
