using Apia.Memory.Branch;

namespace Apia.Memory.Entities;

/// <summary>The entities that the given branch reads.</summary>
public sealed class BranchEntities<T>(IBranch branch)
    : EntitiesEnvelope<T>(
        id =>
            branch.Recall()
                .Entities<T>()
                .Entity(id),
        () =>
            branch.Recall()
                .Entities<T>()
                .All(),
        conditions =>
            branch.Recall()
                .Entities<T>()
                .Matching(conditions)
    );
