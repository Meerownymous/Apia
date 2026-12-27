using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Entities;
using Apia.Sources;

namespace Apia.Indexes;

/// <summary>
/// Indexes of one entity, each a member or several: <c>new EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId,
/// follow => new { follow.FollowerId, follow.FollowedId })</c>.
/// </summary>
public sealed class EntityIndexes<TEntity>(params Expression<Func<TEntity, object>>[] indexes) : IIndexes
{
    private readonly PresetObjectSource<Lazy<IReadOnlyList<EntityIndex<TEntity>>>> ownIndexes = new(
        new Lazy<IReadOnlyList<EntityIndex<TEntity>>>(() =>
            indexes.Select(index =>
                new EntityIndex<TEntity>(
                    Members(index)
                )
            ).ToList()
        )
    );

    public IReadOnlyList<EntityIndex<T>> Of<T>() =>
        ownIndexes.Object<Lazy<IReadOnlyList<EntityIndex<T>>>>()
            .Match(entityIndexes => entityIndexes.Value, _ => []);

    /// <summary>Members of the index, in the order it names them.</summary>
    private static IReadOnlyList<MemberInfo> Members(Expression<Func<TEntity, object>> index)
    {
        var members = new EntityMembers(index.Body)
            .ToList();
        return members.Count > 0 ? members : throw Refusal(index);
    }

    /// <summary>Exception for an index that is neither a member nor an anonymous object of members.</summary>
    private static ArgumentException Refusal(Expression<Func<TEntity, object>> index) =>
        new(
            $"An index of {typeof(TEntity).Name} is given by {index}, which is neither a member of the entity itself "
            + "nor an anonymous object of such members. Name the member, or several as new { entity.First, entity.Second }.",
            nameof(indexes)
        );
}
