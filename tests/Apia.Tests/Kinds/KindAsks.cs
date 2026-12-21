using System.Collections;
using Apia.Kinds;

namespace Apia.Tests.Kinds;

/// <summary>
/// Asks of the given values, each for a kind of its own: a list of the kind before, from a list of TKind on.
/// </summary>
public sealed class KindAsks<TKind>(IKindValues values, int kinds) : IEnumerable<Func<object>>
{
    public IEnumerator<Func<object>> GetEnumerator()
    {
        if (kinds > 0)
        {
            yield return () => values.Value(values, static _ => new List<TKind>());
            foreach (var ask in new KindAsks<List<TKind>>(values, kinds - 1))
                yield return ask;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
