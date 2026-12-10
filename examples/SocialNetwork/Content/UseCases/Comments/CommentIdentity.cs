using Apia.Identity;

namespace SocialNetwork.Content.UseCases.Comments;

/// <summary>The identity of a comment: its own id.</summary>
public sealed class CommentIdentity() : IdentityEnvelope<Comment>(comment => comment.CommentId);
