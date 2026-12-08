using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A question a branch asked, named by the given changed answer should its answer differ, answered as the given
/// fingerprint, with the types it opened and the commits recorded before it was asked; asked again beside the staged
/// changes as they stood then.
/// </summary>
public sealed class AskedQuestion(
    ChangedAnswer changed,
    Func<IRecall, Task<string>> fingerprinted,
    string answer,
    IStagings frozen,
    IIdentities identities,
    IWarps warps,
    IReadOnlyCollection<TypeCommit> commits,
    IEnumerable<Type> opened
)
    : IQuestion
{
    private readonly IIdentity<Type> named = new NamedTypeId();
    private readonly HashSet<Type> types = opened.ToHashSet();
    private IReadOnlyCollection<TypeCommit> confirmed = commits;

    public async Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeCommit> commits)
    {
        if (Holds(commits))
            return new Held();
        var observed = new ConcurrentBag<Type>();
        if (await fingerprinted(Frozen(stores, observed)) != answer)
            return changed;
        types.UnionWith(observed);
        confirmed = commits;
        return new Held();
    }

    public OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeCommit> commits)
        => Holds(commits)
            ? new Held()
            : changed;

    /// <summary>Whether the answer holds at these commits, which record every type it rests on as the confirmed ones did.</summary>
    private bool Holds(IReadOnlyCollection<TypeCommit> current)
    {
        var ids = types.Select(named.Of).ToHashSet();
        return Of(current, ids).SetEquals(Of(confirmed, ids));
    }

    /// <summary>The recall the question is asked again through: these stores beside the staged changes as they stood when it was first asked.</summary>
    private IRecall Frozen(IStores stores, IProducerConsumerCollection<Type> observed)
        => new TypeObservingRecall(
            new ComposedRecall(
                new StagedVaults(stores, frozen, identities),
                warps
            ),
            warps,
            observed
        );

    /// <summary>The commits recorded for the types with these ids.</summary>
    private static HashSet<TypeCommit> Of(IEnumerable<TypeCommit> commits, IReadOnlySet<Guid> ids)
        => commits.Where(commit => ids.Contains(commit.Type)).ToHashSet();
}
