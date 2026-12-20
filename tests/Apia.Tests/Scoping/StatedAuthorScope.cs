using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, who alone sees, changes and removes them, stated once for all of it.</summary>
public sealed class StatedAuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(post => post.AuthorId == authorId);
