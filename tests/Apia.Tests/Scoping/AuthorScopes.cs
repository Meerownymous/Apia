using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of the posts of one author, who alone sees, changes and removes them; they have no condition.</summary>
public sealed class AuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        () => new None(typeof(Post))
    )
);
