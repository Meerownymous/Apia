using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a post, given by its post id.</summary>
public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
