using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identities of the stored entity types, given to a memory when it is composed and shared by every
/// backend; start from <see cref="EmptyIdentities"/> and add one per type with <c>With</c>, or list one
/// <see cref="IdentityFor{TEntity}"/> per type.
/// </summary>
public interface IIdentities
{
    /// <summary>
    /// The identity given for entities of type T, or <see cref="None"/> when the composition has none for it.
    /// </summary>
    OneOf<IIdentity<T>, None> Identity<T>();

    /// <summary>
    /// Notes the id member of every type whose identity was given as a member. A hand-written
    /// <see cref="IIdentity{T}"/> names none: Ram and File read ids through it all the same, while a Postgres memory
    /// composed from a connection string refuses a commit saving such a type with InvalidOperationException, and reads
    /// and removals of it fall to Marten's own convention, which throws InvalidDocumentException where it finds no
    /// <c>Id</c>.
    /// </summary>
    void NoteIdMembers(IIdMembers members);
}
