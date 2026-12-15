using System.Linq.Expressions;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The rule over blobs that the given scope of their details states: a blob is visible, writable and deletable where its
/// details are, and anything other than a blob of those details is none of these.
/// </summary>
public sealed class BlobScope<TDetails, TBlob>(IScope<TDetails> details) : IScope<TBlob>
{
    public bool Includes(TBlob entity) => entity is IBlob<TDetails> blob && details.Includes(blob.Details());

    public bool CanWrite(TBlob entity) => entity is IBlob<TDetails> blob && details.CanWrite(blob.Details());

    public bool CanDelete(TBlob entity) => entity is IBlob<TDetails> blob && details.CanDelete(blob.Details());

    // A blob refuses every read by condition, so its scope decides by Includes.
    public OneOf<Expression<Func<TBlob, bool>>, None> Condition() => new None(typeof(TBlob));
}
