using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia;

/// <summary>Fluent access to entities: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>Entities that this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new EntitiesOfBranch<T>(branch);

    /// <summary>Entities that this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new EntitiesOfMemory<T>(memory);

    /// <summary>Entity with this id, or the answer if there is none.</summary>
    // It returns a Task, and none of our classes is a Task.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static Task<OneOf<T, TAnswer>> EntityOr<T, TAnswer>(this IEntities<T> entities, Guid id, TAnswer answer) =>
        entities.Entity(id)
            .Match(OneOf<T, TAnswer>.FromT0, _ => answer);

    /// <summary>Blob with this id, or the answer if there is none or if a piece of its raw data is missing.</summary>
    // It reads the blob once more at the end, because its last piece may have come in between.
    public static async Task<OneOf<IBlob<TDetails>, TMissing, TIncomplete>> EntityOr<TDetails, TMissing, TIncomplete>(
        this BlobsAsEntities<TDetails> blobs, Guid id, TMissing missing, TIncomplete incomplete
    )
    {
        var found = await blobs.Entity(id);
        var isIncomplete = found is { Value: NotFound }
            && await new BlobsAsEntities<TDetails>.UnfinishedEntities(blobs)
                .Entity(id)
                .Match(unfinished => true, _ => false);
        if (found is { Value: NotFound } && !isIncomplete)
            found = await blobs.Entity(id);
        return isIncomplete
            ? incomplete
            : found.Match(OneOf<IBlob<TDetails>, TMissing, TIncomplete>.FromT0, _ => missing);
    }
#pragma warning restore SNIP1025_InstantiatingSmart
}
