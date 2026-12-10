using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step that records a <see cref="TypeCommit"/> for every type the inner step wrote, on one of the given
/// number of records for each type, so that a branch which asked of a type finds out that it was written.
/// </summary>
public sealed class TypeRecordingCommitStep(IStores stores, int spread, ICommitStep inner)
    : CommitStepEnvelope(async staged =>
    {
        var outcome = await inner.Outcome(staged);
        await outcome.Match(
            committed => Record(committed.Changes, stores, spread),
            _ => Task.CompletedTask
        );
        return outcome;
    })
{
    /// <summary>Writes a fresh commit of each type these entities belong to, standing on no read.</summary>
    private static Task Record(IReadOnlyCollection<Changed> written, IStores stores, int spread) =>
        new ResolvedChanges<TypeCommit>(
            stores.Store<TypeCommit>(),
            written
                .Select(entity => entity.EntityType)
                .Distinct()
                .Select(new NamedTypeId().Of)
                .Select(type => Fresh(type, spread))
                .ToList(),
            Array.Empty<Guid>(),
            new Reads(
                new Dictionary<Guid, Guid>(),
                Array.Empty<Guid>()
            )
        )
            .Write();

    /// <summary>A fresh commit of the type with this id, on one of its records picked at random.</summary>
    private static TypeCommit Fresh(Guid type, int spread) =>
        new(
            new TypeRecordId(
                Random.Shared.Next(spread)
            )
                .Of(type),
            type,
            Guid.NewGuid()
        );
}
