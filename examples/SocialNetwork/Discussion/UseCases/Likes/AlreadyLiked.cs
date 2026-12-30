namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>Outcome: the member already likes the post.</summary>
public readonly record struct AlreadyLiked(Guid PostId);
