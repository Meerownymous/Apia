using Apia.Memory.Blobs;

namespace Apia.Tests.Storages;

/// <summary>Storage for raw data outside the app.</summary>
public interface IStorage
{
    /// <summary>Contents in this storage.</summary>
    // Throws SkipException if the storage is not available.
    IContents Contents();
}
