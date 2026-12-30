namespace Timelines.UseCases.Posts;

/// <summary>Image or video in a post, given by the id of its blob.</summary>
public sealed record PostContent(ContentKind Kind, Guid BlobId);
