using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a comment: its CommentId.</summary>
public sealed class CommentIdentity() : IdentityEnvelope<Comment>(entity => entity.CommentId);
