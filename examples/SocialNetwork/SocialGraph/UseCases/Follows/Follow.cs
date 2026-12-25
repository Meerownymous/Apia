namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>One member follows another.</summary>
public sealed record Follow(Guid FollowId, Guid FollowerId, Guid FollowedId);
