using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author, its condition calling a method of its own, which lies outside the condition language.</summary>
public sealed class MethodCallingAuthorScope(Guid authorId)
    : ScopeEnvelope<Post>(
        post => post.AuthorId == authorId,
        () => (Expression<Func<Post, bool>>)(post => post.Content.ToUpper() == "MINE")
    );
