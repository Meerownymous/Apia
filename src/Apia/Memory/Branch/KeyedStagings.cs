using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> touched = new();
    private readonly List<Func<IStores, IStagedChanges>> types = new();
    private readonly List<Action<KeyedStagings>> copies = new();
    private readonly List<IQuestion> questions = new();

    public IStaging<T> Staging<T>()
    {
        lock (touched)
            return touched.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging : FirstStaging<T>();
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            types.Select(changes => changes(stores))
                .ToList()
        );

    public void Note(IQuestion question)
    {
        lock (questions)
            questions.Add(question);
    }

    public IReadOnlyCollection<IQuestion> Questions()
    {
        lock (questions)
            return questions.ToList();
    }

    public IStagings Snapshot()
    {
        var copy = new KeyedStagings(identities);
        lock (touched)
            foreach (var copied in copies)
                copied(copy);
        return copy;
    }

    /// <summary>An empty staging of the type, kept from now on.</summary>
    private IStaging<T> FirstStaging<T>() =>
        KeptStaging(
            new KeyedStaging<T>(
                new IdVerifyingIdentity<T>(identities)
            )
        );

    /// <summary>The staging, kept from now on.</summary>
    private IStaging<T> KeptStaging<T>(IStaging<T> staging)
    {
        touched[typeof(T)] = staging;
        types.Add(stores => staging.Changes(stores.Store<T>()));
        copies.Add(copy => copy.KeptStaging(staging.Snapshot()));
        return staging;
    }
}
