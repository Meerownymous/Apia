using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch whose commit also joins the saved pieces of a blob once all of them are there.</summary>
/// <remarks>
/// If a blob with other details came in meanwhile, the commit removes the pieces and throws UnauthorizedAccessException.
/// </remarks>
// Each branch looks for the pieces after its own commit, so the last one sees all of them. It reads them by id once more,
// which makes joining stale if another branch joins or deletes them first. If joining fails, the commit throws although the
// piece is stored, and saving the piece again joins them. A scope has only decided about the blob that was there before
// the commit, so joining never replaces a later one.
public sealed class PieceJoiningBranch<TDetails>(
    IContents contents,
    IMemory memory,
    IReadOnlyDictionary<Guid, BlobPiece<TDetails>> savedPieces,
    IBranch inner
)
    : BranchEnvelope(
        inner,
        inner.Recall,
        async () =>
        {
            var knownDetails = await KnownDetails(memory, savedPieces);
            var outcome = await inner.Commit();
            var overtakenIds = new List<Guid>();
            if (outcome.Match(committed => true, _ => false))
                foreach (
                    var piece in savedPieces.Values
                        .DistinctBy(piece => (piece.BlobId, piece.DetailsFingerprint, piece.BlobSizeBytes))
                )
                    overtakenIds.AddRange(
                        await Join(contents, memory, piece, knownDetails)
                    );
            return overtakenIds.Count == 0
                ? outcome
                : throw OvertakenException(overtakenIds);
        }
    )
{
    private const int LEFTOVER_DAYS = 7;

    private static async Task<IReadOnlySet<(Guid BlobId, Guid DetailsFingerprint)>> KnownDetails(
        IMemory memory, IReadOnlyDictionary<Guid, BlobPiece<TDetails>> savedPieces
    )
    {
        var known = savedPieces.Values
            .Select(piece => (piece.BlobId, piece.DetailsFingerprint))
            .ToHashSet();
        foreach (
            var blobId in
                savedPieces.Values
                    .Select(piece => piece.BlobId)
                    .Distinct()
        )
            known.UnionWith(
                (await StoredLocation(memory.NewBranch(), blobId))
                    .Select(stored => (stored.Id, stored.DetailsFingerprint))
            );
        return known;
    }

    private static async Task<IReadOnlyCollection<Guid>> Join(
        IContents contents,
        IMemory memory,
        BlobPiece<TDetails> saved,
        IReadOnlySet<(Guid BlobId, Guid DetailsFingerprint)> knownDetails
    )
    {
        OneOf<Committed, Stale, Overtaken> outcome;
        do
            outcome = await JoinOrRemovePieces(contents, memory, saved, knownDetails);
        while (outcome is { Value: Stale });
        return outcome.Match<IReadOnlyCollection<Guid>>(
            _ => [],
            _ => [],
            overtaken => [overtaken.BlobId]
        );
    }

    private static async Task<OneOf<Committed, Stale, Overtaken>> JoinOrRemovePieces(
        IContents contents,
        IMemory memory,
        BlobPiece<TDetails> saved,
        IReadOnlySet<(Guid BlobId, Guid DetailsFingerprint)> knownDetails
    )
    {
        var arrivedPieces = await ArrivedPieces(memory, saved);
        var branch = memory.NewBranch();
        var replaced = await StoredLocation(branch, saved.BlobId);
        var isOvertaken = replaced.Any(stored => !knownDetails.Contains((stored.Id, stored.DetailsFingerprint)));
        return (
            isOvertaken
                ? await RemovePieces(contents, memory.NewBranch(), arrivedPieces)
                : await CommitJoinedPieces(contents, memory, branch, saved, arrivedPieces, replaced)
        ).Match<OneOf<Committed, Stale, Overtaken>>(
            committed => isOvertaken ? new Overtaken(saved.BlobId) : committed,
            stale => stale
        );
    }

    private static async Task<IReadOnlyCollection<BlobPiece<TDetails>>> ArrivedPieces(IMemory memory, BlobPiece<TDetails> saved) => await
        memory.NewBranch()
            .Entities<BlobPiece<TDetails>>()
            .Matching(piece =>
                piece.BlobId == saved.BlobId
                    && piece.DetailsFingerprint == saved.DetailsFingerprint
                    && piece.BlobSizeBytes == saved.BlobSizeBytes
            ).ToListAsync();

    private static Task<BlobLocation<TDetails>[]> StoredLocation(IBranch branch, Guid blobId) =>
        branch.Entities<BlobLocation<TDetails>>()
            .Entity(blobId)
            .Match<BlobLocation<TDetails>, NotFound, BlobLocation<TDetails>[]>(stored => [stored], _ => []);

    private static async Task<OneOf<Committed, Stale>> CommitJoinedPieces(
        IContents contents,
        IMemory memory,
        IBranch branch,
        BlobPiece<TDetails> saved,
        IReadOnlyCollection<BlobPiece<TDetails>> arrivedPieces,
        IReadOnlyCollection<BlobLocation<TDetails>> replaced
    )
    {
        var presentPieces = new JoinedPieces<TDetails>(arrivedPieces).Count > 0
            ? await PresentPieces(branch, arrivedPieces)
            : [];
        var joined = new JoinedPieces<TDetails>(presentPieces);
        OneOf<Committed, Stale> outcome = new Committed([]);
        if (joined.Count > 0)
        {
            await SaveJoinedPieces(branch, saved, joined, presentPieces);
            outcome = await branch.Commit();
        }
        if (joined.Count > 0 && outcome is { Value: Committed })
        {
            await RemoveReplacedRawData(
                contents,
                joined,
                presentPieces,
                replaced.SelectMany(stored => stored.Pieces)
                    .ToList()
            );
            await RemoveLeftovers(contents, memory);
        }
        return outcome;
    }

    private static async Task SaveJoinedPieces(
        IBranch branch,
        BlobPiece<TDetails> saved,
        JoinedPieces<TDetails> joined,
        IReadOnlyCollection<BlobPiece<TDetails>> presentPieces
    )
    {
        await branch.Save(
            new BlobLocation<TDetails>(saved.BlobId, [.. joined], saved.DetailsFingerprint)
        );
        await branch.Save(saved.Details);
        await DeleteAll(branch, presentPieces);
    }

    private static Task RemoveReplacedRawData(
        IContents contents,
        JoinedPieces<TDetails> joined,
        IReadOnlyCollection<BlobPiece<TDetails>> presentPieces,
        IReadOnlyCollection<LocatedPiece> replacedPieces
    ) =>
        contents.Remove(
            presentPieces.Select(piece => piece.Id)
                .Concat(
                    replacedPieces.Select(piece => piece.Location)
                ).Except(
                    joined.Select(piece => piece.Location)
                ).ToList()
        );

    private static async Task RemoveLeftovers(IContents contents, IMemory memory)
    {
        try
        {
            var limit = DateTime.UtcNow.AddDays(-LEFTOVER_DAYS);
            var leftovers = await memory.NewBranch()
                .Entities<BlobPiece<TDetails>>()
                .Matching(piece => piece.ArrivedAt < limit)
                .ToListAsync();
            await RemovePieces(contents, memory.NewBranch(), leftovers);
        }
        catch (Exception)
        {
        }
    }

    private static async Task<OneOf<Committed, Stale>> RemovePieces(
        IContents contents, IBranch branch, IReadOnlyCollection<BlobPiece<TDetails>> pieces
    )
    {
        var presentPieces = await PresentPieces(branch, pieces);
        await DeleteAll(branch, presentPieces);
        var outcome = presentPieces.Count > 0
            ? await branch.Commit()
            : new Committed([]);
        if (outcome is { Value: Committed })
            await contents.Remove(
                presentPieces.Select(piece => piece.Id)
                    .ToList()
            );
        return outcome;
    }

    private static async Task<IReadOnlyCollection<BlobPiece<TDetails>>> PresentPieces(
        IBranch branch, IReadOnlyCollection<BlobPiece<TDetails>> found
    )
    {
        var present = new List<BlobPiece<TDetails>>();
        foreach (var piece in found)
            present.AddRange(
                await branch.Entities<BlobPiece<TDetails>>()
                    .Entity(piece.Id)
                    .Match<BlobPiece<TDetails>, NotFound, BlobPiece<TDetails>[]>(stored => [stored], _ => [])
            );
        return present;
    }

    private static async Task DeleteAll(IBranch branch, IReadOnlyCollection<BlobPiece<TDetails>> pieces)
    {
        foreach (var piece in pieces)
            await branch.Delete<BlobPiece<TDetails>>(piece.Id);
    }

    private static UnauthorizedAccessException OvertakenException(IReadOnlyCollection<Guid> blobIds) =>
        new(
            $"Cannot save {typeof(TDetails).Name} {string.Join(", ", blobIds)}: a blob with other details came in under "
            + "this id since the commit began. The pieces were removed. Read the blob, and save them again to replace it."
        );

    /// <summary>Blob that came in with other details while the pieces were committed.</summary>
    private sealed record Overtaken(Guid BlobId);
}
