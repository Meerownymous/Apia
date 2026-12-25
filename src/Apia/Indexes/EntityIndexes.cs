using System.Linq.Expressions;
using System.Reflection;
using Apia.Kinds;

namespace Apia.Indexes;

/// <summary>
/// Indexes of one entity, each a member or an anonymous object of several: <c>new EntityIndexes&lt;Follow&gt;(follow =>
/// follow.FollowedId, follow => new { follow.FollowerId, follow.FollowedId })</c>.
/// </summary>
public sealed class EntityIndexes<TEntity>(params Expression<Func<TEntity, object>>[] indexes) : IIndexes
{
    private readonly PresetKindValues<Lazy<IReadOnlyList<EntityIndex<TEntity>>>> ownIndexes = new(
        new Lazy<IReadOnlyList<EntityIndex<TEntity>>>(() =>
            indexes.Select(index =>
                new EntityIndex<TEntity>(
                    Members(index)
                )
            ).ToList()
        )
    );

    public IReadOnlyList<EntityIndex<T>> Of<T>() =>
        ownIndexes.KeptValue<Lazy<IReadOnlyList<EntityIndex<T>>>>()
            .Match(entityIndexes => entityIndexes.Value, _ => []);

    /// <summary>The members of the index, in the order it names them.</summary>
    private static IReadOnlyList<MemberInfo> Members(Expression<Func<TEntity, object>> index) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        Unboxed(index.Body) switch
        {
            MemberExpression { Expression: ParameterExpression } member => [member.Member],
            NewExpression { Members.Count: > 0 } anonymous => anonymous.Arguments.Select(argument => OwnMember(argument, index))
                .ToList(),
            _ => throw Refusal(index)
        };
#pragma warning restore STRICT1022

    /// <summary>The member of the entity that the argument reads.</summary>
    private static MemberInfo OwnMember(Expression argument, Expression<Func<TEntity, object>> index) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        argument is MemberExpression { Expression: ParameterExpression } member
            ? member.Member
            : throw Refusal(index);
#pragma warning restore STRICT1022

    /// <summary>
    /// The expression without the conversion to object, which C# adds around a member such as a number.
    /// </summary>
    private static Expression Unboxed(Expression body) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        body is UnaryExpression { NodeType: ExpressionType.Convert } conversion
            ? conversion.Operand
            : body;
#pragma warning restore STRICT1022

    /// <summary>The exception for an index that is neither a member nor an anonymous object of members.</summary>
    private static ArgumentException Refusal(Expression<Func<TEntity, object>> index) =>
        new(
            $"An index of {typeof(TEntity).Name} is given by {index}, which is neither a member of the entity itself "
            + "nor an anonymous object of such members. Name the member, or several as new { entity.First, entity.Second }.",
            nameof(indexes)
        );
}
