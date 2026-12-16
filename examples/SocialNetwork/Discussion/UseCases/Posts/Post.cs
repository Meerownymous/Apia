namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>A text that a member posted for an audience.</summary>
public sealed record Post(Guid PostId, Guid AuthorId, string Text, DateTime PostedAt, Audience Audience);
