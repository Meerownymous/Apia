namespace Apia.Null;

/// <summary>Given value, or an exception if it is null.</summary>
// A third-party API can return null.
#pragma warning disable SNIP1026_NullableSignature
public sealed class NoNull<T>(T? value, Func<Exception> exception) : INonNull<T>
#pragma warning restore SNIP1026_NullableSignature
{
    public T Value() =>
        new NullFallback<T>(value, () => throw exception())
            .Value();
}
