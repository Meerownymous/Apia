using System.Linq.Expressions;
using Apia.Blobs;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>A scanned invoice belongs to its owner, who alone sees, changes and removes it; as a blob type it states no condition.</summary>
public sealed class ScanOwnerScope(Guid ownerId) : IScope<AsBlob<Scan>>
{
    public bool Includes(AsBlob<Scan> entity) => entity.Details().OwnerId == ownerId;

    public bool CanWrite(AsBlob<Scan> entity) => entity.Details().OwnerId == ownerId;

    public bool CanDelete(AsBlob<Scan> entity) => entity.Details().OwnerId == ownerId;

    public OneOf<Expression<Func<AsBlob<Scan>, bool>>, None> Condition() => new None();
}
