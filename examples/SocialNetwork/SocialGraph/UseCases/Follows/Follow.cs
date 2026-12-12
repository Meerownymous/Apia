namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>The fact that one member follows another.</summary>
public sealed record Follow(Guid FollowId, Guid FollowerId, Guid FollowedId);
