using System.Linq.Expressions;
using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion;

/// <summary>Scopes of a member who sees public posts, their own, and those of authors they follow.</summary>
public sealed class FollowerScopes : ScopesEnvelope
{
    public FollowerScopes(Guid memberId, IReadOnlyCollection<Guid> followedIds)
        : this(
            memberId,
            SeenByMemberStatement(memberId, followedIds)
        )
    {
    }

    private FollowerScopes(Guid memberId, Expression<Func<Post, bool>> seenByMember)
        : this(
            memberId,
            seenByMember,
            // The condition is interpreted, for a scope tests only a few posts, and compiling it would take longer.
            new Lazy<Func<Post, bool>>(() => seenByMember.Compile(preferInterpretation: true))
        )
    {
    }

    private FollowerScopes(Guid memberId, Expression<Func<Post, bool>> seenByMember, Lazy<Func<Post, bool>> seen)
        : base(
            new EntityScopes<Post>(
                post => seen.Value(post),
                post => post.AuthorId == memberId,
                post => post.AuthorId == memberId,
                () => seenByMember
            )
        )
    {
    }

    /// <summary>Condition for the posts a member sees who follows these authors.</summary>
    private static Expression<Func<Post, bool>> SeenByMemberStatement(Guid memberId, IReadOnlyCollection<Guid> followedIds) =>
        post => post.Audience == Audience.Everyone || post.AuthorId == memberId || followedIds.Contains(post.AuthorId);
}
