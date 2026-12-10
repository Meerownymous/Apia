using System.Data.Common;
using Marten;
using Weasel.Core;

namespace Apia.Tests.Counting;

/// <summary>The given serializer, noting every document it reads.</summary>
public sealed class ReadNotingSerializer(ISerializer inner, List<Type> read) : ISerializer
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

    public object FromJson(Type asked, Stream stream)
    {
        read.Add(asked);
        return inner.FromJson(asked, stream);
    }

    public object FromJson(Type asked, DbDataReader reader, int index)
    {
        read.Add(asked);
        return inner.FromJson(asked, reader, index);
    }

    public ValueTask<object> FromJsonAsync(Type asked, Stream stream, CancellationToken token = default)
    {
        read.Add(asked);
        return inner.FromJsonAsync(asked, stream, token);
    }

    public ValueTask<object> FromJsonAsync(Type asked, DbDataReader reader, int index, CancellationToken token = default)
    {
        read.Add(asked);
        return inner.FromJsonAsync(asked, reader, index, token);
    }

    public string ToCleanJson(object? document) => inner.ToCleanJson(document);

    public string ToJsonWithTypes(object document) => inner.ToJsonWithTypes(document);
}
