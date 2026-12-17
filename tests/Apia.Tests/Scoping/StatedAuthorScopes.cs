using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of the posts of one author, who alone sees, changes and removes them, stated once for all of it.</summary>
public sealed class StatedAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(post => post.AuthorId == authorId)
);
