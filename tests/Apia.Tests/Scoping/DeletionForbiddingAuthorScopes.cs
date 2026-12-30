using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes in which an author sees and changes only their own posts, and can't remove any.</summary>
public sealed class DeletionForbiddingAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        post => post.AuthorId == authorId,
        _ => false,
        () => new None(typeof(Post))
    )
);
