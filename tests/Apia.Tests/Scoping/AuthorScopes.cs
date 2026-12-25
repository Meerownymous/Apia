using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes in which an author sees, changes and removes only their own posts.</summary>
// They have no condition.
public sealed class AuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        () => new None(typeof(Post))
    )
);
