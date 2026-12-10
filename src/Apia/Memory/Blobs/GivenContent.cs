namespace Apia.Memory.Blobs;

/// <summary>The given stream as content: every call hands out this one stream.</summary>
public sealed class GivenContent(Stream raw) : ContentEnvelope(() => Task.FromResult(raw));
