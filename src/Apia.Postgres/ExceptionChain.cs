using System.Collections;

namespace Apia.Postgres;

/// <summary>Exception, followed by its inner exception, then the inner exception of that one, and so on.</summary>
// For an AggregateException, only the first inner exception is included.
public sealed class ExceptionChain(Exception outermost) : IEnumerable<Exception>
{
    public IEnumerator<Exception> GetEnumerator()
    {
        var current = outermost;
        yield return current;
        while (current.InnerException is { } inner)
        {
            yield return inner;
            current = inner;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
