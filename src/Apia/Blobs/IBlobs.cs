using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Blobs;

/// <summary>The blob types a memory is composed with, one per details type.</summary>
public interface IBlobs
{
    /// <summary>The given memory, keeping blobs of these types as well: their raw data in the given contents, its queries answered by the given warps.</summary>
    IMemory Memory(IMemory memory, IContents contents, IWarps warps);

    /// <summary>The ids the given memory keeps the details of these blob types under.</summary>
    IIdentities Identities();
}
