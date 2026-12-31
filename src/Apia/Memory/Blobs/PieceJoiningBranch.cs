using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch whose commit also joins the saved pieces of a blob once all of them are there.</summary>
// Each branch looks for the pieces after its own commit, so the last one sees all of them. It reads them by id once more,
// which makes joining stale if another branch joins or deletes them first. If joining fails, the commit throws although the
// piece is stored, and saving the piece again joins them.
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
            var outcome = await inner.Commit();
            if (outcome.Match(_ => true, _ => false))
                foreach (
                    var piece in savedPieces.Values
                        .DistinctBy(piece => (piece.BlobId, piece.DetailsFingerprint, piece.SizeBytes))
                )
                    await Join(contents, memory, piece);
            return outcome;
        }
    )
{
    private const int LEFTOVER_DAYS = 7;

    private static async Task Join(IContents contents, IMemory memory, BlobPiece<TDetails> saved)
    {
        IReadOnlyCollection<BlobPiece<TDetails>> arrived;
        bool isStale;
        do
        {
            arrived = await ArrivedPieces(memory, saved);
            isStale = new JoinedPieces<TDetails>(arrived).Count > 0
                && await WentStale(contents, memory, saved, arrived);
        } while (isStale);
    }

    private static async Task<IReadOnlyCollection<BlobPiece<TDetails>>> ArrivedPieces(IMemory memory, BlobPiece<TDetails> saved) => await
        memory.NewBranch()
            .Entities<BlobPiece<TDetails>>()
            .Matching(piece =>
                piece.BlobId == saved.BlobId
                    && piece.DetailsFingerprint == saved.DetailsFingerprint
                    && piece.SizeBytes == saved.SizeBytes
            ).ToListAsync();

    private static async Task<bool> WentStale(
        IContents contents, IMemory memory, BlobPiece<TDetails> saved, IReadOnlyCollection<BlobPiece<TDetails>> arrived
    )
    {
        var branch = memory.NewBranch();
        var replaced = await branch.Entities<BlobLocation<TDetails>>()
            .Entity(saved.BlobId)
            .Match(stored => stored.Pieces, _ => []);
        var present = await PresentPieces(branch, arrived);
        var joined = new JoinedPieces<TDetails>(present);
        return joined.Count > 0
            && await ReplaceAndCleanUp(
                contents,
                memory,
                branch,
                new BlobLocation<TDetails>(saved.BlobId, [.. joined], saved.DetailsFingerprint),
                saved.Details,
                present,
                replaced
            );
    }

    private static async Task<bool> ReplaceAndCleanUp(
        IContents contents,
        IMemory memory,
        IBranch branch,
        BlobLocation<TDetails> location,
        TDetails details,
        IReadOnlyCollection<BlobPiece<TDetails>> present,
        IReadOnlyCollection<LocatedPiece> replaced
    )
    {
        await branch.Save(location);
        await branch.Save(details);
        await DeleteAll(branch, present);
        var isCommitted = await branch.Commit()
            .Match(_ => true, _ => false);
        if (isCommitted)
        {
            await RemoveIgnoringFailure(
                contents,
                present.Select(piece => piece.Id)
                    .Concat(
                        replaced.Select(piece => piece.Location)
                    ).Except(
                        location.Pieces.Select(piece => piece.Location)
                    ).ToList()
            );
            await RemoveLeftovers(contents, memory);
        }
        return !isCommitted;
    }

    private static async Task RemoveLeftovers(IContents contents, IMemory memory)
    {
        try
        {
            var limit = DateTime.UtcNow.AddDays(-LEFTOVER_DAYS);
            var branch = memory.NewBranch();
            var old = await branch.Entities<BlobPiece<TDetails>>()
                .Matching(piece => piece.ArrivedAt < limit)
                .ToListAsync();
            var leftovers = await PresentPieces(branch, old);
            await DeleteAll(branch, leftovers);
            if (leftovers.Count > 0 && await branch.Commit() is { Value: Committed })
                await contents.Remove(
                    leftovers.Select(piece => piece.Id)
                        .ToList()
                );
        }
        catch (Exception)
        {
        }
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

    private static async Task RemoveIgnoringFailure(IContents contents, IReadOnlyCollection<Guid> locations)
    {
        try
        {
            if (locations.Count > 0)
                await contents.Remove(locations);
        }
        catch (Exception)
        {
        }
    }
}
