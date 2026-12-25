namespace Timelines.UseCases.Posts;

/// <summary>An image or a video that a post shows, named by the id of its blob.</summary>
public sealed record PostContent(ContentKind Kind, Guid BlobId);
