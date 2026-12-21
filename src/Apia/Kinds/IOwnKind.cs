namespace Apia.Kinds;

/// <summary>A kind of its own, which hands its own value over as the kind asked where the two are the same.</summary>
public interface IOwnKind<TOwn>
    where TOwn : notnull
{
    /// <summary>Whether the kind asked is the own one.</summary>
    bool IsOwn<TValue>();

    /// <summary>The own value as the kind asked, which has to be the own one or throws.</summary>
    TValue Own<TValue>(TOwn own);
}
