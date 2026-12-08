using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>One entity type's changes with their ids resolved, ready to write on the reads they stand on.</summary>
public sealed class ResolvedChanges<T>(
    IStore<T> store,
    IReadOnlyCollection<T> saved,
    IReadOnlyCollection<Guid> removed,
    Reads read
)
    : IWriting
{
    public Task Write() =>
        saved.Count == 0 && removed.Count == 0 && new ReadIds(read).Count == 0
            ? Task.CompletedTask
            : store.Write(saved, removed, read);
}
