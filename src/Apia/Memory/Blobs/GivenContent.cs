namespace Apia.Memory.Blobs;

/// <summary>The given stream as content.</summary>
// Every call gives the same stream, so a second reader starts where the first one stopped.
public sealed class GivenContent(Stream raw) : ContentEnvelope(() => Task.FromResult(raw));
