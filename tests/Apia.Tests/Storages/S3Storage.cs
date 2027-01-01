using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.S3;
using Apia.Test.Shared.Databases;
using OneOf;

namespace Apia.Tests.Storages;

/// <summary>New bucket on the S3 server that APIA_S3_CONNECTION names: http://user:password@host:port.</summary>
public sealed class S3Storage : StorageEnvelope
{
    /// <summary>Storage in a bucket that is created with the first use.</summary>
    public S3Storage() : this($"apia-{Guid.NewGuid():N}") { }

    private S3Storage(string bucket)
        : this(
            new Lazy<IAmazonS3>(() =>
                WithBucket(
                    Client(
                        new UriBuilder(
                            new EnvironmentServer("S3", "APIA_S3_CONNECTION")
                                .ConnectionString()
                        )
                    ),
                    bucket
                )
            ),
            bucket
        )
    {
    }

    private S3Storage(Lazy<IAmazonS3> client, string bucket)
        : base(
            () => new S3Contents(client.Value, bucket),
            validFor =>
            {
                var sending = new S3Transfer(client.Value, bucket, validFor)
                    .SendingPlace();
                return (sending.Id, sending.Url);
            },
            (id, rawData) =>
                client.Value
                    .PutObjectAsync(
                        new PutObjectRequest
                        {
                            BucketName = bucket,
                            Key = $"sent/{id:N}",
                            InputStream = new MemoryStream(rawData)
                        }
                    ),
            id =>
                new S3Transfer(
                    client.Value,
                    bucket,
                    TimeSpan.FromMinutes(5)
                ).SentContent(id),
            (location, validFor) =>
                new S3Transfer(client.Value, bucket, validFor)
                    .RawDataUrl(location)
                    .Url
        )
    {
    }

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
