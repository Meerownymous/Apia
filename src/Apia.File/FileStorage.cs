using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.File;

/// <summary>A directory as a storage, shared by every memory built in it.</summary>
public sealed class FileStorage(string directory, IWarps warps)
    : StorageEnvelope(identities =>
        new FileMemory(directory, identities, warps)
    )
{
    /// <summary>The directory, whose memories answer every query by its own implementation.</summary>
    public FileStorage(string directory)
        : this(directory, new EmptyWarps())
    {
    }
}
