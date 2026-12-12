using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// Comments and likes unrestricted, posts as the given member sees them who follows the given authors, every other
/// entity read only.
/// </summary>
public sealed class DiscussionScopes(Guid memberId, IReadOnlyCollection<Guid> followedIds) : ScopesEnvelope(
    new ContextScopes(typeof(Comment), typeof(Like))
        .With(
            new FollowerScope(memberId, followedIds)
        )
);
