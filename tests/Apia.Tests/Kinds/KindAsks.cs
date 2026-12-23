using Apia.Kinds;
using Apia.Test.Shared;

namespace Apia.Tests.Kinds;

/// <summary>
/// Asks of the given values, each for a kind of its own: a list of the kind before, from a list of TKind on.
/// </summary>
public sealed class KindAsks<TKind>(IKindValues values, int kinds)
    : EnumerableEnvelope<Func<object>>(
        Asks(values, kinds)
    )
{
    private static IEnumerable<Func<object>> Asks(IKindValues values, int kinds)
    {
        if (kinds > 0)
        {
            yield return () => values.Value(values, static _ => new List<TKind>());
            foreach (var ask in new KindAsks<List<TKind>>(values, kinds - 1))
                yield return ask;
        }
    }
}
