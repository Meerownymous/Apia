using System.Linq.Expressions;
using Apia.Memory.Blueprint;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;

namespace Apia.Tests.Indexes;

/// <summary>The one condition with every piece free of the entity replaced by its value, as a memory reads it.</summary>
public sealed class ResolvedCondition(Expression<Func<Post, bool>> condition)
    : ReadOnlyCollectionEnvelope<Expression<Func<Post, bool>>>(() =>
    {
        var askedConditions = new List<IReadOnlyCollection<Expression<Func<Post, bool>>>>();
        new ConditionResolvingEntities<Post>(
            new ConditionNotingEntities<Post>(
                new RamMemory(
                    new EntityBlueprint<Post>(post => post.PostId)
                        .AllowingUnwarpedFiltering()
                ).Entities<Post>(),
                askedConditions
            )
        ).Matching(condition);
        return askedConditions.Single();
    });
