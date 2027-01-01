using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Tests.Storages;

/// <summary>Storage for raw data outside the app.</summary>
public interface IStorage
{
    /// <summary>Contents in this storage.</summary>
    // Throws SkipException if the storage is not available.
    IContents Contents();

    /// <summary>New place for a file of a browser, and the URL for it that stays valid for this time.</summary>
    (Guid Id, Uri Url) SendingPlace(TimeSpan validFor);

    /// <summary>Puts a file where a browser would have sent it.</summary>
    Task Send(Guid id, byte[] rawData);

    /// <summary>Content of the file that a browser sent, or NoSuchFile.</summary>
    Task<OneOf<IContent, NoSuchFile>> SentContent(Guid id);

    /// <summary>URL for the raw data at a location, which stays valid for this time.</summary>
    Uri RawDataUrl(Guid location, TimeSpan validFor);
}
