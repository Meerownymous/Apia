using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Staged entries that answer as the ones given.</summary>
public abstract class StagedEntriesEnvelope<T> : IStagedEntries<T>
{
    private readonly IStagedEntries<T> inner;

    /// <summary>The staged entries that answer as the ones given.</summary>
    public StagedEntriesEnvelope(IStagedEntries<T> inner) => this.inner = inner;

    public void Save(T entity) => inner.Save(entity);

    public void Remove(Guid id) => inner.Remove(id);

    public void Note(Guid id, OneOf<Guid, None> version) => inner.Note(id, version);

    public StagedWrites<T> Writes() => inner.Writes();

    public Reads Reads() => inner.Reads();
}
