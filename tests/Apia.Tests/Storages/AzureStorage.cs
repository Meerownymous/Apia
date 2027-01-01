using Apia.Azure;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Databases;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using OneOf;

namespace Apia.Tests.Storages;

/// <summary>New container in the storage account that APIA_AZURE_CONNECTION names.</summary>
public sealed class AzureStorage : StorageEnvelope
{
    private const int MOST_CONNECTIONS = 250;

    /// <summary>Storage in a container that is created with the first use.</summary>
    public AzureStorage()
        : this(
            new Lazy<BlobContainerClient>(() =>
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
            )
        )
    {
    }

    private AzureStorage(Lazy<BlobContainerClient> container)
        : base(
            () => new AzureContents(container.Value),
            validFor =>
            {
                var sending = new AzureTransfer(container.Value, validFor)
                    .SendingPlace();
                return (sending.Id, sending.Url);
            },
            (id, rawData) =>
                container.Value
                    .UploadBlobAsync($"sent/{id:N}", new MemoryStream(rawData)),
            id =>
                new AzureTransfer(
                    container.Value,
                    TimeSpan.FromMinutes(5)
                ).SentContent(id),
            (location, validFor) =>
                new AzureTransfer(container.Value, validFor)
                    .RawDataUrl(location)
                    .Url
        )
    {
    }

    private static BlobContainerClient Created(BlobContainerClient container)
    {
        container.Create();
        return container;
    }
}
