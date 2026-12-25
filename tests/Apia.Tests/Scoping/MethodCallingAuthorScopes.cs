using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of the posts of one author, whose condition is outside the condition language.</summary>
// It calls a method.
public sealed class MethodCallingAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        () => (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE")
    )
);
