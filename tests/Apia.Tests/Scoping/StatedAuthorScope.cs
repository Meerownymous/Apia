using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>A scope of the posts of one author, with one condition for reading, saving and removing.</summary>
public sealed class StatedAuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(post => post.AuthorId == authorId);
