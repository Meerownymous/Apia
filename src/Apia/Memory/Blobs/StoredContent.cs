namespace Apia.Memory.Blobs;

/// <summary>Raw data at a location, opened again on every call.</summary>
public sealed class StoredContent(IContents contents, Guid location)
    : ContentEnvelope(() => contents.RawData(location));
