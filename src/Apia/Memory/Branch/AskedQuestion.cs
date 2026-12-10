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
    Func<IRecall, Task<string>> fingerprint,
    string answer,
    IStagings frozen,
    IIdentities identities,
    IWarps warps,
    IReadOnlyCollection<TypeCommit> commits,
    IReadOnlyCollection<Type> opened
)
    : IQuestion
{
    private readonly IIdentity<Type> named = new NamedTypeId();
    private readonly HashSet<Type> reopened = new();
    private IReadOnlyCollection<TypeCommit> confirmed = commits;

    public async Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeCommit> commits) =>
        Holds(commits)
            ? new Held(changed.Query)
            : await Asked(stores, commits);

    public OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeCommit> commits) =>
        Holds(commits)
            ? new Held(changed.Query)
            : changed;

    public IReadOnlyCollection<Guid> Types() =>
        opened
            .Concat(reopened)
            .Select(named.Of)
            .ToHashSet();

    /// <summary>The answer asked again over these stores, which confirms it at these commits where it answers the same.</summary>
    private async Task<OneOf<Held, ChangedAnswer>> Asked(IStores stores, IReadOnlyCollection<TypeCommit> commits)
    {
        var observed = new ConcurrentBag<Type>();
        var same = await fingerprint(
            Frozen(stores, observed)
        ) == answer;
        if (same)
            Confirm(observed, commits);
        return same
            ? new Held(changed.Query)
            : changed;
    }

    /// <summary>Confirms the answer at these commits, resting on these types as well.</summary>
    private void Confirm(IEnumerable<Type> observed, IReadOnlyCollection<TypeCommit> commits)
    {
        reopened.UnionWith(observed);
        confirmed = commits;
    }

    /// <summary>Whether the answer holds at these commits, which record every type it rests on as the confirmed ones did.</summary>
    private bool Holds(IReadOnlyCollection<TypeCommit> current)
    {
        var ids = Types();
        return Of(current, ids)
            .SetEquals(
                Of(confirmed, ids)
            );
    }

    /// <summary>The recall the question is asked again through: these stores beside the staged changes as they stood when it was first asked.</summary>
    private IRecall Frozen(IStores stores, IProducerConsumerCollection<Type> observed) =>
        new TypeObservingRecall(
            new AsRecall(
                new StagedVaults(stores, frozen, identities),
                warps
            ),
            warps,
            observed
        );

    /// <summary>The commits recorded for the types with these ids.</summary>
    private static HashSet<TypeCommit> Of(IEnumerable<TypeCommit> commits, IReadOnlyCollection<Guid> ids) =>
        commits
            .Where(commit => ids.Contains(commit.Type))
            .ToHashSet();
}
