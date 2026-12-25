using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a comment, which is its CommentId.</summary>
public sealed class CommentIdentity() : IdentityEnvelope<Comment>(entity => entity.CommentId);
