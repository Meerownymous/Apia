using Apia.Identity;

namespace Timelines.Posts;

/// <summary>A post is stored under its own id.</summary>
public sealed class PostId() : IdentityEnvelope<Post>(entity => entity.PostId);
