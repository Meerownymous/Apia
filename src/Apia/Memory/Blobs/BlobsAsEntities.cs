using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>Blobs, read like other entities.</summary>
public sealed class BlobsAsEntities<TDetails>(IEntities<IBlob<TDetails>> inner)
    : EntitiesEnvelope<IBlob<TDetails>>(inner)
{
    /// <summary>Blobs that a recall reads.</summary>
    public BlobsAsEntities(IRecall recall) : this(recall.Entities<IBlob<TDetails>>()) { }

    /// <summary>Blobs that a branch reads.</summary>
    public BlobsAsEntities(IBranch branch) : this(new EntitiesOfBranch<IBlob<TDetails>>(branch)) { }

    /// <summary>Blobs that a memory reads.</summary>
    public BlobsAsEntities(IMemory memory) : this(new EntitiesOfMemory<IBlob<TDetails>>(memory)) { }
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
