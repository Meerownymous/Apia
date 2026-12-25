namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>A member likes a post.</summary>
public sealed record Like(Guid LikeId, Guid MemberId, Guid PostId);
