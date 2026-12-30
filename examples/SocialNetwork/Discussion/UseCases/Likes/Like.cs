namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>Like that a member gave a post.</summary>
public sealed record Like(Guid LikeId, Guid MemberId, Guid PostId);
