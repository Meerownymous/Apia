namespace Apia.Kinds;

/// <summary>The own kind, compared with the kind asked on each ask: the one place that casts an own value to it.</summary>
public readonly struct ComparedOwnKind<TOwn> : IOwnKind<TOwn>
    where TOwn : notnull
{
    // A value without fields: a caller makes it where it asks, so no object is kept or made for it. The stores of an
    // entity stand once for each entity in every branch and commit, and a blob recall makes its entities on each read.
    public bool IsOwn<TValue>() => typeof(TValue) == typeof(TOwn);

    public TValue Own<TValue>(TOwn own) =>
        IsOwn<TValue>()
            // The kind asked is the own one, so the cast cannot fail.
#pragma warning disable STRICT1021
            ? (TValue)(object)own
#pragma warning restore STRICT1021
            : throw new InvalidOperationException(
                $"{typeof(TValue).Name} is not the own kind {typeof(TOwn).Name}; only an ask that IsOwn answers with " +
                "true hands the own value over."
            );
}
