using Apia.Identity;

namespace Timelines.UseCases.Posts;

/// <summary>The identity of a post: its own id.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
