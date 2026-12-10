using Apia.Identity;
using Apia.Memory;

namespace Apia.Blobs;

/// <summary>
/// The given memory, keeping blobs over details of type TDetails as well: their details as entities of that memory,
/// their raw data in the given contents.
/// </summary>
/// <remarks>
/// A <see cref="BlobFeature"/> lays it around the memory whose blueprints name that feature, with the identities of that
/// memory.
/// </remarks>
public sealed class BlobMemory<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : MemoryEnvelope(
        () => new BlobRecall<TDetails>(contents, inner.Recall()),
        () => new BlobBranches<TDetails>(contents, identity, inner)
    );
