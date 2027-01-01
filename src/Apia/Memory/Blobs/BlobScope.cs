using Apia.Memory.Scope;

namespace Apia.Memory.Blobs;

/// <summary>Scope of a blob or a piece of it, made from the scope of its details.</summary>
public sealed class BlobScope<TBlob>(Func<TBlob, bool> canRead, Func<TBlob, bool> canWrite, Func<TBlob, bool> canDelete)
    : ScopeEnvelope<TBlob>(
        canRead,
        canWrite,
        canDelete,
        () => new None(typeof(TBlob))
    );
