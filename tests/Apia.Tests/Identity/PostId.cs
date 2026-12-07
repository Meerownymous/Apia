using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class PostId() : IdentityEnvelope<Post>(
    new AsIdentity<Post>(entity => entity.PostId)
);
