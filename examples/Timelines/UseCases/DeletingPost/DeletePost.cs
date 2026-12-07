namespace Timelines.UseCases.DeletingPost;

/// <summary>A person's wish to forget one of their posts.</summary>
public sealed record DeletePost(Guid OwnerId, Guid PostId);
