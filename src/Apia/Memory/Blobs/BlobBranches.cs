using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Memory.Blobs;

/// <summary>The branches of the given memory, saving and deleting blobs as well.</summary>
public sealed class BlobBranches<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : BranchesEnvelope(() => Tidied(contents, identity, inner, [], []))
{
    /// <summary>
    /// A branch of the memory, noting the raw data it writes and the raw data it leaves without a blob.
    /// </summary>
    private static IBranch Tidied(
        IContents contents,
        IIdentity<TDetails> identity,
        IMemory inner,
        List<Guid> writtenLocations,
        List<Guid> unnamedLocations
    ) =>
        new BlobBranch<TDetails>(
            new LocationNotingContents(contents, writtenLocations, unnamedLocations),
            identity,
            new RawDataRemovingBranch<TDetails>(
                contents,
                writtenLocations,
                unnamedLocations,
                inner.Recall(),
                inner.Branches()
                    .Branch()
            )
        );
}
