using System.Linq.Expressions;
using Apia;
using Apia.Scope;
using OneOf;

namespace Timelines.UseCases.Posts;

/// <summary>A post belongs to the person who posted it, who alone reads, changes and removes it.</summary>
public sealed class PostOfOwner : IScope<Post, Guid>
{
    public bool Includes(Post post, Guid ownerId) => post.OwnerId == ownerId;

    public bool CanWrite(Post post, Guid ownerId) => post.OwnerId == ownerId;

    public bool CanDelete(Post post, Guid ownerId) => post.OwnerId == ownerId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition(Guid ownerId) =>
        (Expression<Func<Post, bool>>)(post => post.OwnerId == ownerId);
}
