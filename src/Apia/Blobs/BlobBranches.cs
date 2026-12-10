using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>The write entry of the given memory, whose branches save and delete blobs over details of type TDetails as well.</summary>
public sealed class BlobBranches<TDetails>(IContents contents, IIdentity<TDetails> identity, IWarps warps, IMemory inner)
    : BranchesEnvelope(() => Tidied(contents, identity, warps, inner, [], []))
{
    /// <summary>A branch of the memory whose written and unnamed raw data is noted in these lists.</summary>
    private static IBranch Tidied(
        IContents contents,
        IIdentity<TDetails> identity,
        IWarps warps,
        IMemory inner,
        List<Guid> written,
        List<Guid> unnamed
    ) =>
        new BlobBranch<TDetails>(
            new BranchContents(contents, written, unnamed),
            identity,
            warps,
            new TidyingBranch<TDetails>(
                contents,
                written,
                unnamed,
                inner.Recall(),
                inner.Branches()
                    .Branch()
            )
        );
}
