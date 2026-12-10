using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit into the given stores that renews a version of each type it writes; where a question rests on other
/// versions than the stored ones, it is Stale.
/// </summary>
/// <remarks>Stale for versions alone, it names nothing.</remarks>
public sealed class TypeVersioningCommit(IStores stores, int versionsPerType)
    : CommitEnvelope(async staged =>
    {
        var versions = await StoredVersions(
            VersionIds(staged.Questions(), versionsPerType),
            stores
        );
        var stands = staged
            .Questions()
            .All(question => question.RestsOn(versions));
        var outcome = await (
            stands
                ? new StoreCommit(stores)
                    .Outcome(staged)
                : StaleOutcome(staged, stores)
        );
        await outcome.Match(
            committed =>
                Write(
                    FreshVersions(committed.Changes, versionsPerType),
                    stores
                ),
            _ => Task.CompletedTask
        );
        return outcome;
    })
{
    /// <summary>The commit that keeps one version of each type.</summary>
    public TypeVersioningCommit(IStores stores) : this(stores, 1)
    {
    }

    /// <summary>The outcome that names the moved reads.</summary>
    private static async Task<OneOf<Committed, Stale>> StaleOutcome(IStagings staged, IStores stores) =>
        new Stale(
            await staged.Changes(stores)
                .StaleReads()
        );

    /// <summary>The stored versions under these ids.</summary>
    private static async Task<IReadOnlyCollection<TypeVersion>> StoredVersions(Guid[] ids, IStores stores) =>
        ids.Length == 0
            ? Array.Empty<TypeVersion>()
            : await stores
                .Store<TypeVersion>()
                .Matching(version => ids.Contains(version.Id))
                .ToListAsync();

    /// <summary>The ids of every version of the types these questions rest on.</summary>
    private static Guid[] VersionIds(IEnumerable<IQuestion> questions, int versionsPerType) =>
        questions
            .SelectMany(question => question.Types())
            .Distinct()
            .SelectMany(type => VersionIds(type, versionsPerType))
            .ToArray();

    private static IEnumerable<Guid> VersionIds(Guid type, int versionsPerType) =>
        Enumerable
            .Range(0, versionsPerType)
            .Select(number => VersionId(type, number));

    private static Guid VersionId(Guid type, int number) =>
        new NumberedIdentity(number)
            .Of(type);

    private static Task Write(IReadOnlyCollection<TypeVersion> versions, IStores stores) =>
        versions.Count == 0
            ? Task.CompletedTask
            : stores
                .Store<TypeVersion>()
                .Write(
                    versions,
                    Array.Empty<Guid>(),
                    new Reads(
                        new Dictionary<Guid, Guid>(),
                        Array.Empty<Guid>()
                    )
                );

    /// <summary>A fresh version of each type these entities belong to.</summary>
    private static IReadOnlyCollection<TypeVersion> FreshVersions(IEnumerable<Changed> written, int versionsPerType) =>
        written
            .Select(entity => entity.EntityType)
            .Distinct()
            .Select(new TypeNameIdentity().Of)
            .Select(type => FreshVersion(type, versionsPerType))
            .ToList();

    /// <summary>A version of the type with this id, under one of its ids picked at random.</summary>
    private static TypeVersion FreshVersion(Guid type, int versionsPerType) =>
        new(
            VersionId(
                type,
                Random.Shared.Next(versionsPerType)
            ),
            type,
            Guid.NewGuid()
        );
}
