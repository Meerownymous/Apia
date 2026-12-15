using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>What a scope permits to be written and removed, which every scope answers for itself.</summary>
public sealed class ScopeTests
{
    [Fact]
    public async Task Branch_Save_Throws_WhenTheScopeRefusesTheWrite()
    {
        var author = Guid.NewGuid();
        var branch =
            new ScopedMemory(
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ChangeForbiddingScope<Post>(
                            new AuthorScope(author)
                        )
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await branch.Save(
                    new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
                )
        );
    }

    [Fact]
    public async Task Branch_Save_Stages_WhenTheScopePermitsTheWrite()
    {
        var author = Guid.NewGuid();
        var branch =
            new ScopedMemory(
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    )
            ).Branches()
                .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Single(
            await branch.All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Branch_Delete_Throws_WhenTheScopeRefusesTheRemoval()
    {
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow);
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ChangeForbiddingScope<Post>(
                            new AuthorScope(author)
                        )
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }

    [Fact]
    public async Task Branch_Delete_Throws_WhenTheEntityIsOutsideTheScope()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow);
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }

    [Fact]
    public async Task Branch_Save_Stages_WhenTheScopeRefusesOnlyTheRemoval()
    {
        var author = Guid.NewGuid();
        var branch =
            new ScopedMemory(
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new DeletionForbiddingAuthorScope(author)
                    )
            ).Branches()
                .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Single(
            await branch.All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_All_StaysInsideEachScope_WhenTheScopesDecideByDifferentValues()
    {
        var author = Guid.NewGuid();
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await seedingBranch.Commit();
        var recall =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    ).With(
                        new UsernameScope("Ralph")
                    )
            ).Recall();

        Assert.Equal(
            new[] { "mine", "Ralph" },
            await recall.All<Post>()
                .Select(post => post.Content)
                .Concat(
                    recall.All<User>()
                        .Select(user => user.Username)
                ).ToListAsync()
        );
    }

    [Fact]
    public async Task Branch_Delete_Throws_WhenTheScopeRefusesOnlyTheRemoval()
    {
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow);
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new DeletionForbiddingAuthorScope(author)
                    )
            ).Branches()
                .Branch();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }
}
