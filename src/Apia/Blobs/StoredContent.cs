namespace Apia.Blobs;

/// <summary>Raw data kept in a memory's contents, opened afresh from there on every read.</summary>
public sealed class StoredContent(IContents contents, Guid location)
    : ContentEnvelope(() => contents.Content(location));
