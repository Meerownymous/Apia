using Apia.Memory;

namespace Apia.Blobs;

/// <summary>The given recall, giving back blobs over details of type TDetails as well, their raw data from the given contents.</summary>
public sealed class BlobRecall<TDetails>(IContents contents, IRecall inner)
    : RecallEnvelope(
        new AsRecall(
            new AllBlobEntities<TDetails>(contents, inner)
        )
    );
