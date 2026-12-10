namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>The kind of post and the id of a blob that no post shows.</summary>
public sealed record UnshownBlob(PostKind Kind, Guid BlobId);
