using Apia.Identity;

namespace SocialNetwork.Discussion.UseCases.Comments;

/// <summary>The identity of a comment: its own id.</summary>
public sealed class CommentIdentity() : IdentityEnvelope<Comment>(comment => comment.CommentId);
