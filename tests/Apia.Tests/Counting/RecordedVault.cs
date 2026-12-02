using System.Linq.Expressions;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>
/// A vault that writes the conditions of every narrowed read it is asked for into the given list, one
/// entry per read. What a test counts is therefore how much of a read's narrowing reached the vault
/// beneath it, rather than how long the read took.
/// </summary>
public sealed class RecordedVault<T>(
    IVault<T> inner,
    List<IReadOnlyCollection<Expression<Func<T, bool>>>> asked)
    : IVault<T> where T : notnull
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        asked.Add(conditions);
        return inner.Matching(conditions);
    }
}
