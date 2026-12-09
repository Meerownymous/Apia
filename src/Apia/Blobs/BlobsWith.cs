using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="AsBlob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    public IMemory Memory(IMemory memory, IContents contents, IWarps warps) =>
        new BlobMemory<TDetails>(
            contents,
            warps,
            inner.Memory(memory, contents, warps)
        );

    public IIdentities Identities() =>
        inner.Identities()
            .With<BlobHead<TDetails>>(head => head.Id);
}
