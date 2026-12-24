using System.Collections.Concurrent;
using Apia.Identity;

namespace Apia.Memory.Branch.Questions;

/// <summary>An identity of results by the values they show; a result that may hide a value gets fresh ids.</summary>
// It alone knows the ids it gave to equal values, so two answers are compared by one identity.
public sealed class ShownValuesIdentity<T> : IdentityEnvelope<T>
{
    /// <summary>An identity of results by their own equality, else by all a caller can read.</summary>
    public ShownValuesIdentity()
        : this(new ReadableValues())
    {
    }

    /// <summary>An identity of results by the values they show.</summary>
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
