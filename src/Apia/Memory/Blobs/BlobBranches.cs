using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Memory.Blobs;

/// <summary>The branches of the given memory, saving and deleting blobs over details of type TDetails as well.</summary>
public sealed class BlobBranches<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : BranchesEnvelope(() => Tidied(contents, identity, inner, [], []))
{
    /// <summary>A branch of the memory, the raw data it writes and the raw data it leaves without a blob noted in these lists.</summary>
    private static IBranch Tidied(
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner,
        List<Guid> written,
        List<Guid> unnamed
    ) =>
        new BlobBranch<TDetails>(
            new LocationNotingContents(contents, written, unnamed),
            identity,
            new RawDataRemovingBranch<TDetails>(
                contents,
                written,
                unnamed,
                inner.Recall(),
                inner.Branches()
                    .Branch()
            )
        );
}
