using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class CommentId() : IdentityEnvelope<Comment>(
    new AsIdentity<Comment>(entity => entity.CommentId)
);
