using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A question whose answer has the given fingerprint and rests on the given versions of the given types; asked again,
/// it is asked beside the given stagings, and throwing counts as another answer.
/// </summary>
public sealed class AskedQuestion(
    ChangedAnswer changed,
    Func<IRecall, Task<UInt128>> fingerprint,
    UInt128 answer,
    IStagings beside,
    IReadOnlyCollection<TypeVersion> versions,
    IReadOnlyCollection<Type> types
)
    : IQuestion
{
    private readonly HashSet<Type> reopened = new();
    private IReadOnlyCollection<TypeVersion> rested = versions;

    public async Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> current) =>
        RestsOn(current)
            ? new Held(changed.Query)
            : await RepeatedAnswer(stores, current);

    public bool RestsOn(IReadOnlyCollection<TypeVersion> current)
    {
        var mine = Types();
        return VersionsOf(mine, current)
            .SetEquals(
                VersionsOf(mine, rested)
            );
    }

    public IReadOnlyCollection<Guid> Types() =>
        types
            .Union(reopened)
            .Select(new TypeNameIdentity().Of)
            .ToHashSet();

    /// <summary>The question asked again over these stores, resting on these versions where it is answered the same.</summary>
    private async Task<OneOf<Held, ChangedAnswer>> RepeatedAnswer(IStores stores, IReadOnlyCollection<TypeVersion> current)
    {
        var opened = new ConcurrentBag<Type>();
        var holds = await Holds(
            Recall(stores, opened)
        );
        if (holds)
            Rest(opened, current);
        return holds
            ? new Held(changed.Query)
            : changed;
    }

    /// <summary>Whether the question is answered the same in this recall.</summary>
    private async Task<bool> Holds(IRecall recall)
    {
        bool holds;
        try
        {
            holds = await fingerprint(recall) == answer;
        }
        catch (Exception)
        {
            holds = false;
        }
        return holds;
    }

    /// <summary>Rests the answer on these versions, and on these types as well.</summary>
    private void Rest(IEnumerable<Type> opened, IReadOnlyCollection<TypeVersion> current)
    {
        reopened.UnionWith(opened);
        rested = current;
    }

    /// <summary>What these stores hold beside the stagings, noting every type that is opened.</summary>
    private IRecall Recall(IStores stores, IProducerConsumerCollection<Type> opened) =>
        new TypeNotingRecall(
            new AsRecall(
                new AllStoredAndStagedEntities(stores, beside)
            ),
            new EmptyWarps(),
            opened
        );

    /// <summary>The versions that are of these types.</summary>
    private static HashSet<TypeVersion> VersionsOf(IReadOnlyCollection<Guid> types, IEnumerable<TypeVersion> versions) =>
        versions
            .Where(version => types.Contains(version.Type))
            .ToHashSet();
}
