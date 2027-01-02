using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;
using Apia.S3;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class S3ContentsTests
{
    [SkippableFact]
    public async Task Write_LeavesNoParts_WhenTheRawDataBrokeOff()
    {
        var bucket = $"apia-{Guid.NewGuid():N}";
        var server = new UriBuilder(
            new EnvironmentServer("S3", "APIA_S3_CONNECTION")
                .ConnectionString()
        );
        var client = new AmazonS3Client(
            server.UserName,
            server.Password,
            new AmazonS3Config
            {
                ServiceURL = $"{server.Scheme}://{server.Host}:{server.Port}",
                AuthenticationRegion = "us-east-1",
                ForcePathStyle = true
            }
        );
        await client.PutBucketAsync(bucket);
        var location = Guid.NewGuid();
        await Record.ExceptionAsync(() =>
            new S3Contents(client, bucket)
                .Write(
                    location,
                    new RangeVerifyingStream(new MemoryStream(new byte[12_000_000]), 0, 11_000_000)
                )
        );

        Assert.Empty(
            new NullFallback<List<MultipartUpload>>(
                (
                    await client.ListMultipartUploadsAsync(
                        new ListMultipartUploadsRequest { BucketName = bucket, Prefix = $"{location:N}" }
                    )
                ).MultipartUploads,
                () => []
            ).Value()
        );
    }
}
