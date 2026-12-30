using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>Scopes of a member in the discussion.</summary>
// The member sees the posts FollowerScopes allows and may change their own. They may also change comments and likes, and
// only read everything else.
public sealed class DiscussionScopes(Guid memberId, IReadOnlyCollection<Guid> followedIds) : ScopesEnvelope(
    new FollowerScopes(memberId, followedIds),
    new ContextScopes(typeof(Comment), typeof(Like))
);
