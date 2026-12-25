using Apia.Identity;

namespace SocialNetwork.Discussion.UseCases.Likes;

/// <summary>Identity of a like: its LikeId.</summary>
public sealed class LikeIdentity() : IdentityEnvelope<Like>(like => like.LikeId);
