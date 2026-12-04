using System.Linq.Expressions;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>
/// The author rule stated as a condition that calls a method of its own on the entity, which Apia's
/// condition language does not hold. A read behind this scope stops naming that call, so a scope is
/// held to the language a caller's condition is held to.
/// </summary>
public sealed class UntranslatableAuthorScope : IScope<Post, Guid>
{
    public bool Includes(Post entity, Guid authorId) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity, Guid authorId) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity, Guid authorId) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition(Guid authorId)
        => (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE");
}
