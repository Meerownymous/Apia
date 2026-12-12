namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>The fact that a member likes a post.</summary>
public sealed record Like(Guid LikeId, Guid MemberId, Guid PostId);
