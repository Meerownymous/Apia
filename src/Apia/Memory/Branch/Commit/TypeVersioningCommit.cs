using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit into the given stores that keeps the versions of the entity types, the given number of records for each:
/// it writes a fresh version of every type it writes, and answers Stale where a question rests on a version that has
/// moved.
/// </summary>
public sealed class TypeVersioningCommit(IStores stores, int records)
    : CommitEnvelope(
        new VersionComparingCommit(
            stores,
            records,
            new VersionWritingCommit(
                stores,
                records,
                new StoreCommit(stores)
            )
        )
    )
{
    /// <summary>
    /// The given commit, answering Stale before it writes where a type one of the questions rests on stands at
    /// another version.
    /// </summary>
    private sealed class VersionComparingCommit(IStores stores, int records, ICommit inner)
        : CommitEnvelope(async staged =>
        {
            var moved = Moved(
                staged.Questions(),
                await Versions(
                    Ids(staged.Questions(), records),
                    stores
                )
            );
            return moved.Count > 0
                ? new Stale(
                    await staged.Changes(stores)
                        .StaleReads(),
                    moved
                )
                : await inner.Outcome(staged);
        })
    {
        /// <summary>The questions that do not stand at these versions.</summary>
        private static IReadOnlyCollection<ChangedAnswer> Moved(
            IEnumerable<IQuestion> questions, IReadOnlyCollection<TypeVersion> versions
        )
        {
            var moved = new List<ChangedAnswer>();
            foreach (var question in questions)
                question
                    .Standing(versions)
                    .Switch(_ => { }, moved.Add);
            return moved;
        }

        /// <summary>
        /// The versions under these ids, read by id so that a commit orders itself only against those that wrote
        /// the same types.
        /// </summary>
        private static async Task<IReadOnlyCollection<TypeVersion>> Versions(Guid[] ids, IStores stores) =>
            ids.Length == 0
                ? Array.Empty<TypeVersion>()
                : await stores
                    .Store<TypeVersion>()
                    .Matching(version => ids.Contains(version.Id))
                    .ToListAsync();

        /// <summary>The ids of every record of the types these questions rest on.</summary>
        private static Guid[] Ids(IEnumerable<IQuestion> questions, int records) =>
            questions
                .SelectMany(question => question.Types())
                .Distinct()
                .SelectMany(type => Ids(type, records))
                .ToArray();

        private static IEnumerable<Guid> Ids(Guid type, int records) =>
            Enumerable
                .Range(0, records)
                .Select(record => Id(type, record));

        private static Guid Id(Guid type, int record) =>
            new NumberedIdentity(record)
                .Of(type);
    }

    /// <summary>The given commit, writing a fresh version of every type it wrote into one of the type's records.</summary>
    private sealed class VersionWritingCommit(IStores stores, int records, ICommit inner)
        : CommitEnvelope(async staged =>
        {
            var outcome = await inner.Outcome(staged);
            await outcome.Match(
                committed =>
                    Write(
                        Fresh(committed.Changes, records),
                        stores
                    ),
                _ => Task.CompletedTask
            );
            return outcome;
        })
    {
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
        private static IReadOnlyCollection<TypeVersion> Fresh(IEnumerable<Changed> written, int records) =>
            written
                .Select(entity => entity.EntityType)
                .Distinct()
                .Select(new TypeNameIdentity().Of)
                .Select(type => Fresh(type, records))
                .ToList();

        /// <summary>A fresh version of the type with this id, in one of its records picked at random.</summary>
        private static TypeVersion Fresh(Guid type, int records) =>
            new(
                new NumberedIdentity(
                    Random.Shared.Next(records)
                )
                    .Of(type),
                type,
                Guid.NewGuid()
            );
    }
}
