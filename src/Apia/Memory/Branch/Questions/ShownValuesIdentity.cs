using System.Collections.Concurrent;
using Apia.Identity;

namespace Apia.Memory.Branch.Questions;

/// <summary>Identity that gives results with the same readable values one id.</summary>
// A result that may hide a value gets a new id each time.
// Only ids of the same identity can be compared, for another one may give equal values other ids.
public sealed class ShownValuesIdentity<T> : IdentityEnvelope<T>
{
    /// <summary>Identity that has seen no class yet.</summary>
    public ShownValuesIdentity()
        : this(new ReadableValues())
    {
    }

    /// <summary>Identity by the given shown values.</summary>
    public ShownValuesIdentity(IShownValues shownValues)
        : this(
            shownValues,
            new Lazy<ConcurrentDictionary<(Type, object), Guid>>()
        )
    {
    }

    // Each class has ids of its own, for a base class may call its heirs equal that differ by their own equality.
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
