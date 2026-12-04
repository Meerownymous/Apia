using Apia.Composition;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// A query reads the entity types it names and those alone, on every backend and behind every scope.
/// The recall a query answers through holds out the vaults it named, so a read beyond them stops with
/// a message naming the query and the type, and that message carries the fix — see
/// docs/adr/0006-scopes-hold-for-overrides.md.
/// </summary>
public sealed class UndeclaredReadTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_NameTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        IBackend backend)
    {
        var memory = backend.Memory();

        Assert.Equal(
            "UnnamedMeasurements reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurements.ReadTypes(), which lists every entity type a query reads.",
            (await Record.ExceptionAsync(
                async () => await memory.Recall().Aggregate(new UnnamedMeasurements()).ToListAsync()))?.Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_NamesTheQueryAndTheType_WhenTheQueryReadsATypeItLeftUnnamed(
        IBackend backend)
    {
        var memory = backend.Memory();

        Assert.Equal(
            "UnnamedMeasurementCount reads Measurement. Name typeof(Measurement) in " +
            "UnnamedMeasurementCount.ReadTypes(), which lists every entity type a query reads.",
            (await Record.ExceptionAsync(
                async () => await memory.Recall().Projection(new UnnamedMeasurementCount())))?.Message);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_Aggregate_Results_Fail_WhenTheQueryReadsATypeItLeftUnnamed(IBackend backend)
    {
        var branch = backend.Memory().Branches().Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await branch.Recall().Aggregate(new UnnamedMeasurements()).ToListAsync());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Scoped_Recall_Projection_Result_Fails_WhenTheQueryReadsATypeItLeftUnnamed(IBackend backend)
    {
        var memory = new ScopeMemory<Guid>(
            backend.Memory(),
            new EmptyOverrides(),
            new EmptyScopes<Guid>().With(new AuthorScope()),
            Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await memory.Recall().Projection(new UnnamedMeasurementCount()));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_ComeFromTheOverride_WhenTheQueryReadsATypeItLeftUnnamed(IBackend backend)
    {
        var memory = backend.Memory(new EmptyOverrides().With(new HandWrittenMeasurements()));

        Assert.Single(await memory.Recall().Aggregate(new UnnamedMeasurements()).ToListAsync());
    }
}
