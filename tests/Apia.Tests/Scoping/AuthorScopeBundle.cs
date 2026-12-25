using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Scoping;

/// <summary>Two scopes of the posts of one author, one with a condition and one without.</summary>
public sealed class AuthorScopeBundle : TheoryData<Func<Guid, IScope<Post>>>
{
    public AuthorScopeBundle()
    {
        Add(author =>
            new EntityScope<Post>(
                new AuthorScopes(author)
            )
        );
        Add(author =>
            new EntityScope<Post>(
                new OwnerScopes<Post>(post => post.AuthorId, author)
            )
        );
        Add(author =>
            new EntityScope<Post>(
                new StatedAuthorScopes(author)
            )
        );
    }
}
