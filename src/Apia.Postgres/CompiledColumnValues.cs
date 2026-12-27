using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Null;
using JasperFx.Core.Reflection;
using Marten.Linq.Members;

namespace Apia.Postgres;

/// <summary>Column values that are read faster after the first time.</summary>
public sealed class CompiledColumnValues(Lazy<ConcurrentDictionary<DuplicatedField, Action<object, Array, int>>> valueWritings) : IColumnValues
{
    /// <summary>Column values with no column known yet.</summary>
    public CompiledColumnValues()
        : this(new Lazy<ConcurrentDictionary<DuplicatedField, Action<object, Array, int>>>(() => new()))
    {
    }

    public Array Values(DuplicatedField column, object[] entities)
    {
        var valueWriting = valueWritings.Value.GetOrAdd(column, ValueWriting);
        var values = Array.CreateInstance(
            WithNullable(column.MemberType),
            entities.Length
        );
        foreach (var (index, entity) in entities.Index())
            valueWriting(entity, values, index);
        return values;
    }

    /// <summary>Function that puts the value of an entity into the array of its column.</summary>
    private static Action<object, Array, int> ValueWriting(DuplicatedField column)
    {
        var entity = Expression.Parameter(typeof(object), "entity");
        var values = Expression.Parameter(typeof(Array), "values");
        var index = Expression.Parameter(typeof(int), "index");
        return Expression.Lambda<Action<object, Array, int>>(
            Expression.Assign(
                Expression.ArrayAccess(
                    Expression.Convert(
                        values,
                        WithNullable(column.MemberType)
                            .MakeArrayType()
                    ),
                    index
                ),
                column.Members.Aggregate<MemberInfo, Expression>(
                    entity,
                    (holder, member) => MemberValue(holder, member, column.Members.Length == 1)
                )
            ),
            entity,
            values,
            index
        ).Compile();
    }

    /// <summary>Value of the member, or Marten's value for a missing one.</summary>
    // Marten writes the default of the member itself, and nothing for a member of a member.
    private static Expression MemberValue(Expression holder, MemberInfo member, bool isOnlyMember)
    {
        // .NET gives null for a member outside of any class.
        var declaringClass = new NoNull<Type>(
            member.DeclaringType,
            () => new InvalidOperationException($"{member.Name} belongs to no class.")
        ).Value();
        // The holder may come from a getter, which is called once this way.
        var held = Expression.Variable(holder.Type, "held");
        var value = Expression.MakeMemberAccess(
            Expression.Convert(held, declaringClass),
            member
        );
        return Expression.Block(
            [held],
            Expression.Assign(held, holder),
            Expression.Condition(
                Expression.TypeIs(held, declaringClass),
                Expression.Convert(
                    value,
                    WithNullable(value.Type)
                ),
                Expression.Convert(
                    Expression.Default(
                        isOnlyMember ? value.Type : WithNullable(value.Type)
                    ),
                    WithNullable(value.Type)
                )
            )
        );
    }

    /// <summary>The given kind, or its Nullable for a value such as <c>int</c>.</summary>
    private static Type WithNullable(Type given) =>
        given.IsValueType && !given.IsNullable()
            ? typeof(Nullable<>).MakeGenericType(given)
            : given;
}
