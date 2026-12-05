using OneOf;

namespace Apia.Identity;

/// <summary>The identities of the stored entity types, composing a memory on any backend.</summary>
public interface IIdentities
{
    /// <summary>The identity given for entities of type T, or <see cref="None"/> when none was given.</summary>
    OneOf<IIdentity<T>, None> Identity<T>();
}
