using Apia.Azure;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Databases;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using OneOf;

namespace Apia.Tests.Storages;

/// <summary>New container in the storage account that APIA_AZURE_CONNECTION names.</summary>
public sealed class AzureStorage : IStorage
{
    private const int MOST_CONNECTIONS = 250;

    private readonly Lazy<BlobContainerClient> container = new(() =>
        Created(
            new BlobContainerClient(
                new EnvironmentServer("Azure", "APIA_AZURE_CONNECTION")
                    .ConnectionString(),
                $"apia-{Guid.NewGuid():N}",
                new BlobClientOptions
                {
                    Transport = new HttpClientTransport(
                        new SocketsHttpHandler { MaxConnectionsPerServer = MOST_CONNECTIONS }
                    )
                }
            )
        )
    );

    public IContents Contents() => new AzureContents(container.Value);

    public (Guid Id, Uri Url) SendingPlace(TimeSpan validFor)
    {
        var sending = Transfer(validFor)
            .SendingPlace();
        return (sending.Id, sending.Url);
    }

    public Task Send(Guid id, byte[] rawData) =>
        container.Value
            .UploadBlobAsync($"sent/{id:N}", new MemoryStream(rawData));

    public Task<OneOf<IContent, NoSuchFile>> SentContent(Guid id) =>
        Transfer(
            TimeSpan.FromMinutes(5)
        ).SentContent(id);

    public Uri RawDataUrl(Guid location, TimeSpan validFor) =>
        Transfer(validFor)
            .RawDataUrl(location)
            .Url;

    private AzureTransfer Transfer(TimeSpan validFor) => new(container.Value, validFor);

    private static BlobContainerClient Created(BlobContainerClient container)
    {
        container.Create();
        return container;
    }
}
