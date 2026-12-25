using System.Data.Common;
using Marten;
using Weasel.Core;

namespace Apia.Tests.Counting;

/// <summary>The given serializer, which notes the kind of every document that it reads.</summary>
public sealed class ReadNotingSerializer(ISerializer inner, List<Type> readEntities) : ISerializer
{
    public EnumStorage EnumStorage => inner.EnumStorage;

    public Casing Casing => inner.Casing;

    public ValueCasting ValueCasting => inner.ValueCasting;

    public string ToJson(object? document) => inner.ToJson(document);

    public T FromJson<T>(Stream stream)
    {
        readEntities.Add(typeof(T));
        return inner.FromJson<T>(stream);
    }

    public T FromJson<T>(DbDataReader reader, int index)
    {
        readEntities.Add(typeof(T));
        return inner.FromJson<T>(reader, index);
    }

    public ValueTask<T> FromJsonAsync<T>(Stream stream, CancellationToken token = default)
    {
        readEntities.Add(typeof(T));
        return inner.FromJsonAsync<T>(stream, token);
    }

    public ValueTask<T> FromJsonAsync<T>(DbDataReader reader, int index, CancellationToken token = default)
    {
        readEntities.Add(typeof(T));
        return inner.FromJsonAsync<T>(reader, index, token);
    }

    public object FromJson(Type entity, Stream stream)
    {
        readEntities.Add(entity);
        return inner.FromJson(entity, stream);
    }

    public object FromJson(Type entity, DbDataReader reader, int index)
    {
        readEntities.Add(entity);
        return inner.FromJson(entity, reader, index);
    }

    public ValueTask<object> FromJsonAsync(Type entity, Stream stream, CancellationToken token = default)
    {
        readEntities.Add(entity);
        return inner.FromJsonAsync(entity, stream, token);
    }

    public ValueTask<object> FromJsonAsync(Type entity, DbDataReader reader, int index, CancellationToken token = default)
    {
        readEntities.Add(entity);
        return inner.FromJsonAsync(entity, reader, index, token);
    }

    public string ToCleanJson(object? document) => inner.ToCleanJson(document);

    public string ToJsonWithTypes(object document) => inner.ToJsonWithTypes(document);
}
