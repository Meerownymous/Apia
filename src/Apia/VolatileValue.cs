namespace Apia;

/// <summary>Value that can be replaced, with every thread seeing the new one right away.</summary>
public sealed class VolatileValue<T>(T first) : IReplaceableValue<T>
    where T : class
{
    private readonly T[] held = [first];

    public T Value() => Volatile.Read(ref held[0]);

    public void Replace(T other) => Volatile.Write(ref held[0], other);
}
