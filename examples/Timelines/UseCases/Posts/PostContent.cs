namespace Timelines.UseCases.Posts;

/// <summary>Image or video a post shows, named by the id of its blob.</summary>
public sealed record PostContent(ContentKind Kind, Guid BlobId);
