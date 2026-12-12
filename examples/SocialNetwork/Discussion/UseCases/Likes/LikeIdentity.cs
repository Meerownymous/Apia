using Apia.Identity;

namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>The identity of a like, given by its like id.</summary>
public sealed class LikeIdentity() : IdentityEnvelope<Like>(like => like.LikeId);
