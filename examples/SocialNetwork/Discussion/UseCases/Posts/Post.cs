namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>A text that a member posted.</summary>
public sealed record Post(Guid PostId, Guid AuthorId, string Text, DateTime PostedAt);
