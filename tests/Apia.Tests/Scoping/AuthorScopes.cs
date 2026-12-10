using Apia.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>The posts of one author as a scope, without a condition and with one.</summary>
public sealed class AuthorScopes : TheoryData<Func<Guid, IScope<Post>>>
{
    public AuthorScopes()
    {
        Add(author => new AuthorScope(author));
        Add(author => new ConditionedAuthorScope(author));
    }
}
