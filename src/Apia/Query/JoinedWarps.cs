using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Several warps as one.</summary>
// The last one that has a warp for the query answers.
public sealed class JoinedWarps(params IWarps[] given) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
    {
        // Only its class gives a query a name.
#pragma warning disable STRICT1022
        OneOf<IAsyncEnumerable<T>, None> answer = new None(query.GetType());
#pragma warning restore STRICT1022
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Results(query, recall, scopes);
        return answer;
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
    {
        // Only its class gives a query a name.
#pragma warning disable STRICT1022
        OneOf<Task<T>, None> answer = new None(query.GetType());
#pragma warning restore STRICT1022
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Result(query, recall, scopes);
        return answer;
    }
}
