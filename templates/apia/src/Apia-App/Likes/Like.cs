namespace Apia_App.Likes;

/// <summary>The fact that a reader likes a post.</summary>
public sealed record Like(Guid LikeId, Guid PostId, Guid ReaderId);
