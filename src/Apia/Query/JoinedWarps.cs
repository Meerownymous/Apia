using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Several warps as one.</summary>
// If several of them have a warp for the query, the last one answers.
public sealed class JoinedWarps(params IWarps[] given) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
    {
        OneOf<IAsyncEnumerable<T>, None> answer = new None(typeof(IAggregateQuery<T>));
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Results(query, recall, scopes);
        return answer;
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
    {
        OneOf<Task<T>, None> answer = new None(typeof(IProjectionQuery<T>));
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Result(query, recall, scopes);
        return answer;
    }
}
