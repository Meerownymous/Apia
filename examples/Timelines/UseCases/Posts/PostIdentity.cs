using Apia.Identity;

namespace Timelines.UseCases.Posts;

/// <summary>A post is stored under its own id.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
