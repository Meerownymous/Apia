namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>The outcome that the member likes the post already.</summary>
public readonly record struct AlreadyLiked(Guid PostId);
