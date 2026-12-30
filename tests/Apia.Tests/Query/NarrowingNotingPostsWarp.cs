using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Warp of <see cref="AllPostsQuery"/> that gives no posts and notes whether its scope has a condition.
/// </summary>
public sealed class NarrowingNotingPostsWarp(ICollection<bool> narrowed)
    : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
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
