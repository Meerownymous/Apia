using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of one author's posts, with one condition for reading, saving and removing.</summary>
public sealed class StatedAuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(post => post.AuthorId == authorId)
);
