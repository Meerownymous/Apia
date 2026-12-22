using Apia.Identity;
using Apia.Memory;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given memory, which keeps blobs as well: their details and locations as entities, raw data in the contents.
/// </summary>
public sealed class BlobMemory<TDetails>(IContents contents, IIdentity<TDetails> identity, IMemory inner)
    : MemoryEnvelope(() =>
        new AsMemory(
            new BlobRecall<TDetails>(identity, contents, inner.Recall()),
            new BlobMemorizing<TDetails>(contents, identity, inner)
        )
    );
