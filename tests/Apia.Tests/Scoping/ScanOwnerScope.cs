using System.Linq.Expressions;
using Apia.Blobs;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>A scanned invoice belongs to its owner, who alone sees, changes and removes it; as a blob type it states no condition.</summary>
public sealed class ScanOwnerScope : IScope<Blob<Scan>, Guid>
{
    public bool Includes(Blob<Scan> entity, Guid ownerId) => entity.Details().OwnerId == ownerId;

    public bool CanWrite(Blob<Scan> entity, Guid ownerId) => entity.Details().OwnerId == ownerId;

    public bool CanDelete(Blob<Scan> entity, Guid ownerId) => entity.Details().OwnerId == ownerId;

    public OneOf<Expression<Func<Blob<Scan>, bool>>, None> Condition(Guid ownerId) => new None();
}
