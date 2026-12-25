using Apia.Memory.Scope;

namespace Apia.Memory.Blobs;

/// <summary>The scope of a blob, made from the scope of its details.</summary>
public sealed class BlobScope<TBlob>(Func<TBlob, bool> canRead, Func<TBlob, bool> canWrite, Func<TBlob, bool> canDelete)
    : ScopeEnvelope<TBlob>(
        canRead,
        canWrite,
        canDelete,
        // A blob cannot be read by condition, so this scope has none and decides by CanRead.
        () => new None(typeof(TBlob))
    );
