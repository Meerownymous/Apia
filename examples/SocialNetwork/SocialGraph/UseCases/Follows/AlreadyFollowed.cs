namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>Outcome: the member follows the other one already.</summary>
public readonly record struct AlreadyFollowed(Guid FollowedId);
