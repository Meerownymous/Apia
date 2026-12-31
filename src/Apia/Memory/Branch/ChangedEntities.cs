using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Changes that can be read like entities.</summary>
public sealed class ChangedEntities(Func<IReadOnlyCollection<Changed>> changes)
    : EntitiesEnvelope<Changed>(
        id =>
            Task.FromResult(
                changes()
                    .Where(change => change.Id == id)
                    .Select(OneOf<Changed, NotFound>.FromT0)
                    .FirstOrDefault(new NotFound(id))
            ),
        () =>
            changes()
                .ToAsyncEnumerable(),
        conditions =>
            changes()
                .Where(change => conditions.All(condition => condition.Compile()(change)))
                .ToAsyncEnumerable()
    );
