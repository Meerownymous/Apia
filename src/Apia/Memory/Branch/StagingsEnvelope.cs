using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IStagings"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StagingsEnvelope : IStagings
{
    private readonly IStagings inner;

    /// <summary>Answers as the one given.</summary>
    public StagingsEnvelope(IStagings inner) => this.inner = inner;

    public IStagedEntries<T> Entries<T>() => inner.Entries<T>();

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores) => inner.Changes(stores);

    public IReadOnlyCollection<IQuestion> Questions() => inner.Questions();

    public void Remember(IQuestion question) => inner.Remember(question);

    public IStagings Snapshot() => inner.Snapshot();
}
