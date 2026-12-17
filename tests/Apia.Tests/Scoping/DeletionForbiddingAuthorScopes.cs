using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of the posts of one author, who alone sees and changes them; nobody removes them.</summary>
public sealed class DeletionForbiddingAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(
        post => post.AuthorId == authorId,
        post => post.AuthorId == authorId,
        _ => false,
        () => new None(typeof(Post))
    )
);
