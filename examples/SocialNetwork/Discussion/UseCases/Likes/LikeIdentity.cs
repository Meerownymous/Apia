using Apia.Identity;

namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>The identity of a like, which is its LikeId.</summary>
public sealed class LikeIdentity() : IdentityEnvelope<Like>(like => like.LikeId);
