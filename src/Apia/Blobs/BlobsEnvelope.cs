using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>Blob types that answer as the ones given.</summary>
public abstract class BlobsEnvelope : IBlobs
{
    private readonly IBlobs inner;

    /// <summary>The blob types that answer as the ones given.</summary>
    public BlobsEnvelope(IBlobs inner) => this.inner = inner;

    public IMemory Memory(IMemory memory, IContents contents, IWarps warps) => inner.Memory(memory, contents, warps);

    public IIdentities Identities() => inner.Identities();
}
