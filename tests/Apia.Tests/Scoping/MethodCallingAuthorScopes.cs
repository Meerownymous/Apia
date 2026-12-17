using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>
/// Scopes of the posts of one author, whose condition calls a method of its own, which lies outside the condition
/// language.
/// </summary>
public sealed class MethodCallingAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        () => (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE")
    )
);
