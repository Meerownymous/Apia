using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A question whose answer has the given fingerprint and rests on the given versions of the types it opened; asked
/// again, it is asked beside the given stagings.
/// </summary>
public sealed class AskedQuestion(
    ChangedAnswer changed,
    Func<IRecall, Task<string>> fingerprint,
    string answer,
    IStagings beside,
    IReadOnlyCollection<TypeVersion> versions,
    IReadOnlyCollection<Type> opened
)
    : IQuestion
{
    private readonly IIdentity<Type> identity = new TypeNameIdentity();
    private readonly HashSet<Type> reopened = new();
    private IReadOnlyCollection<TypeVersion> rested = versions;

    public async Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> versions) =>
        Stands(versions)
            ? new Held(changed.Query)
            : await Repeated(stores, versions);

    public OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeVersion> versions) =>
        Stands(versions)
            ? new Held(changed.Query)
            : changed;

    public IReadOnlyCollection<Guid> Types() =>
        opened
            .Concat(reopened)
            .Select(identity.Of)
            .ToHashSet();

    /// <summary>The question asked again over these stores, which rests on these versions where it is answered the same.</summary>
    private async Task<OneOf<Held, ChangedAnswer>> Repeated(IStores stores, IReadOnlyCollection<TypeVersion> versions)
    {
        var observed = new ConcurrentBag<Type>();
        var same = await fingerprint(
            Recall(stores, observed)
        ) == answer;
        if (same)
            Rest(observed, versions);
        return same
            ? new Held(changed.Query)
            : changed;
    }

    /// <summary>Rests the answer on these versions, and on these types as well.</summary>
    private void Rest(IEnumerable<Type> observed, IReadOnlyCollection<TypeVersion> versions)
    {
        reopened.UnionWith(observed);
        rested = versions;
    }

    /// <summary>Whether every type the answer rests on stands at these versions as it did.</summary>
    private bool Stands(IReadOnlyCollection<TypeVersion> current)
    {
        var types = Types();
        return Of(current, types)
            .SetEquals(
                Of(rested, types)
            );
    }

    /// <summary>What these stores hold beside the stagings, noting every type that is opened.</summary>
    private IRecall Recall(IStores stores, IProducerConsumerCollection<Type> observed) =>
        new TypeNotingRecall(
            new AsRecall(
                new AllStoredAndStagedEntities(stores, beside)
            ),
            new EmptyWarps(),
            observed
        );

    /// <summary>The versions of the types with these ids.</summary>
    private static HashSet<TypeVersion> Of(IEnumerable<TypeVersion> versions, IReadOnlyCollection<Guid> types) =>
        versions
            .Where(version => types.Contains(version.Type))
            .ToHashSet();
}
