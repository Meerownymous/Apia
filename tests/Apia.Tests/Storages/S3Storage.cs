using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.S3;
using Apia.Test.Shared.Databases;
using Xunit;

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
                        ConnectionOrSkip(
                            new EnvironmentVariables()
                                .GetValueOrDefault("APIA_S3_CONNECTION", "")
                        )
                    )
                ),
                bucket
            )
        );
    }

    public IContents Contents() => new S3Contents(client.Value, bucket);

    public IBlobUrls Urls(TimeSpan validFor) => new S3Urls(client.Value, bucket, validFor);

    private static string ConnectionOrSkip(string connection) =>
        connection.Length == 0
            ? throw new SkipException("S3 was not exercised: APIA_S3_CONNECTION is not set, so no storage was available to run against")
            : connection;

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
