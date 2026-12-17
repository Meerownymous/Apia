using Apia.Memory.Scope;

namespace Apia.Memory.Blobs;

/// <summary>The scope a blob takes from the scope of its details, which decides by CanRead alone.</summary>
public sealed class BlobScope<TBlob>(Func<TBlob, bool> canRead, Func<TBlob, bool> canWrite, Func<TBlob, bool> canDelete)
    : ScopeEnvelope<TBlob>(
        canRead,
        canWrite,
        canDelete,
        // A blob refuses every read by condition, so its scope decides by CanRead.
        () => new None(typeof(TBlob))
    );
