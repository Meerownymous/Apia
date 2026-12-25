namespace SocialNetwork.Discussion.UseCases.Comments;

/// <summary>A text that a member wrote under a post.</summary>
public sealed record Comment(Guid CommentId, Guid PostId, Guid AuthorId, string Text, DateTime CommentedAt);
