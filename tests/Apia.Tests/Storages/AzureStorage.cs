using Apia.Azure;
using Apia.Memory.Blobs;
using Apia.Test.Shared.Databases;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Xunit;

namespace Apia.Tests.Storages;

/// <summary>New container in the storage account that APIA_AZURE_CONNECTION names.</summary>
public sealed class AzureStorage : IStorage
{
    private const int MOST_CONNECTIONS = 250;

    private readonly Lazy<BlobContainerClient> container = new(() =>
        Created(
            new BlobContainerClient(
                ConnectionOrSkip(
                    new EnvironmentVariables()
                        .GetValueOrDefault("APIA_AZURE_CONNECTION", "")
                ),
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

    public IBlobUrls Urls(TimeSpan validFor) => new AzureUrls(container.Value, validFor);

    private static string ConnectionOrSkip(string connection) =>
        connection.Length == 0
            ? throw new SkipException("Azure was not exercised: APIA_AZURE_CONNECTION is not set, so no storage was available to run against")
            : connection;

    private static BlobContainerClient Created(BlobContainerClient container)
    {
        container.Create();
        return container;
    }
}
