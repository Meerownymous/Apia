namespace Apia.Kinds;

/// <summary>The own kind, compared with the kind asked on each ask: the one place that casts an own value to it.</summary>
public readonly struct ComparedOwnKind<TOwn> : IOwnKind<TOwn>
    where TOwn : notnull
{
    // A value without fields: a caller makes it as a local where it asks, so no object is kept or made for it. The
    // stores of an entity stand once for each entity in every branch and commit, and a blob recall makes its entities on
    // each read. A static property that made it in their place made an ask through nine stores a seventh slower.

    public bool IsOwn<TValue>() => typeof(TValue) == typeof(TOwn);

    public TValue Own<TValue>(TOwn own) =>
        // A caller asks after IsOwn holds, so the cast cannot fail; the runtime checks it all the same and throws on
        // another kind. A second comparison here, with its own throw, made an ask through nine stores a tenth slower.
#pragma warning disable STRICT1021
        (TValue)(object)own;
#pragma warning restore STRICT1021
}
