using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class SilentMemoryTests
{
    [Fact]
    public void Entity_NeverEnds() =>
        Assert.False(
            new SilentMemory(new RamMemory(new ExampleBlueprint()))
                .Entities<User>()
                .Entity(Guid.NewGuid())
                .IsCompleted
        );

    [Fact]
    public void Projection_NeverEnds() =>
        Assert.False(
            new SilentMemory(new RamMemory(new ExampleBlueprint()))
                .Recall()
                .Projection(new IsBackendReachableQuery<User>())
                .IsCompleted
        );

    [Fact]
    public async Task All_Ends_OnceItIsCancelled()
    {
        using var source = new CancellationTokenSource();
        var read = new SilentMemory(new RamMemory(new ExampleBlueprint()))
            .Entities<User>()
            .All()
            .ToListAsync(source.Token)
            .AsTask();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
    }

    [Fact]
    public void All_NeverEnds() =>
        Assert.False(
            new SilentMemory(new RamMemory(new ExampleBlueprint()))
                .Entities<User>()
                .All()
                .ToListAsync()
                .IsCompleted
        );

    [Fact]
    public void BranchEntity_NeverEnds() =>
        Assert.False(
            new SilentMemory(new RamMemory(new ExampleBlueprint()))
                .NewBranch()
                .Entities<User>()
                .Entity(Guid.NewGuid())
                .IsCompleted
        );

    [Fact]
    public async Task Commit_NeverEndsAndWritesNothing()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var branch = new SilentMemory(memory)
            .NewBranch();
        await branch.Save(new User(Guid.NewGuid(), "Ada"));

        Assert.Equal(
            (false, 0),
            (
                branch.Commit()
                    .IsCompleted,
                await memory.Recall()
                    .Projection(new CountQuery<User>())
            )
        );
    }
}
