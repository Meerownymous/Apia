using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="AllPostsQuery"/> that gives no posts and notes the condition of its scope.</summary>
public sealed class StatementNotingPostsWarp(ICollection<Expression<Func<Post, bool>>> statements)
    : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
        (_, _, scopes) =>
        {
            statements.Add(
                new IsInScope<Post>(scopes)
                    .Statement()
            );
            return AsyncEnumerable.Empty<Post>();
        }
    );
