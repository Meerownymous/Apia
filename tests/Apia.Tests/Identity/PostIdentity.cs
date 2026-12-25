using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a post, which is its PostId.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
