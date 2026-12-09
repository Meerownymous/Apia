using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>
/// The given memory, keeping blobs over details of type TDetails as well: their details as entities of that memory,
/// their raw data in the given contents.
/// </summary>
public sealed class BlobMemory<TDetails>(IContents contents, IWarps warps, IMemory inner)
    : MemoryEnvelope(
        () => new BlobRecall<TDetails>(contents, warps, inner.Recall()),
        () => new BlobBranches<TDetails>(contents, warps, inner)
    );
