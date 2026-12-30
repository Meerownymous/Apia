using Apia.Sources;
using Apia.Test.Shared;

namespace Apia.Tests.Sources;

/// <summary>Functions that each ask the given source for a different class.</summary>
// The types are a list of TFirst, then a list of those lists, and so on.
public sealed class ObjectAsks<TFirst>(IObjectSource source, int count)
    : EnumerableEnvelope<Func<object>>(
        Asks(source, count)
    )
{
    private static IEnumerable<Func<object>> Asks(IObjectSource source, int count)
    {
        if (count > 0)
        {
            yield return () => source.Object(source, static _ => new List<TFirst>());
            foreach (var ask in new ObjectAsks<List<TFirst>>(source, count - 1))
                yield return ask;
        }
    }
}
