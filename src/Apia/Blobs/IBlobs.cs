using System.Linq.Expressions;
using OneOf;

namespace Apia.Blobs;

/// <summary>The blob types a memory was composed with, one per details type.</summary>
public interface IBlobs
{
    /// <summary>How the memory keeps entities of type T where T is one of these blob types, or <see cref="None"/> for any other type.</summary>
    OneOf<IBlobType<T>, None> Type<T>();

    /// <summary>
    /// The id of an entity of type T where T is one of these blob types or its stored form, stated as an expression
    /// over the entity, or <see cref="None"/> for any other type.
    /// </summary>
    OneOf<Expression<Func<T, Guid>>, None> Identity<T>();
}
