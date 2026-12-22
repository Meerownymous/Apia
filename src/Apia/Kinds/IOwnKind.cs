namespace Apia.Kinds;

/// <summary>The kind of an own value, which hands that value over as the kind asked where the two are the same.</summary>
public interface IOwnKind<TOwn>
    where TOwn : notnull
{
    /// <summary>Whether the kind asked is the own one.</summary>
    bool IsOwn<TValue>();

    /// <summary>The own value as the kind asked, which a caller asks for once IsOwn holds.</summary>
    TValue Own<TValue>(TOwn own);
}
