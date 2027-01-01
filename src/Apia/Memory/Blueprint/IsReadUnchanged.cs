using System.Linq.Expressions;

namespace Apia.Memory.Blueprint;

/// <summary>Whether the features of a blueprint change neither the condition nor the entities it finds.</summary>
public sealed class IsReadUnchanged<T>(IBlueprint blueprint, Expression<Func<T, bool>> condition)
    : FactEnvelope(() =>
        new ImprintedConditions<T>(blueprint, [condition])
            .Any(passed => passed.SequenceEqual([condition]))
    );
