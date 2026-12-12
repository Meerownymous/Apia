using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ScopeSmartsTests
{
    [Fact]
    public void CanWrite_IsFalse_WhereTheScopeForbidsIt() =>
        Assert.False(
            new EmptyScopes()
                .With(
                    new AuthorScope(Guid.NewGuid())
                )
                .CanWrite(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                )
        );

    [Fact]
    public void CanWrite_IsFalse_WhereNoScopeCoversTheEntity() =>
        Assert.False(
            new EmptyScopes()
                .CanWrite(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "anyone's", 0, DateTime.UnixEpoch)
                )
        );

    [Fact]
    public void CanDelete_IsFalse_WhereTheScopeForbidsOnlyTheRemoval()
    {
        var author = Guid.NewGuid();

        Assert.False(
            new EmptyScopes()
                .With(
                    new DeletionForbiddingAuthorScope(author)
                )
                .CanDelete(
                    new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch)
                )
        );
    }

    [Fact]
    public void CanDelete_IsFalse_WhereNoScopeCoversTheEntity() =>
        Assert.False(
            new EmptyScopes()
                .CanDelete(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "anyone's", 0, DateTime.UnixEpoch)
                )
        );
}
