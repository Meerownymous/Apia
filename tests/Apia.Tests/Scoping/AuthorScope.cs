using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, who alone sees, changes and removes them; it has no condition.</summary>
public sealed class AuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(
        post => post.AuthorId == authorId,
        () => new None(typeof(Post))
    );
