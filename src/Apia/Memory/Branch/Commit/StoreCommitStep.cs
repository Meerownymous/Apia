using System.Data;
using System.Security.Cryptography;
using System.Text;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step over the given stores, whose writing stands on the branch's reads: a store that refuses it
/// makes the outcome Stale, naming every read that moved, and a question whose types another commit wrote makes
/// it Stale before anything is written. It records a commit of every type it writes on one of the given number of
/// records per type. Backends decorate it with their turn and publish the writing of a Committed outcome only.
/// </summary>
public sealed class StoreCommitStep(IStores stores, int spread) : ICommitStep
{
    private readonly IIdentity<Type> named = new NamedTypeId();

    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changes = new StagedBranchChanges(
            staged.Changes(stores)
        );
        // Resolving every change first makes an unidentifiable entity throw before the first write.
        var resolved = changes.Resolution();
        var unconfirmed = await Unconfirmed(
            staged.Questions()
        );
        return unconfirmed.Count > 0
            ? new Stale(await changes.StaleReads(), unconfirmed)
            : await Written(changes, resolved);
    }

    /// <summary>Committed once the changes and their type commits are written, Stale where a store refuses the writing.</summary>
    private async Task<OneOf<Committed, Stale>> Written(IStagedChanges changes, IWriting resolved)
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            await resolved.Write();
            await Recorded(changes.Writes())
                .Write();
            outcome = new Committed(changes.Writes());
        }
        catch (DBConcurrencyException)
        {
            outcome = new Stale(await changes.StaleReads());
        }
        return outcome;
    }

    /// <summary>A fresh commit of each type these entities belong to, ready to be written beside the changes, standing on no read.</summary>
    private IWriting Recorded(IEnumerable<Changed> written) =>
        new ResolvedChanges<TypeCommit>(
            stores.Store<TypeCommit>(),
            written
                .Select(entity => entity.EntityType)
                .Distinct()
                .Select(Recorded)
                .ToList(),
            Array.Empty<Guid>(),
            new Reads(
                new Dictionary<Guid, Guid>(),
                Array.Empty<Guid>()
            )
        );

    /// <summary>A fresh commit of this type, on one of its records picked at random.</summary>
    private TypeCommit Recorded(Type type) =>
        Recorded(
            named.Of(type),
            Random.Shared.Next(spread)
        );

    /// <summary>A fresh commit of the type with this id, on the record of the type this number picks.</summary>
    private static TypeCommit Recorded(Guid type, int record) =>
        new(
            Record(type, record),
            type,
            Guid.NewGuid()
        );

    /// <summary>The id of the record of the type with this id that this number picks.</summary>
    private static Guid Record(Guid type, int record) =>
        new(
            SHA256
                .HashData(
                    Encoding.UTF8.GetBytes($"{type:N}/{record}")
                )
                .AsSpan(0, 16)
        );

    /// <summary>The ids of every record the commits of the questions' types are spread across.</summary>
    private Guid[] Records(IEnumerable<IQuestion> questions) =>
        questions
            .SelectMany(question => question.Types())
            .Distinct()
            .SelectMany(type =>
                Enumerable
                    .Range(0, spread)
                    .Select(record => Record(type, record))
            )
            .ToArray();

    /// <summary>
    /// The questions whose types another commit wrote since their answers were last confirmed, read from the records
    /// of their types alone, so that a commit orders itself only against the commits that wrote those types.
    /// </summary>
    private async Task<IReadOnlyCollection<ChangedAnswer>> Unconfirmed(IReadOnlyCollection<IQuestion> questions)
    {
        var unconfirmed = new List<ChangedAnswer>();
        var records = Records(questions);
        var commits = records.Length == 0
            ? new List<TypeCommit>()
            : await stores
                .Store<TypeCommit>()
                .Matching(commit => records.Contains(commit.Id))
                .ToListAsync();
        foreach (var question in questions)
            question
                .Standing(commits)
                .Switch(_ => { }, unconfirmed.Add);
        return unconfirmed;
    }
}
