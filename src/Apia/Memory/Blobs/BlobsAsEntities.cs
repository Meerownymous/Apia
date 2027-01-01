using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>Blobs, read like other entities.</summary>
/// <remarks>A new blob is not found until all its raw data is there.</remarks>
public sealed class BlobsAsEntities<TDetails>(
    IEntities<IBlob<TDetails>> whole, IEntities<UnfinishedBlob<IBlob<TDetails>>> unfinished
)
    : EntitiesEnvelope<IBlob<TDetails>>(whole)
{
    private readonly IEntities<UnfinishedBlob<IBlob<TDetails>>> unfinished = unfinished;

    /// <summary>Blobs that a recall reads.</summary>
    public BlobsAsEntities(IRecall recall)
        : this(
            recall.Entities<IBlob<TDetails>>(),
            recall.Entities<UnfinishedBlob<IBlob<TDetails>>>()
        )
    {
    }

    /// <summary>Blobs that a branch reads.</summary>
    public BlobsAsEntities(IBranch branch)
        : this(
            new EntitiesOfBranch<IBlob<TDetails>>(branch),
            new EntitiesOfBranch<UnfinishedBlob<IBlob<TDetails>>>(branch)
        )
    {
    }

    /// <summary>Blobs that a memory reads.</summary>
    public BlobsAsEntities(IMemory memory)
        : this(
            new EntitiesOfMemory<IBlob<TDetails>>(memory),
            new EntitiesOfMemory<UnfinishedBlob<IBlob<TDetails>>>(memory)
        )
    {
    }

    /// <summary>New blobs among the given ones that still lack a piece.</summary>
    public sealed class UnfinishedEntities(BlobsAsEntities<TDetails> blobs)
        : EntitiesEnvelope<UnfinishedBlob<IBlob<TDetails>>>(blobs.unfinished);
}

/// <summary>Extensions for blobs.</summary>
public static partial class BlobSmarts
{
    /// <summary>Blobs with these details.</summary>
    public static BlobsAsEntities<TDetails> Blobs<TDetails>(this IRecall recall) => new(recall);

    /// <summary>Blobs that this branch reads.</summary>
    public static BlobsAsEntities<TDetails> Blobs<TDetails>(this IBranch branch) => new(branch);

    /// <summary>Blobs that this memory reads.</summary>
    public static BlobsAsEntities<TDetails> Blobs<TDetails>(this IMemory memory) => new(memory);
}
