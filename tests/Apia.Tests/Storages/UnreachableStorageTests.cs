using Amazon.S3;
using Apia.Azure;
using Apia.S3;
using Azure.Storage.Blobs;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class UnreachableStorageTests
{
    [Fact]
    public async Task S3SentContent_Throws_WhenTheStorageIsOutOfReach()
    {
        using var client = new AmazonS3Client(
            "user",
            "password",
            new AmazonS3Config
            {
                ServiceURL = "http://localhost:1",
                AuthenticationRegion = "us-east-1",
                MaxErrorRetry = 0
            }
        );
        var transfer = new S3Transfer(
            client,
            "files",
            TimeSpan.FromMinutes(5)
        );

        await Assert.ThrowsAnyAsync<Exception>(() =>
            transfer.SentContent(Guid.NewGuid())
        );
    }

    [Fact]
    public async Task AzureSentContent_Throws_WhenTheStorageIsOutOfReach()
    {
        var options = new BlobClientOptions();
        options.Retry.MaxRetries = 0;
        var transfer = new AzureTransfer(
            new BlobContainerClient(
                new Uri("http://localhost:1/account/files"),
                options
            ),
            TimeSpan.FromMinutes(5)
        );

        await Assert.ThrowsAnyAsync<Exception>(() =>
            transfer.SentContent(Guid.NewGuid())
        );
    }
}
