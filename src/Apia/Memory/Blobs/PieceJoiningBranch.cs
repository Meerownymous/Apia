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
            if (outcome.Match(committed => true, _ => false))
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
        OneOf<Committed, Stale> outcome;
        do
        {
            var arrivedPieces = await ArrivedPieces(memory, saved);
            outcome = new JoinedPieces<TDetails>(arrivedPieces).Count > 0
                ? await CommitJoinedPieces(contents, memory, saved, arrivedPieces)
                : new Committed([]);
        } while (outcome is { Value: Stale });
    }

    private static async Task<IReadOnlyCollection<BlobPiece<TDetails>>> ArrivedPieces(IMemory memory, BlobPiece<TDetails> saved) => await
        memory.NewBranch()
            .Entities<BlobPiece<TDetails>>()
            .Matching(piece =>
                piece.BlobId == saved.BlobId
                    && piece.DetailsFingerprint == saved.DetailsFingerprint
                    && piece.SizeBytes == saved.SizeBytes
            ).ToListAsync();

    private static async Task<OneOf<Committed, Stale>> CommitJoinedPieces(
        IContents contents,
        IMemory memory,
        BlobPiece<TDetails> saved,
        IReadOnlyCollection<BlobPiece<TDetails>> arrivedPieces
    )
    {
        var branch = memory.NewBranch();
        var replacedPieces = await branch.Entities<BlobLocation<TDetails>>()
            .Entity(saved.BlobId)
            .Match(stored => stored.Pieces, _ => []);
        var presentPieces = await PresentPieces(branch, arrivedPieces);
        var joined = new JoinedPieces<TDetails>(presentPieces);
        OneOf<Committed, Stale> outcome = new Committed([]);
        if (joined.Count > 0)
        {
            await SaveJoinedPieces(branch, saved, joined, presentPieces);
            outcome = await branch.Commit();
        }
        if (joined.Count > 0 && outcome is { Value: Committed })
        {
            await RemoveReplacedRawData(contents, joined, presentPieces, replacedPieces);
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
}
