using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.S3;
using Apia.Test.Shared.Databases;

namespace Apia.Tests.Storages;

/// <summary>New bucket on the S3 server that APIA_S3_CONNECTION names: http://user:password@host:port.</summary>
public sealed class S3Storage : IStorage
{
    private readonly string bucket = $"apia-{Guid.NewGuid():N}";
    private readonly Lazy<IAmazonS3> client;

    public S3Storage()
    {
        client = new Lazy<IAmazonS3>(() =>
            WithBucket(
                Client(
                    new UriBuilder(
                        new EnvironmentServer("S3", "APIA_S3_CONNECTION")
                            .ConnectionString()
                    )
                ),
                bucket
            )
        );
    }

    public IContents Contents() => new S3Contents(client.Value, bucket);

    public IBlobUrls Urls(TimeSpan validFor) => new S3Urls(client.Value, bucket, validFor);

    private static IAmazonS3 Client(UriBuilder server) =>
        new AmazonS3Client(
            server.UserName,
            server.Password,
            new AmazonS3Config
            {
                ServiceURL = $"{server.Scheme}://{server.Host}:{server.Port}",
                AuthenticationRegion = "us-east-1",
                ForcePathStyle = true
            }
        );

    private static IAmazonS3 WithBucket(IAmazonS3 client, string bucket)
    {
        client.PutBucketAsync(
            new PutBucketRequest { BucketName = bucket }
        ).GetAwaiter()
            .GetResult();
        return client;
    }
}
