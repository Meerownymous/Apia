using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>Location of the raw data of a blob.</summary>
/// <remarks>If the raw data lies in pieces, it throws InvalidOperationException.</remarks>
// The location must belong to the details that were read, because a scope only decided about those.
public sealed class RawDataLocationQuery<TDetails>(Guid id)
    : ProjectionQueryEnvelope<Guid>(async recall =>
        {
            var fingerprint = await recall.Entities<IBlob<TDetails>>()
                .Entity(id)
                .Match(
                    Fingerprint,
                    _ => throw new KeyNotFoundException($"There is no IBlob<{typeof(TDetails).Name}> with the id {id}.")
                );
            return await recall.Entities<BlobLocation<TDetails>>()
                .Entity(id)
                .Match(
                    located => located.DetailsFingerprint == fingerprint
                        ? SingleLocation(located)
                        : throw new InvalidOperationException($"The blob {id} was replaced while it was read. Ask again."),
                    _ => throw new InvalidOperationException($"The raw data of the blob {id} is not all there yet.")
                );
        }
    )
{
    public override string ToString() => $"RawDataLocationQuery {{ Entity = {typeof(TDetails)}, Id = {id} }}";

    private static Guid Fingerprint(IBlob<TDetails> blob) =>
        new JsonIdentity<TDetails>()
            .Of(blob.Details());

    private static Guid SingleLocation(BlobLocation<TDetails> located) =>
        located.Pieces.Length == 1
            ? located.Pieces[0].Location
            : throw new InvalidOperationException(
                $"The raw data of the blob {located.Id} lies in {located.Pieces.Length} pieces, so it has no single "
                + "location. Read it with RawData()."
            );
}
