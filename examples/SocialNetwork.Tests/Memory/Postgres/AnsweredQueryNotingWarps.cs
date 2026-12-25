using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using OneOf;

namespace SocialNetwork.Tests.Memory.Postgres;

/// <summary>The given warps, which note the name of each query that they answer.</summary>
public sealed class AnsweredQueryNotingWarps(IWarps inner, ICollection<string> answeredQueryNames) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Results(query, recall, scopes)
            .Match(
                results =>
                {
                    // Only its class gives a query a name.
#pragma warning disable STRICT1022
                    answeredQueryNames.Add(query.GetType().Name);
#pragma warning restore STRICT1022
                    return OneOf<IAsyncEnumerable<T>, None>.FromT0(results);
                },
                none => none
            );

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Result(query, recall, scopes)
            .Match(
                result =>
                {
                    // Only its class gives a query a name.
#pragma warning disable STRICT1022
                    answeredQueryNames.Add(query.GetType().Name);
#pragma warning restore STRICT1022
                    return OneOf<Task<T>, None>.FromT0(result);
                },
                none => none
            );
}
