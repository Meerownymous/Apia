using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> answering no post, noting whether its scope of posts narrows.</summary>
public sealed class ConditionNotingPostsWarp(ICollection<bool> narrowed)
    : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
        (_, _, scopes) =>
        {
            narrowed.Add(
                new ScopeNarrowing<Post>(scopes)
                    .Condition()
                    .Match(condition => true, _ => false)
            );
            return AsyncEnumerable.Empty<Post>();
        }
    );
