namespace Apia.Memory.Blobs;

/// <summary>The raw data at the given location, opened anew by each call.</summary>
public sealed class StoredContent(IContents contents, Guid location)
    : ContentEnvelope(() => contents.Stream(location));
