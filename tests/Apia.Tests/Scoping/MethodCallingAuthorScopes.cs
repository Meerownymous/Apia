using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of one author's posts, with a condition outside the condition language.</summary>
// The condition calls a method.
public sealed class MethodCallingAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        () => (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE")
    )
);
