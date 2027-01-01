using Amazon.S3;

namespace Apia.S3;

/// <summary>Bucket that a browser sends files to and loads them from, with URLs that stay valid for this time.</summary>
public sealed record S3Transfer(IAmazonS3 Client, string Bucket, TimeSpan ValidFor);
