using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Tests.Entities;

namespace Apia.Tests.Indexes;

/// <summary>
/// List with one condition, where every part that doesn't use the entity is replaced by its value.
/// </summary>
public sealed class ResolvedCondition(Expression<Func<Post, bool>> condition)
    : ReadOnlyCollectionEnvelope<Expression<Func<Post, bool>>>(() =>
        [
            new ValueResolvingCondition<Post>(condition)
                .Statement()
        ]
    );
