using Apia.Identity;

namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>The identity of a post: its own id.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(post => post.PostId);
