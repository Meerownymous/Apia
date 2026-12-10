using Apia.Identity;

namespace SocialNetwork.Content.UseCases.Likes;

/// <summary>The identity of a like: its own id.</summary>
public sealed class LikeIdentity() : IdentityEnvelope<Like>(like => like.LikeId);
