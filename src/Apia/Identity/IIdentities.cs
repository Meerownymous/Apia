using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identities of the stored entity types, given to a memory when it is composed and shared by every
/// backend; start from <see cref="EmptyIdentities"/> and add one per type with <c>With</c>.
/// </summary>
public interface IIdentities
{
    /// <summary>
    /// The identity given for entities of type T, or <see cref="None"/> when the composition has none for it.
    /// </summary>
    OneOf<IIdentity<T>, None> Identity<T>();
}
