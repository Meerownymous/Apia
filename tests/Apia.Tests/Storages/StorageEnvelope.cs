using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Tests.Storages;

/// <summary>Storage made of functions.</summary>
public abstract class StorageEnvelope(
    Func<IContents> contents,
    Func<TimeSpan, (Guid Id, Uri Url)> timeAsSendingPlace,
    Func<Guid, byte[], Task> send,
    Func<Guid, Task<OneOf<IContent, NoSuchFile>>> idAsSentContent,
    Func<Guid, TimeSpan, Uri> rawDataUrl
) : IStorage
{
    public IContents Contents() => contents();

    public (Guid Id, Uri Url) SendingPlace(TimeSpan validFor) => timeAsSendingPlace(validFor);

    public Task Send(Guid id, byte[] rawData) => send(id, rawData);

    public Task<OneOf<IContent, NoSuchFile>> SentContent(Guid id) => idAsSentContent(id);

    public Uri RawDataUrl(Guid location, TimeSpan validFor) => rawDataUrl(location, validFor);
}
