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
        var changes = new StagedBranchChanges(staged.Changes(stores));
        // Resolving every change first makes an unidentifiable entity throw before the first write.
        var resolved = changes.Resolution();
        var unconfirmed = await Unconfirmed(staged.Questions(), stores);
        if (unconfirmed.Count > 0)
            return new Stale(await changes.StaleReads(), unconfirmed);
        try
        {
            await resolved.Write();
            await Recorded(changes.WrittenTypes()).Write();
            return new Committed();
        }
        catch (DBConcurrencyException)
        {
            return new Stale(await changes.StaleReads());
        }
    }

    /// <summary>A fresh commit of each of these types, ready to be written beside the changes, standing on no read.</summary>
    private IWriting Recorded(IEnumerable<Type> written)
        => new ResolvedChanges<TypeCommit>(
            stores.Store<TypeCommit>(),
            written.Select(type => Recorded(named.Of(type), Random.Shared.Next(spread))).ToList(),
            Array.Empty<Guid>(),
            new Reads(new Dictionary<Guid, Guid>(), Array.Empty<Guid>()));

    /// <summary>A fresh commit of the type with this id, on the record of the type this number picks.</summary>
    private static TypeCommit Recorded(Guid type, int record)
        => new(
            new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{type:N}/{record}")).AsSpan(0, 16)),
            type,
            Guid.NewGuid());

    /// <summary>The questions whose types another commit wrote since their answers were last confirmed.</summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> Unconfirmed(
        IReadOnlyCollection<IQuestion> questions,
        IStores stores)
    {
        if (questions.Count == 0)
            return Array.Empty<ChangedAnswer>();
        var commits = await stores.Store<TypeCommit>().All().ToListAsync();
        var unconfirmed = new List<ChangedAnswer>();
        foreach (var question in questions)
            question.Standing(commits).Switch(_ => { }, unconfirmed.Add);
        return unconfirmed;
    }
}
