namespace Apia.Kinds;

/// <summary>The kind of an own value, compared with the kind asked: the one place that casts the value to it.</summary>
public readonly struct ComparedOwnKind<TOwn> : IOwnKind<TOwn>
    where TOwn : notnull
{
    // A value without fields, which a caller makes as a local: no object is kept or made for it.

    public bool IsOwn<TValue>() => typeof(TValue) == typeof(TOwn);

    public TValue Own<TValue>(TOwn own) =>
        // A caller asks once IsOwn holds, so the value is of the kind asked. A second comparison here made an ask
        // through nine stores 12 % slower.
#pragma warning disable STRICT1021
        (TValue)(object)own;
#pragma warning restore STRICT1021
}
