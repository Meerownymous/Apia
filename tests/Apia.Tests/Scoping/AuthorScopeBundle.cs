using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author as a scope, without a condition and with one.</summary>
public sealed class AuthorScopeBundle : TheoryData<Func<Guid, IScope<Post>>>
{
    public AuthorScopeBundle()
    {
        Add(author => new AuthorScope(author));
        Add(author => new OwnerScope<Post>(post => post.AuthorId, author));
        Add(author => new StatedAuthorScope(author));
    }
}
