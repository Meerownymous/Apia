using Apia.Memory.Entities;
using Apia.Memory;
using OneOf;

namespace Apia.Query;

/// <summary>Answers as the given <see cref="IWarps"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class WarpsEnvelope : IWarps
{
    private readonly IWarps inner;

    /// <summary>Answers as the one given.</summary>
    public WarpsEnvelope(IWarps inner) => this.inner = inner;

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) => inner.Results<T>(query, recall, condition);

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) => inner.Result<T>(query, recall);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) => inner.ReadTypes<T>(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) => inner.ReadTypes<T>(query);
}
