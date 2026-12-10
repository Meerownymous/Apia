using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings that answer as the ones given.</summary>
public abstract class StagingsEnvelope(IStagings inner) : IStagings
{
    public IStaging<T> Staging<T>() => inner.Staging<T>();

    public IStagedChanges Changes(IStores stores) => inner.Changes(stores);

    public void Note(IQuestion question) => inner.Note(question);

    public IReadOnlyCollection<IQuestion> Questions() => inner.Questions();

    public IStagings Snapshot() => inner.Snapshot();
}
