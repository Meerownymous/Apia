using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Tests.Storing;

/// <summary>Condition that the member with this name has another value.</summary>
public sealed class HasOtherValue<T>(string member, object value) : ConditionEnvelope<T>(() => Statement(member, value))
{
    private static Expression<Func<T, bool>> Statement(string member, object value)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        return Expression.Lambda<Func<T, bool>>(
            Expression.NotEqual(
                Expression.Property(entity, member),
                Expression.Constant(value)
            ),
            entity
        );
    }
}
