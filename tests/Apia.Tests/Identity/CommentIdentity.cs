using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a comment, given by its comment id.</summary>
public sealed class CommentIdentity() : IdentityEnvelope<Comment>(entity => entity.CommentId);
