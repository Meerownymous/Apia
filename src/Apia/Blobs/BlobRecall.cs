using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>What the given recall gives back, and blobs over details of type TDetails with it, their raw data from the given contents.</summary>
public sealed class BlobRecall<TDetails>(IContents contents, IWarps warps, IRecall inner)
    : RecallEnvelope(
        new AsRecall(
            new AllBlobEntities<TDetails>(contents, inner),
            warps
        )
    );
