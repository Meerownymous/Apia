using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scope of one author's posts, with one condition for reading, saving and removing.</summary>
public sealed class StatedAuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(post => post.AuthorId == authorId);
