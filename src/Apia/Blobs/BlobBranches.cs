using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Blobs;

/// <summary>The write entry of the given memory, whose branches save and delete blobs over details of type TDetails as well.</summary>
public sealed class BlobBranches<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : BranchesEnvelope(() => Tidied(contents, identity, inner, [], []))
{
    /// <summary>A branch of the memory whose written and unnamed raw data is noted in these lists.</summary>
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
