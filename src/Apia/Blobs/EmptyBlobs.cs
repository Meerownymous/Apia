using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>Blob types holding nothing yet, the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyBlobs : IBlobs
{
    public IMemory Memory(IMemory memory, IContents contents, IWarps warps) => memory;

    public IIdentities Identities() => new EmptyIdentities();
}
