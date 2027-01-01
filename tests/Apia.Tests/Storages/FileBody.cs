using System.Net;

namespace Apia.Tests.Storages;

/// <summary>File as the body of a request, the way S3 and Azure take it from a browser.</summary>
public sealed class FileBody : HttpContent
{
    private readonly byte[] raw;

    public FileBody(byte[] raw)
    {
        this.raw = raw;
        Headers.Add("x-ms-blob-type", "BlockBlob");
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        stream.WriteAsync(raw)
            .AsTask();

    protected override bool TryComputeLength(out long length)
    {
        length = raw.Length;
        return true;
    }
}
