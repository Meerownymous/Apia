using Apia.Identity;

namespace SocialNetwork.SocialGraph.UseCases.Follows;

/// <summary>The identity of a follow: its own id.</summary>
public sealed class FollowIdentity() : IdentityEnvelope<Follow>(follow => follow.FollowId);
