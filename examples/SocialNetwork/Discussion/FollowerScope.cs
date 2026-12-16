using System.Linq.Expressions;
using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion;

/// <summary>
/// Posts as the given member sees them: those for everyone, their own and those of the authors they follow, each
/// changed by its author.
/// </summary>
public sealed class FollowerScope : ScopeEnvelope<Post>
{
    /// <summary>The posts as the member sees them who follows the authors of the given ids.</summary>
    public FollowerScope(Guid memberId, IReadOnlyCollection<Guid> followedIds)
        : this(
            memberId,
            SeenByMember(memberId, followedIds)
        )
    {
    }

    private FollowerScope(Guid memberId, Expression<Func<Post, bool>> seenByMember)
        : this(
            memberId,
            seenByMember,
            // Interpreted: compiling costs more than testing the few posts a scope lives for.
            new Lazy<Func<Post, bool>>(() => seenByMember.Compile(preferInterpretation: true))
        )
    {
    }

    private FollowerScope(Guid memberId, Expression<Func<Post, bool>> seenByMember, Lazy<Func<Post, bool>> seen)
        : base(
            post => seen.Value(post),
            post => post.AuthorId == memberId,
            post => post.AuthorId == memberId,
            () => seenByMember
        )
    {
    }

    /// <summary>The posts that the member sees who follows the authors.</summary>
    private static Expression<Func<Post, bool>> SeenByMember(Guid memberId, IReadOnlyCollection<Guid> followedIds) =>
        post => post.Audience == Audience.Everyone || post.AuthorId == memberId || followedIds.Contains(post.AuthorId);
}
