using Apia.Memory.Blobs;

namespace Apia.Tests.Storages;

/// <summary>Storage for raw data that a browser can reach.</summary>
public interface IStorage
{
    /// <summary>Contents in this storage.</summary>
    // Throws SkipException if the storage is not available.
    IContents Contents();

    /// <summary>Urls to this storage that expire.</summary>
    IBlobUrls Urls(TimeSpan validFor);
}
