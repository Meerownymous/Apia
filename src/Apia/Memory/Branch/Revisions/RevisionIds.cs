using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Ids of revisions, the same for every kind of entity.</summary>
public sealed class RevisionIds()
    : ReadOnlyCollectionEnvelope<Guid>(() =>
        Enumerable
            .Range(0, REVISION_COUNT)
            .Select(number => new Guid(number, 0x7265, 0x7669, (byte)'r', (byte)'e', (byte)'v', (byte)'i', (byte)'s', (byte)'i', (byte)'o', (byte)'n'))
            .ToArray()
    )
{
    private const int REVISION_COUNT = 64;
}
