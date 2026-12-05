using Apia.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>The author rule as a test the process applies and as a condition a backend takes; a read answers the same through either.</summary>
public sealed class AuthorScopes : TheoryData<IScope<Post, Guid>>
{
    public AuthorScopes()
    {
        Add(new AuthorScope());
        Add(new ConditionedAuthorScope());
    }
}
