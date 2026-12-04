using Apia.Composition;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// A query reads the entity types it names and those alone, on every backend, inside a branch and
/// behind a scope alike. The recall a query answers through exposes the vaults it named, so a read
/// beyond them stops with a message naming the query and the type, and that message carries the fix —
/// see docs/adr/0006-scopes-hold-for-overrides.md.
/// </summary>
public sealed class UndeclaredReadTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_NameTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        ITheoryMemories memories)
    {
        Assert.Equal(
            "UnnamedMeasurements reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurements.ReadTypes(), which lists every entity type a query reads.",
            (await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                    await memories.Memory(new EmptyOverrides()).Recall().Aggregate(new UnnamedMeasurements()).ToListAsync())).Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_NamesTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        ITheoryMemories memories)
    {
        Assert.Equal(
            "UnnamedMeasurementCount reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurementCount.ReadTypes(), which lists every entity type a query reads.",
            (await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                    await memories.Memory(new EmptyOverrides()).Recall().Projection(new UnnamedMeasurementCount()))).Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_Aggregate_Results_NameTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        ITheoryMemories memories)
    {
        Assert.Equal(
            "UnnamedMeasurements reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurements.ReadTypes(), which lists every entity type a query reads.",
            (await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await memories.Memory(new EmptyOverrides()).Branches().Branch()
                    .Recall().Aggregate(new UnnamedMeasurements()).ToListAsync())).Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Scoped_Recall_Projection_Result_NamesTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        ITheoryMemories memories)
    {
        Assert.Equal(
            "UnnamedMeasurementCount reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurementCount.ReadTypes(), which lists every entity type a query reads.",
            (await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await new ScopeMemory<Guid>(
                        memories.Memory(new EmptyOverrides()),
                        new EmptyOverrides(),
                        new EmptyScopes<Guid>().With(new AuthorScope()),
                        Guid.NewGuid())
                    .Recall().Projection(new UnnamedMeasurementCount()))).Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_Aggregate_Results_ReadEveryTypeTheBranchStaged(ITheoryMemories memories)
    {
        var staged = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var author = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), author.UserId, "staged", 3, staged);
        var branch = memories.Memory(new EmptyOverrides()).Branches().Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(new Comment(Guid.NewGuid(), post.PostId, author.UserId, "staged too", staged));

        Assert.Equal(
            new UserPostSummary(post.PostId, author.Username, post.Content, post.LikeCount, 1, staged),
            (await branch.Recall().Aggregate(new UserFeed(author.UserId, 1)).ToListAsync()).Single());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_CountsItsOwnTypeAndTheTypeOfTheQueryItAsks(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyOverrides());
        var branch = memory.Branches().Branch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "counted", 0, DateTime.UtcNow));
        await branch.Save(new Measurement(Guid.NewGuid(), 21.5));
        await branch.Save(new Measurement(Guid.NewGuid(), 23.0));
        await branch.Commit();

        Assert.Equal(3, await memory.Recall().Projection(new AskedMeasurementCount()));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_ComeFromTheOverride_WhenTheQueryReadsATypeItLeftUnnamed(ITheoryMemories memories)
    {
        Assert.Single(
            await memories.Memory(new EmptyOverrides().With(new HandWrittenMeasurements()))
                .Recall().Aggregate(new UnnamedMeasurements()).ToListAsync());
    }
}
