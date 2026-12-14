using System.Linq.Expressions;
using Apia;
using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Blobs whose details name the given owner, who alone sees, changes and removes them; it states no condition.</summary>
public sealed class BlobOwnerScope<TDetails>(Func<TDetails, Guid> detailsAsOwnerId, Guid ownerId) : IScope<IBlob<TDetails>>
{
    public bool Includes(IBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public bool CanWrite(IBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public bool CanDelete(IBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public OneOf<Expression<Func<IBlob<TDetails>, bool>>, None> Condition() => new None();
}
