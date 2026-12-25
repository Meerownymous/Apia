using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a post: its PostId.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
