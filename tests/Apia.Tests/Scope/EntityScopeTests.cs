using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class EntityScopeTests
{
    [Fact]
    public void CanWrite_IsFalse_WhereTheScopeForbidsIt() =>
        Assert.False(
            new EntityScope<Post>(
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).CanWrite(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
            )
        );

    [Fact]
    public void CanWrite_IsFalse_WhereNoScopeCoversTheEntity() =>
        Assert.False(
            new EntityScope<Post>(new EmptyScopes())
                .CanWrite(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "anyone's", 0, DateTime.UnixEpoch)
                )
        );

    [Fact]
    public void CanDelete_IsFalse_WhereTheScopeForbidsOnlyTheRemoval()
    {
        var author = Guid.NewGuid();

        Assert.False(
            new EntityScope<Post>(
                new EmptyScopes()
                    .With(
                        new DeletionForbiddingAuthorScope(author)
                    )
            ).CanDelete(
                new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch)
            )
        );
    }

    [Fact]
    public void CanDelete_IsFalse_WhereNoScopeCoversTheEntity() =>
        Assert.False(
            new EntityScope<Post>(new EmptyScopes())
                .CanDelete(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "anyone's", 0, DateTime.UnixEpoch)
                )
        );

    [Fact]
    public void Includes_IsTrue_WhereNoScopeCoversTheEntity() =>
        Assert.True(
            new EntityScope<Post>(new EmptyScopes())
                .Includes(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "anyone's", 0, DateTime.UnixEpoch)
                )
        );
}
