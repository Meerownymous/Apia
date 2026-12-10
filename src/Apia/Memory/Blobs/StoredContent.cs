namespace Apia.Memory.Blobs;

/// <summary>The raw data under the given location of the contents, opened afresh on every call.</summary>
public sealed class StoredContent(IContents contents, Guid location)
    : ContentEnvelope(() => contents.Stream(location));
