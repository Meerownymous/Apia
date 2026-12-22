namespace Apia.Kinds;

/// <summary>The kind of an own value, which holds a kind asked as its own where the two are exactly the same.</summary>
public readonly struct ComparedOwnKind<TOwn> : IOwnKind<TOwn>
    where TOwn : notnull
{
    // A value without fields, which a caller makes as a local: no object is kept or made for it.

    public bool IsOwn<TValue>() => typeof(TValue) == typeof(TOwn);

    public TValue Own<TValue>(TOwn own) =>
        // The one place that casts an own value: a caller asks once IsOwn holds, so the value is of the kind asked. A
        // second comparison here made an ask through nine stores 12 % slower.
#pragma warning disable STRICT1021
        (TValue)(object)own;
#pragma warning restore STRICT1021
}
