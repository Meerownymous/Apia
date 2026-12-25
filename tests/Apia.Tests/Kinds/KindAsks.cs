using Apia.Kinds;
using Apia.Test.Shared;

namespace Apia.Tests.Kinds;

/// <summary>Functions that each ask the given values for another kind.</summary>
// The kinds are a list of TKind, then a list of such lists, and so on.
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
