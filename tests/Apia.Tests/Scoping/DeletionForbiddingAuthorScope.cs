using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, who alone sees and changes them; nobody removes them.</summary>
public sealed class DeletionForbiddingAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity) => false;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() => new None(typeof(Post));
}
