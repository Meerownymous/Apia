namespace Apia_App.Likes;

/// <summary>A reader likes a post.</summary>
public sealed record Like(Guid LikeId, Guid PostId, Guid ReaderId);
