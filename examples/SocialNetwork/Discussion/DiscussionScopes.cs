using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// The discussion as a member sees it: the posts their follows show, comments and likes to change, every other entity
/// to read.
/// </summary>
public sealed class DiscussionScopes(Guid memberId, IReadOnlyCollection<Guid> followedIds) : ScopesEnvelope(
    new ContextScopes(typeof(Comment), typeof(Like))
        .With(
            new FollowerScope(memberId, followedIds)
        )
);
