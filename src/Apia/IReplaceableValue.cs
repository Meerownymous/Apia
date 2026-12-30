namespace Apia;

/// <summary>Value that can be replaced by another one.</summary>
public interface IReplaceableValue<T>
{
    /// <summary>Current value.</summary>
    T Value();

    /// <summary>Replaces the value with another one.</summary>
    void Replace(T other);
}
