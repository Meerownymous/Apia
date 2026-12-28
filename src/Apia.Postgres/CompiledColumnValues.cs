using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Apia.Null;
using JasperFx.Core.Reflection;
using Marten.Linq.Members;

namespace Apia.Postgres;

/// <summary>Column values that are read faster after many entities.</summary>
public sealed class CompiledColumnValues(Lazy<ConcurrentDictionary<DuplicatedField, Action<object, Array, int>>> valueWritings) : IColumnValues
{
    // On .NET 10, compiling a column takes about 450 µs, and one interpreted value takes 0.4 µs. After this many values,
    // a save waits for the compiled function.
    private const int VALUES_BEFORE_COMPILING = 1024;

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

    private static Action<object, Array, int> ValueWriting(DuplicatedField column)
    {
        var written = ValueWrittenToArray(column);
        return InterpretedUntilFrequent(
            written.Compile(true),
            new Lazy<Action<object, Array, int>>(() => written.Compile()),
            new StrongBox<int>(0)
        );
    }

    private static Action<object, Array, int> InterpretedUntilFrequent(
        Action<object, Array, int> interpreted,
        Lazy<Action<object, Array, int>> compiled,
        StrongBox<int> count
    ) =>
        (entity, values, index) =>
            (
                compiled.IsValueCreated || Interlocked.Increment(ref count.Value) == VALUES_BEFORE_COMPILING
                    ? compiled.Value
                    : interpreted
            )(entity, values, index);

    private static Expression<Action<object, Array, int>> ValueWrittenToArray(DuplicatedField column)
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
                    (holder, member) => MemberOrMissingValue(holder, member, column.Members.Length == 1)
                )
            ),
            entity,
            values,
            index
        );
    }

    private static Expression MemberOrMissingValue(Expression holder, MemberInfo member, bool isOnlyMember)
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
                // Marten writes the default of the member itself, and nothing for a member of a member.
                Expression.Convert(
                    Expression.Default(
                        isOnlyMember ? value.Type : WithNullable(value.Type)
                    ),
                    WithNullable(value.Type)
                )
            )
        );
    }

    private static Type WithNullable(Type given) =>
        given.IsValueType && !given.IsNullable()
            ? typeof(Nullable<>).MakeGenericType(given)
            : given;
}
