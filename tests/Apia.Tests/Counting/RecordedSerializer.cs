using System.Data.Common;
using Marten;
using Weasel.Core;

namespace Apia.Tests.Counting;

/// <summary>A Marten serializer recording the type of every document it reads, otherwise the given one.</summary>
public sealed class RecordedSerializer(ISerializer inner, List<Type> read) : ISerializer
{
    public EnumStorage EnumStorage => inner.EnumStorage;

    public Casing Casing => inner.Casing;

    public ValueCasting ValueCasting => inner.ValueCasting;

    public string ToJson(object? document) => inner.ToJson(document);

    public T FromJson<T>(Stream stream)
    {
        read.Add(typeof(T));
        return inner.FromJson<T>(stream);
    }

    public T FromJson<T>(DbDataReader reader, int index)
    {
        read.Add(typeof(T));
        return inner.FromJson<T>(reader, index);
    }

    public ValueTask<T> FromJsonAsync<T>(Stream stream, CancellationToken token = default)
    {
        read.Add(typeof(T));
        return inner.FromJsonAsync<T>(stream, token);
    }

    public ValueTask<T> FromJsonAsync<T>(DbDataReader reader, int index, CancellationToken token = default)
    {
        read.Add(typeof(T));
        return inner.FromJsonAsync<T>(reader, index, token);
    }

    public object FromJson(Type type, Stream stream)
    {
        read.Add(type);
        return inner.FromJson(type, stream);
    }

    public object FromJson(Type type, DbDataReader reader, int index)
    {
        read.Add(type);
        return inner.FromJson(type, reader, index);
    }

    public ValueTask<object> FromJsonAsync(Type type, Stream stream, CancellationToken token = default)
    {
        read.Add(type);
        return inner.FromJsonAsync(type, stream, token);
    }

    public ValueTask<object> FromJsonAsync(Type type, DbDataReader reader, int index, CancellationToken token = default)
    {
        read.Add(type);
        return inner.FromJsonAsync(type, reader, index, token);
    }

    public string ToCleanJson(object? document) => inner.ToCleanJson(document);

    public string ToJsonWithTypes(object document) => inner.ToJsonWithTypes(document);
}
