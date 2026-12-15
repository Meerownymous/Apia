using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="AllPostsQuery"/> answering no post, noting the condition of its scope of posts.
/// </summary>
public sealed class StatementNotingAllPostsWarp(ICollection<Expression<Func<Post, bool>>> statements)
    : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
        (_, _, scopes) =>
        {
            statements.Add(
                new IsInScope<Post>(scopes)
                    .Statement()
            );
            return AsyncEnumerable.Empty<Post>();
        }
    );
