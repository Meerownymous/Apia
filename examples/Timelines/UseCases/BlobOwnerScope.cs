using System.Linq.Expressions;
using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using OneOf;

namespace Timelines.UseCases;

/// <summary>Blobs whose details name the given owner, who alone sees, changes and removes them; it states no condition.</summary>
public sealed class BlobOwnerScope<TDetails>(Func<TDetails, Guid> detailsAsOwnerId, Guid ownerId) : IScope<AsBlob<TDetails>>
{
    public bool Includes(AsBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public bool CanWrite(AsBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public bool CanDelete(AsBlob<TDetails> entity) => detailsAsOwnerId(entity.Details()) == ownerId;

    public OneOf<Expression<Func<AsBlob<TDetails>, bool>>, None> Condition() => new None();
}
