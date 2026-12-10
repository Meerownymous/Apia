using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IStagings"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StagingsEnvelope(IStagings inner) : IStagings
{
    public IStaging<T> Staging<T>() => inner.Staging<T>();

    public IStagedChanges Changes(IStores stores) => inner.Changes(stores);
}
