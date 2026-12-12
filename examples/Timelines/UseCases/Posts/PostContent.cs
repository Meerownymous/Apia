namespace Timelines.UseCases.Posts;

/// <summary>One thing a post shows: the image or the video that the blob id names.</summary>
public sealed record PostContent(ContentKind Kind, Guid BlobId);
