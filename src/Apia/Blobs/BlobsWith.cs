using Apia.Composition;
using Apia.Identity;
using OneOf;

namespace Apia.Blobs;

/// <summary>The given blob types, extended by <see cref="AsBlob{T}"/> over details of type TDetails.</summary>
public sealed class BlobsWith<TDetails>(IBlobs inner) : IBlobs
{
    private readonly BlobOf<TDetails> type = new();

    public OneOf<IBlobType<T>, None> Type<T>() =>
        type is IBlobType<T> asked
            ? OneOf<IBlobType<T>, None>.FromT0(asked)
            : inner.Type<T>();

    public IIdentities Identities() =>
        inner.Identities()
            .With<BlobHead<TDetails>>(head => head.Id)
            .With(
                new AsIdentity<AsBlob<TDetails>>(blob => blob.Id())
            );
}
