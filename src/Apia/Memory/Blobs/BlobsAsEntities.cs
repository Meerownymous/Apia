using Apia.Memory.Branch;
using Apia.Memory.Entities;
using OneOf;
using Replycate;

namespace Apia.Memory.Blobs;

/// <summary>Blobs, read like other entities.</summary>
/// <remarks>A new blob is not found until all its raw data is there.</remarks>
public sealed class BlobsAsEntities<TDetails>(
    IEntities<IBlob<TDetails>> whole, IEntities<IncompleteNewBlob<IBlob<TDetails>>> incomplete
)
    : EntitiesEnvelope<IBlob<TDetails>>(whole)
{
    private readonly IEntities<IncompleteNewBlob<IBlob<TDetails>>> incomplete = incomplete;

    /// <summary>Blobs that a recall reads.</summary>
    public BlobsAsEntities(IRecall recall)
        : this(
            recall.Entities<IBlob<TDetails>>(),
            recall.Entities<IncompleteNewBlob<IBlob<TDetails>>>()
        )
    {
    }

    /// <summary>Blobs that a branch reads.</summary>
    public BlobsAsEntities(IBranch branch)
        : this(
            new EntitiesOfBranch<IBlob<TDetails>>(branch),
            new EntitiesOfBranch<IncompleteNewBlob<IBlob<TDetails>>>(branch)
        )
    {
    }

    /// <summary>Blobs that a memory reads.</summary>
    public BlobsAsEntities(IMemory memory)
        : this(
            new EntitiesOfMemory<IBlob<TDetails>>(memory),
            new EntitiesOfMemory<IncompleteNewBlob<IBlob<TDetails>>>(memory)
        )
    {
    }

    /// <summary>The given blobs, and the new ones that still lack a piece, read by id.</summary>
    /// <remarks>Any other read throws InvalidOperationException.</remarks>
    // It reads the blob once more at the end, because its last piece may have come in between.
    public sealed class WholeOrIncompleteEntities(BlobsAsEntities<TDetails> blobs)
        : EntitiesEnvelope<OneOf<IBlob<TDetails>, Incomplete<Guid>>>(
            async id =>
            {
                var found = await blobs.Entity(id);
                var isIncomplete = found is { Value: NoSuch<Guid> }
                    && await blobs.incomplete
                        .Entity(id)
                        .Match(incomplete => true, _ => false);
                if (found is { Value: NoSuch<Guid> } && !isIncomplete)
                    found = await blobs.Entity(id);
                return isIncomplete
                    ? OneOf<IBlob<TDetails>, Incomplete<Guid>>.FromT1(new Incomplete<Guid>(id))
                    : found.Match(
                        OneOf<OneOf<IBlob<TDetails>, Incomplete<Guid>>, NoSuch<Guid>> (blob) =>
                            OneOf<IBlob<TDetails>, Incomplete<Guid>>.FromT0(blob),
                        missing => missing
                    );
            },
            () => throw ForbiddenReadException(),
            _ => throw ForbiddenReadException()
        )
    {
        private static InvalidOperationException ForbiddenReadException() =>
            new($"The incomplete blobs of {typeof(TDetails).Name} were read without an id. Read each one by its id.");
    }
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
