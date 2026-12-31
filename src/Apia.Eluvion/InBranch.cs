using Apia.Memory.Branch;
using Eluvion.Effect;

namespace Apia.Eluvion;

/// <summary>Effect that stages an entity to be saved.</summary>
public sealed class InBranch<T>(IBranch branch) : EffectEnvelope<T>(branch.Save);
