using System.Linq.Expressions;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>The author rule as a condition calling a method of its own, which stops every read behind it.</summary>
public sealed class UntranslatableAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() =>
        (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE");
}
