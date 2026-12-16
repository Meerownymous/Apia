using System.Linq.Expressions;
using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion;

/// <summary>Posts as a member sees them: those for everyone, their own and those of the authors they follow.</summary>
public sealed class FollowerScope : ScopeEnvelope<Post>
{
    /// <summary>Posts as the member sees them who follows these authors.</summary>
    public FollowerScope(Guid memberId, IReadOnlyCollection<Guid> followedIds)
        : this(
            memberId,
            SeenByMemberStatement(memberId, followedIds)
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

    /// <summary>The statement a post meets where the member who follows these authors sees it.</summary>
    private static Expression<Func<Post, bool>> SeenByMemberStatement(Guid memberId, IReadOnlyCollection<Guid> followedIds) =>
        post => post.Audience == Audience.Everyone || post.AuthorId == memberId || followedIds.Contains(post.AuthorId);
}
