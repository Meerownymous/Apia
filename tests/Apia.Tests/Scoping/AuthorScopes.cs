using Apia.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>The author rule for a given author, as a test the process applies and as a condition a backend takes; a read answers the same through either.</summary>
public sealed class AuthorScopes : TheoryData<Func<Guid, IScope<Post>>>
{
    public AuthorScopes()
    {
        Add(author => new AuthorScope(author));
        Add(author => new ConditionedAuthorScope(author));
    }
}
