namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>Link from a member to another member they follow.</summary>
public sealed record Follow(Guid FollowId, Guid FollowerId, Guid FollowedId);
