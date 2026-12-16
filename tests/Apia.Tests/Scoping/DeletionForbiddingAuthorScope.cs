using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, who alone sees and changes them; nobody removes them.</summary>
public sealed class DeletionForbiddingAuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(
        post => post.AuthorId == authorId,
        post => post.AuthorId == authorId,
        _ => false,
        () => new None(typeof(Post))
    );
