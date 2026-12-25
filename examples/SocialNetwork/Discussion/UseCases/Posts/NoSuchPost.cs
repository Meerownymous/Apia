namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>Outcome: the network has no such post.</summary>
public readonly record struct NoSuchPost(Guid PostId);
