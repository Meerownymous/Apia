namespace Apia.Memory.Blobs;

/// <summary>Content made of a stream.</summary>
// Every call gives the same raw data, so a second reader starts where the first one stopped.
public sealed class GivenContent(Stream raw) : ContentEnvelope(() => Task.FromResult<Stream>(new ReadOnlyStream(raw)));
