namespace Apia.Memory.Blobs;

/// <summary>Upload that notes its location when it begins.</summary>
public sealed class LocationNotingUpload(IUpload inner, Guid location, ICollection<Guid> writtenLocations)
    : UploadEnvelope(
        () =>
        {
            lock (writtenLocations)
                writtenLocations.Add(location);
            return inner.Begin();
        },
        inner.WritePart,
        inner.ArrivedParts,
        inner.Complete
    );
