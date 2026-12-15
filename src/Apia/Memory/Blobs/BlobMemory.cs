using Apia.Identity;
using Apia.Memory;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given memory, keeping blobs as well: their details and the location of their raw data as entities of that
/// memory, their raw data in the given contents.
/// </summary>
public sealed class BlobMemory<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : MemoryEnvelope(
        () => new BlobRecall<TDetails>(identity, contents, inner.Recall()),
        () => new BlobBranches<TDetails>(contents, identity, inner)
    );
