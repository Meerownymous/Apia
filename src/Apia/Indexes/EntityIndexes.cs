using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Entities;
using Apia.Sources;

namespace Apia.Indexes;

/// <summary>
/// Indexes of one entity, each with one or more members: <c>new EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId,
/// follow => new { follow.FollowerId, follow.FollowedId })</c>.
/// </summary>
public sealed class EntityIndexes<TEntity>(params Expression<Func<TEntity, object>>[] indexes) : IIndexes
{
    private readonly PresetObjectSource<Lazy<IReadOnlyList<EntityIndex<TEntity>>>> ownIndexes = new(
        new Lazy<IReadOnlyList<EntityIndex<TEntity>>>(() =>
            indexes.Select(index =>
                new EntityIndex<TEntity>(
                    MembersOrThrow(index)
                )
            ).ToList()
        )
    );

    public IReadOnlyList<EntityIndex<T>> Of<T>() =>
        ownIndexes.Object<Lazy<IReadOnlyList<EntityIndex<T>>>>()
            .Match(entityIndexes => entityIndexes.Value, _ => []);

    private static IReadOnlyList<MemberInfo> MembersOrThrow(Expression<Func<TEntity, object>> index)
    {
        var members = new EntityMembers(index.Body)
            .ToList();
        return members.Count > 0 ? members : throw InvalidIndexException(index);
    }

    private static ArgumentException InvalidIndexException(Expression<Func<TEntity, object>> index) =>
        new(
            $"An index of {typeof(TEntity).Name} is given by {index}, which is neither a member of the entity itself "
            + "nor an anonymous object of such members. Name the member, or several as new { entity.First, entity.Second }.",
            nameof(indexes)
        );
}
