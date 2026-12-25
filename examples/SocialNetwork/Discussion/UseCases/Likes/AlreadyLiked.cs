namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>Outcome: the member likes the post already.</summary>
public readonly record struct AlreadyLiked(Guid PostId);
