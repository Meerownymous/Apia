using Apia.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>
/// The author rule in both of the shapes a scope may state it in: as a test the process applies and as
/// a condition a backend can take. A read answers the same through either, which is what lets a scope
/// choose the shape its backend is best served by.
/// </summary>
public sealed class AuthorScopes : TheoryData<IScope<Post, Guid>>
{
    public AuthorScopes()
    {
        Add(new AuthorScope());
        Add(new ConditionedAuthorScope());
    }
}
