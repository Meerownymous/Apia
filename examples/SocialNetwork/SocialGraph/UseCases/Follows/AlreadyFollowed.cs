namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>Outcome: the member already follows the other one.</summary>
public readonly record struct AlreadyFollowed(Guid FollowedId);
