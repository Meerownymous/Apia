namespace Apia.Memory.Blobs;

/// <summary>Content made of a function that opens its stream.</summary>
public sealed class LambdaContent(Func<Task<Stream>> stream) : ContentEnvelope(stream);
