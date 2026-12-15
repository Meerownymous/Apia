using Apia.Memory.Scope;

namespace Apia.Memory.Blobs;

/// <summary>
/// The scope of blobs: a blob is visible, writable and deletable where the given scope lets its details be.
/// </summary>
public sealed class BlobScope<TDetails, TBlob>(IScope<TDetails> details)
    : ScopeEnvelope<TBlob>(
        entity => entity is IBlob<TDetails> blob && details.Includes(blob.Details()),
        entity => entity is IBlob<TDetails> blob && details.CanWrite(blob.Details()),
        entity => entity is IBlob<TDetails> blob && details.CanDelete(blob.Details()),
        // A blob refuses every read by condition, so its scope decides by Includes.
        () => new None(typeof(TBlob))
    );
