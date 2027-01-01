using Apia.Memory.Branch;
using Eluvion.Effect;

namespace Apia.Eluvion;

/// <summary>Effect that stages entities to be deleted.</summary>
public sealed class DeletionsInBranch<T>(IBranch branch) : EffectEnvelope<T[]>(async entities =>
    {
        foreach (var id in entities.Select(branch.Id))
            await branch.Delete<T>(id);
    }
);
