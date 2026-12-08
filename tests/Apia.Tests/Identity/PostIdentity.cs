using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
