using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, its condition calling a method of its own, which lies outside the condition language.</summary>
public sealed class MethodCallingAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() =>
        (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE");
}
