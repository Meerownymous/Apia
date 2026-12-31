using Apia.Memory.Branch;
using Eluvion.Effect;

namespace Apia.Eluvion;

/// <summary>Effect that stages entities to be deleted.</summary>
public sealed class DeletionsInBranch<T>(IBranch branch) : EffectEnvelope<T[]>(async entities =>
    {
        foreach (var entity in entities)
            await branch.Delete<T>(
                branch.Id(entity)
            );
    }
);
