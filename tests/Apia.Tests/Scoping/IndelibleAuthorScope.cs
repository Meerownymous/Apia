using System.Linq.Expressions;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>An author who may read and change their own posts and remove none of them.</summary>
public sealed class IndelibleAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity) => false;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() => new None(typeof(Post));
}
