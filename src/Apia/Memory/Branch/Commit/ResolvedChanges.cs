using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes of one entity type resolved to the ids they will be written under; a type with no change writes
/// nothing.
/// </summary>
public sealed class ResolvedChanges<T>(
    IStore<T> store,
    IReadOnlyCollection<T> saved,
    IReadOnlyCollection<Guid> removed)
    : IWriting
{
    public Task Write()
        => saved.Count == 0 && removed.Count == 0
            ? Task.CompletedTask
            : store.Write(saved, removed);
}
