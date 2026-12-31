using Apia.Azure;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Databases;
using Azure.Storage.Blobs;

namespace Apia.Tests.Storages;

/// <summary>New container in the storage account that APIA_AZURE_CONNECTION names.</summary>
public sealed class AzureStorage : IStorage
{
    private readonly Lazy<BlobContainerClient> container = new(() =>
        Created(
            new BlobContainerClient(
                new EnvironmentServer("Azure", "APIA_AZURE_CONNECTION")
                    .ConnectionString(),
                $"apia-{Guid.NewGuid():N}"
            )
        )
    );

    public IContents Contents() => new AzureContents(container.Value);

    public IBlobUrls Urls(TimeSpan validFor) => new AzureUrls(container.Value, validFor);

    private static BlobContainerClient Created(BlobContainerClient container)
    {
        container.Create();
        return container;
    }
}
