using System.Linq.Expressions;
using Apia.Composition;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A scoped memory is a complete boundary: behind a scope a query answers the same with and without a warp, on every backend; an unreachable backend shows as skipped.</summary>
public sealed class ScopeBoundaryTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_BehindAScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), author, "also mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            await new ScopeMemory<Guid>(memory, new EmptyWarps(), new EmptyScopes<Guid>().With(new AuthorScope()), author)
                .Recall().Aggregate(new AllPosts()).Select(post => post.Content).Order().ToListAsync(),
            await new ScopeMemory<Guid>(
                    memory,
                    new EmptyWarps().With(new StoreWideAllPosts(memory)),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    author)
                .Recall().Aggregate(new AllPosts()).Select(post => post.Content).Order().ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_BehindAScopeStatingACondition(
        ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            await new ScopeMemory<Guid>(
                    memory, new EmptyWarps(), new EmptyScopes<Guid>().With(new ConditionedAuthorScope()), author)
                .Recall().Aggregate(new AllPosts()).Select(post => post.Content).ToListAsync(),
            await new ScopeMemory<Guid>(
                    memory,
                    new EmptyWarps().With(new StoreWideAllPosts(memory)),
                    new EmptyScopes<Guid>().With(new ConditionedAuthorScope()),
                    author)
                .Recall().Aggregate(new AllPosts()).Select(post => post.Content).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_LeaveOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        ITheoryMemories memories)
        => Assert.Empty(
            await new ScopeMemory<Guid>(
                    memories.Memory(new EmptyWarps()),
                    new EmptyWarps().With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow))),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    Guid.NewGuid())
                .Recall().Aggregate(new AllPosts()).ToListAsync());

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_WhenTheWarpNamesAScopedTypeItDoesNotReturn(
        ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = new User(Guid.NewGuid(), "Ralph");
        var branch = memory.Branches().Branch();
        await branch.Save(stranger);
        await branch.Save(new Post(Guid.NewGuid(), stranger.UserId, "someone else's", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            await new ScopeMemory<Guid>(memory, new EmptyWarps(), new EmptyScopes<Guid>().With(new AuthorScope()), reader)
                .Recall().Aggregate(new UserFeed(stranger.UserId, 20)).CountAsync(),
            await new ScopeMemory<Guid>(
                    memory,
                    new EmptyWarps().With(new HandWrittenUserFeed()),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    reader)
                .Recall().Aggregate(new UserFeed(stranger.UserId, 20)).CountAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAWarp_WhenTheWarpNamesAScopedType(
        ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow));
        await branch.Save(new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UtcNow));
        await branch.Commit();

        Assert.Equal(
            await new ScopeMemory<Guid>(memory, new EmptyWarps(), new EmptyScopes<Guid>().With(new AuthorScope()), reader)
                .Recall().Projection(new PostCount(stranger)),
            await new ScopeMemory<Guid>(
                    memory,
                    new EmptyWarps().With(new HandWrittenPostCount(41)),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    reader)
                .Recall().Projection(new PostCount(stranger)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheWarpNamesNoScopedType(ITheoryMemories memories)
        => Assert.Equal(
            41,
            await new ScopeMemory<Guid>(
                    memories.Memory(new EmptyWarps()),
                    new EmptyWarps().With(new HandWrittenMeasurementCount(41)),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    Guid.NewGuid())
                .Recall().Projection(new MeasurementCount()));

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Warp_IsOfferedTheScopesCondition_WhenTheScopeStatesOne(ITheoryMemories memories)
    {
        var offered = new List<Expression<Func<Post, bool>>>();
        await new ScopeMemory<Guid>(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps().With(new ConditionRecordingAllPosts(offered)),
                new EmptyScopes<Guid>().With(new ConditionedAuthorScope()),
                Guid.NewGuid())
            .Recall().Aggregate(new AllPosts()).ToListAsync();

        Assert.False(
            offered.Single().Compile()(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_LeavesOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        ITheoryMemories memories)
        => Assert.Empty(
            await new ScopeMemory<Guid>(
                    memories.Memory(new EmptyWarps()),
                    new EmptyWarps().With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow))),
                    new EmptyScopes<Guid>().With(new AuthorScope()),
                    Guid.NewGuid())
                .Branches().Branch()
                .Recall().Aggregate(new AllPosts()).ToListAsync());
}
