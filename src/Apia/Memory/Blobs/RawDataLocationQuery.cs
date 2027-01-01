using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Location of the raw data of a blob.</summary>
// The location must belong to the details that were read, because a scope only decided about those. So a blob that is
// replaced in between has no single location either.
public sealed class RawDataLocationQuery<TDetails>(Guid id)
    : ProjectionQueryEnvelope<OneOf<Guid, NotFound, IncompleteBlob, NoSingleLocation>>(async recall =>
        {
            var blob = await recall.Blobs<TDetails>()
                .EntityOr(
                    id,
                    new NotFound(id),
                    new IncompleteBlob(id)
                );
            var location = await recall.Entities<BlobLocation<TDetails>>()
                .Entity(id);
            return blob.Match(
                found => LocationOfBlob(id, location, found),
                missing => missing,
                incomplete => incomplete
            );
        }
    )
{
    public override string ToString() => $"RawDataLocationQuery {{ Entity = {typeof(TDetails)}, Id = {id} }}";

    private static Guid Fingerprint(IBlob<TDetails> blob) =>
        new JsonIdentity<TDetails>()
            .Of(blob.Details());

    private static OneOf<Guid, NotFound, IncompleteBlob, NoSingleLocation> LocationOfBlob(
        Guid id, OneOf<BlobLocation<TDetails>, NotFound> location, IBlob<TDetails> blob
    ) =>
        location is { Value: BlobLocation<TDetails> { Pieces: [var piece] } located } && located.DetailsFingerprint == Fingerprint(blob)
            ? piece.Location
            : new NoSingleLocation(id);
}
