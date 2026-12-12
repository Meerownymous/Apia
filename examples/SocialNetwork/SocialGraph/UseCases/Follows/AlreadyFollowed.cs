namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>The outcome that the member follows the other one already.</summary>
public readonly record struct AlreadyFollowed(Guid FollowedId);
