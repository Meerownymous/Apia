using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>
/// The given condition, which throws where it lies outside Apia's condition language, naming the construct.
/// </summary>
public sealed class LanguageVerifyingCondition<T>(Expression<Func<T, bool>> condition)
    : ConditionEnvelope<T>(
        new LanguageHeldCondition<T>(
            condition,
            construct => throw new InvalidOperationException(
                $"A condition on {typeof(T).Name} uses {construct}, which Apia's condition language " +
                "does not hold. The language holds a member " +
                "of the entity read, a value, comparisons of those joined by &&, || and !, the " +
                "narrowing reads of a string, a containment test over a collection of values, and Any " +
                "over a member array asking such a test of an item's Guid or string. " +
                "Narrow by what the language holds and work the rest out over what the read returns, " +
                $"allow unwarped filtering with new EntityBlueprint<{typeof(T).Name}>(…)" +
                ".AllowingUnwarpedFiltering(), or give the query a warp."
            )
        )
    );
