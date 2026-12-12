using System.Linq.Expressions;
using Apia;
using Apia.Memory.Scope;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion;

/// <summary>
/// Posts as the given member sees them who follows the given authors: those for everyone, their own and those of the
/// authors they follow, each saved and removed by its author alone.
/// </summary>
public sealed class FollowerScope(Guid memberId, IReadOnlyCollection<Guid> followedIds) : IScope<Post>
{
    // Interpreted: compiling costs more than testing the few posts a scope lives for.
    private readonly Lazy<Func<Post, bool>> seenByMember = new(() =>
        SeenByMember(memberId, followedIds)
            .Compile(preferInterpretation: true)
    );

    public bool Includes(Post entity) => seenByMember.Value(entity);

    public bool CanWrite(Post entity) => entity.AuthorId == memberId;

    public bool CanDelete(Post entity) => entity.AuthorId == memberId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() => SeenByMember(memberId, followedIds);

    /// <summary>The posts that the member sees who follows the authors.</summary>
    private static Expression<Func<Post, bool>> SeenByMember(Guid memberId, IReadOnlyCollection<Guid> followedIds) =>
        post => post.Audience == Audience.Everyone || post.AuthorId == memberId || followedIds.Contains(post.AuthorId);
}
