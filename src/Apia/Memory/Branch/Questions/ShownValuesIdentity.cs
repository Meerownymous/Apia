using System.Collections.Concurrent;
using Apia.Identity;

namespace Apia.Memory.Branch.Questions;

/// <summary>Identity that gives results with the same readable values the same id.</summary>
// A result that may hide a value gets a new id each time. Only ids of the same identity can be compared, because another
// one may give equal values different ids.
public sealed class ShownValuesIdentity<T> : IdentityEnvelope<T>
{
    /// <summary>Identity that has seen no class yet.</summary>
    public ShownValuesIdentity()
        : this(new ReadableValues())
    {
    }

    /// <summary>Identity based on the given shown values.</summary>
    public ShownValuesIdentity(IShownValues shownValues)
        : this(
            shownValues,
            new Lazy<ConcurrentDictionary<(Type, object), Guid>>()
        )
    {
    }

    private ShownValuesIdentity(IShownValues shownValues, Lazy<ConcurrentDictionary<(Type, object), Guid>> sharedIds)
        : base(
            new AsIdentity<T>(result =>
                new BytesIdentity()
                    .Of(
                        shownValues.Bytes(
                            result,
                            (given, value) =>
                                sharedIds.Value.GetOrAdd(
                                    (given, value),
                                    _ => Guid.NewGuid()
                                )
                        )
                    )
            )
        )
    {
    }
}
