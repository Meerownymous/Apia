using Apia.Identity;

namespace Timelines.UseCases.Posts;

/// <summary>Identity of a post: its PostId.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
