namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>The outcome that the network has no such post.</summary>
public readonly record struct NoSuchPost(Guid PostId);
