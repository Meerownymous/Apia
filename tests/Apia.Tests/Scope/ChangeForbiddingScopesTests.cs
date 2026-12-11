using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ChangeForbiddingScopesTests
{
    [Fact]
    public async Task Scope_ForbidsSavingAnEntityThatNoneWasGivenFor() => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await new ScopedMemory(
                new RamMemory(new ExampleBlueprint()),
                new EmptyWarps(),
                new ChangeForbiddingScopes()
                    .With(
                        new UsernameScope("Ada")
                    )
            )
                .Branches()
                .Branch()
                .Save(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
                )
        );

    [Fact]
    public async Task Scope_ForbidsDeletingAnEntityThatNoneWasGivenFor()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new ChangeForbiddingScopes()
            )
                .Branches()
                .Branch()
                .Delete<Post>(post.PostId)
        );
    }

    [Fact]
    public async Task Scope_ShowsAnEntityThatNoneWasGivenFor()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();

        Assert.Equal(
            [post],
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new ChangeForbiddingScopes()
            )
                .All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public void Scope_PermitsWhatAGivenScopePermits() =>
        Assert.True(
            new ChangeForbiddingScopes()
                .With(
                    new UsernameScope("Ada")
                )
                .CanWrite(
                    new User(Guid.NewGuid(), "Ada")
                )
        );
}
