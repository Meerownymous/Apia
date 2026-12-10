using Apia.Identity;
using Apia.Memory;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given memory, keeping blobs over details of type TDetails as well: their details as entities of that memory,
/// their raw data in the given contents.
/// </summary>
public sealed class BlobMemory<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : MemoryEnvelope(
        () => new BlobRecall<TDetails>(contents, inner.Recall()),
        () => new BlobBranches<TDetails>(contents, identity, inner)
    );
