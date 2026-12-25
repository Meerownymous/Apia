using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>The scopes of a member in the discussion.</summary>
// The member sees the posts that FollowerScopes allows, may change comments and likes, and may only read everything
// else.
public sealed class DiscussionScopes(Guid memberId, IReadOnlyCollection<Guid> followedIds) : ScopesEnvelope(
    new FollowerScopes(memberId, followedIds),
    new ContextScopes(typeof(Comment), typeof(Like))
);
