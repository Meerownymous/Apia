namespace Apia.Blobs;

/// <summary>Raw data a use case hands to a branch as a stream, which the branch reads once and disposes when it saves the blob.</summary>
public sealed class GivenContent(Stream raw) : IContent
{
    public Task<Stream> Stream() => Task.FromResult(raw);
}
