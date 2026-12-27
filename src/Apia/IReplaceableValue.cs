namespace Apia;

/// <summary>Value that another one can replace.</summary>
public interface IReplaceableValue<T>
{
    /// <summary>The value, as it is now.</summary>
    T Value();

    /// <summary>Puts another value in its place.</summary>
    void Replace(T other);
}
