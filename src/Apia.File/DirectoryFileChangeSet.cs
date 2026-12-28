using System.Collections.Immutable;
using Apia.Memory.Store;
using Microsoft.Win32.SafeHandles;
using OneOf;

namespace Apia.File;

/// <summary>Change set of the files of one directory.</summary>
// Publishing it empty overwrites and deletes what earlier publications replaced.
public sealed class DirectoryFileChangeSet : FileChangeSetEnvelope
{
    private const string COMPLETE_MARK = ".";
    // A log with more changed entities than this is merged into the indexes.
    private const int MAX_LOG_CHANGES = 1024;
    // A log with more bytes than this is merged into the indexes.
    private const long MAX_LOG_BYTES = 1 << 20;
    // The mark files of a log's readers start with this name: .apia.<generation>.reading.
    private const string LOG_READERS_PREFIX = ".apia";

    /// <summary>Empty change set.</summary>
    public DirectoryFileChangeSet(string directory, IGuard visible, ICommitLog log)
        : this(
            directory,
            visible,
            log,
            new StagedSteps(
                new List<OneOf<EntitySave, EntityRemoval>>(),
                new List<OneOf<PendingMove, Erasure, Leftover>>(),
                [new SettledSteps(-1, 0, ImmutableHashSet<string>.Empty)]
            )
        )
    {
    }

    private DirectoryFileChangeSet(string directory, IGuard visible, ICommitLog log, StagedSteps staged)
        : base(
            steps => StageSteps(staged, steps),
            () => Publish(directory, visible, log, staged),
            () => Discard(staged),
            () => Resume(directory, visible),
            log.State
        )
    {
    }

    private static void StageSteps(StagedSteps staged, IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps)
    {
        // One delegate for each kind of step is enough, however many steps there are.
        Action<PendingMove> move = kept => staged.KeptSteps.Add(kept);
        Action<Erasure> erasure = kept => staged.KeptSteps.Add(kept);
        Action<Leftover> leftover = kept => staged.KeptSteps.Add(kept);
        Action<EntitySave> saved = kept => staged.Changes.Add(kept);
        Action<EntityRemoval> removed = kept => staged.Changes.Add(kept);
        staged.Changes.EnsureCapacity(
            staged.Changes.Count + (steps.TryGetNonEnumeratedCount(out var count) ? count : 0)
        );
        foreach (var step in steps)
            step.Switch(move, erasure, leftover, saved, removed);
    }

    private static async Task Publish(string directory, IGuard visible, ICommitLog log, StagedSteps staged)
    {
        var state = await log.State();
        if (staged.Changes.Count == 0 && staged.KeptSteps.Count == 0)
            await SettleSteps(directory, visible, log, staged, state);
        else if (Moves(staged.KeptSteps)
            .Any() || state.ChangeCount + staged.Changes.Count > MAX_LOG_CHANGES || state.Length + ApproximateLogBytes(staged.Changes) > MAX_LOG_BYTES
        )
            await MergeIntoIndexes(directory, visible, log, staged, state);
        else
            await AppendToLog(directory, log, staged, state);
    }

    private static Task Discard(StagedSteps staged)
    {
        foreach (var move in Moves(staged.KeptSteps))
            Delete(move.Pending);
        Clear(staged);
        return Task.CompletedTask;
    }

    private static Task Resume(string directory, IGuard visible) =>
        System.IO.File.Exists(
            RecordPath(directory)
        )
            // An interrupted run left this record. All its lines are read, so a damaged one throws before the first
            // move.
            ? visible.Run(async () =>
            {
                await FinishRecord(directory, _ => true);
                return true;
            })
            : Task.CompletedTask;

    private static async Task AppendToLog(string directory, ICommitLog log, StagedSteps staged, LogState state)
    {
        // After the commit, the flush reads this list. So a damaged list throws here, before the commit is stored.
        // What the change set replaces stays on disk.
        await WaitingSteps(directory);
        await log.Append(
            state,
            staged.Changes,
            // The next empty publication carries out these steps, which remove what the change set replaces.
            StepLines(
                StepsAwaitingReaders(staged.KeptSteps)
            ).ToList()
        );
        Clear(staged);
    }

    private static async Task MergeIntoIndexes(string directory, IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        var sequence = state.Sequence + 1;
        // Read before the merge, so a damaged list stops it before any file is written.
        var waitingSteps = await WaitingSteps(directory);
        var mergedSteps = new List<OneOf<PendingMove, Erasure, Leftover>>();
        try
        {
            foreach (var (entity, changes) in ChangesByEntity(staged, state))
                mergedSteps.AddRange(
                    await new SortedIdIndex(entity.Directory, entity.Name)
                        .MergeSteps(changes, sequence, entity.Sequence)
                );
            mergedSteps.Add(
                await log.Successor(state, sequence)
            );
        }
        catch
        {
            foreach (var move in Moves(mergedSteps))
                Delete(move.Pending);
            throw;
        }
        // The log is deleted once its readers have finished, so the steps that wait in it move into the record.
        // Erasures that are already carried out are on the disk, for the merge flushes the same files.
        await PublishSteps(
            directory,
            visible,
            staged,
            StepLines(
                staged.KeptSteps
                    .Concat(mergedSteps)
                    .Append(
                        new Leftover(
                            state.Log,
                            new Readers(directory, LOG_READERS_PREFIX, state.Generation)
                        )
                    )
            ).Concat(
                UnsettledSteps(staged, state)
            ).Concat(
                StepLines(waitingSteps)
            )
        );
        await SettleSteps(directory, visible, log, staged, await log.State());
    }

    private static IReadOnlyList<(EntityLog Log, IEnumerable<OneOf<EntitySave, EntityRemoval>> Changes)> ChangesByEntity(StagedSteps staged, LogState state)
    {
        var mergedLogs = LoggedChangesByEntity(state);
        // Changes of one kind of entity follow each other, so its name is looked up once for each group. They come
        // after those of the log, so they win.
        var run = (Directory: "", Name: "", Changes: new List<OneOf<EntitySave, EntityRemoval>>());
        foreach (var change in staged.Changes)
        {
            var (folder, name) = change.Match(saved => (saved.Directory, saved.Name), removed => (removed.Directory, removed.Name));
            if (run.Directory != folder || run.Name != name)
                run = (folder, name, AddedOrLoggedChanges(mergedLogs, folder, name));
            run.Changes.Add(change);
        }
        return mergedLogs.Values.Select(entity => (entity.Log, entity.Changes.AsEnumerable()))
            .ToList();
    }

    private static List<OneOf<EntitySave, EntityRemoval>> AddedOrLoggedChanges(
        Dictionary<string, (EntityLog Log, List<OneOf<EntitySave, EntityRemoval>> Changes)> mergedLogs,
        string folder,
        string name
    )
    {
        if (!mergedLogs.TryGetValue(
            Path.Combine(folder, name),
            out var entity
        ))
            mergedLogs[Path.Combine(folder, name)] = entity = (
                new EntityLog(folder, name, 0, ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty),
                new List<OneOf<EntitySave, EntityRemoval>>()
            );
        return entity.Changes;
    }

    private static Dictionary<string, (EntityLog Log, List<OneOf<EntitySave, EntityRemoval>> Changes)> LoggedChangesByEntity(LogState state)
    {
        // A directory without a commit has no log yet, and its state names no entity.
        using var log = System.IO.File.Exists(state.Log)
            ? System.IO.File.OpenHandle(state.Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
            : new SafeFileHandle();
        return state.EntityLogs.ToDictionary(entity => entity.Key, entity => (entity.Value, LoggedChanges(log, entity.Value)));
    }

    private static List<OneOf<EntitySave, EntityRemoval>> LoggedChanges(SafeFileHandle log, EntityLog entity) =>
        entity.Entries
            .Select(entry =>
                entry.Value.Match<OneOf<EntitySave, EntityRemoval>>(
                    place =>
                        new EntitySave(
                            entity.Directory,
                            entity.Name,
                            entry.Key,
                            place.Version,
                            BytesOrThrow(log, place)
                        ),
                    _ => new EntityRemoval(entity.Directory, entity.Name, entry.Key)
                )
            ).ToList();

    private static byte[] BytesOrThrow(SafeFileHandle log, StoredPlace place)
    {
        var body = new byte[place.Length];
        var readBytes = 0;
        while (readBytes < body.Length)
        {
            var broughtBytes = RandomAccess.Read(
                log,
                body.AsSpan(readBytes),
                place.Offset + readBytes
            );
            readBytes += broughtBytes > 0
                ? broughtBytes
                : throw new EndOfStreamException($"{place.File} ends before the bytes its log names.");
        }
        return body;
    }

    private static async Task PublishSteps(string directory, IGuard visible, StagedSteps staged, IEnumerable<string> lines)
    {
        await ReplaceFileAtomically(
            directory,
            RecordPath(directory),
            UnfinishedRecordPath(directory),
            lines.Append(COMPLETE_MARK)
        );
        // Once recorded, the staged files belong to the record. If a move fails here, they are moved later, and
        // discarding deletes none of them.
        Clear(staged);
        // Readers wait for the moves, so only the lines of the moves are read here. The lines were just written, so
        // they need no check.
        await visible.Run(async () =>
        {
            await FinishRecord(directory, line => line.StartsWith('M'));
            return true;
        });
    }

    private static async Task FinishRecord(string directory, Func<string, bool> isRead)
    {
        if (System.IO.File.Exists(
            RecordPath(directory)
        ))
            ApplyOrDiscard(
                directory,
                await System.IO.File.ReadAllLinesAsync(
                    RecordPath(directory)
                ),
                isRead
            );
    }

    private static void ApplyOrDiscard(string directory, IReadOnlyCollection<string> recordedLines, Func<string, bool> isRead)
    {
        if (recordedLines.LastOrDefault() == COMPLETE_MARK)
            ApplyRecord(
                directory,
                recordedLines.Where(isRead)
            );
        else
            DiscardRecord(directory, recordedLines);
    }

    private static void DiscardRecord(string directory, IEnumerable<string> recordedLines)
    {
        // The record may end in the middle of a line, which then names no step.
        foreach (var move in
            Moves(
                recordedLines
                    .Select(new StepLineFormat().Value)
                    .SelectMany(read => read.Match(step => new[] { step }, _ => []))
            )
        )
            Delete(move.Pending);
        System.IO.File.Delete(
            RecordPath(directory)
        );
    }

    private static void ApplyRecord(string directory, IEnumerable<string> recordedLines)
    {
        // A line that names no step throws here, before the first move.
        MoveFiles(
            PendingMoves(directory, recordedLines)
        );
        KeepRecordedSteps(directory);
    }

    private static void MoveFiles(IEnumerable<PendingMove> moves)
    {
        foreach (var move in moves)
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
    }

    private static IReadOnlyCollection<PendingMove> PendingMoves(string directory, IEnumerable<string> recordedLines) =>
        Moves(
            StepsOrThrow(
                recordedLines,
                RecordPath(directory)
            )
        ).Where(move => System.IO.File.Exists(move.Pending))
            .ToList();

    private static void KeepRecordedSteps(string directory) =>
        // The record already has every step that waits, so renaming it makes it the list of waiting steps.
        // If the rename fails, it throws, for a record that stays would be carried out again.
        System.IO.File.Move(
            RecordPath(directory),
            WaitingStepsPath(directory),
            overwrite: true
        );

    private static async Task SettleSteps(string directory, IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        await SettleLoggedSteps(visible, log, staged, state);
        await SettleDeferredSteps(directory);
    }

    private static async Task SettleLoggedSteps(IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        var waitingSteps = UnsettledSteps(staged, state);
        if (waitingSteps.Count == 0)
            return;
        // The old bytes may go only after the frame that replaces them is on the disk.
        await log.Flush();
        // Reads of an earlier state run under the guard, and a stream leaves its mark file there. Taking the guard
        // alone waits for both, so the marks are checked inside it.
        var due = await visible.Run(() =>
            Task.FromResult(
                StepsWithoutReaders(
                    StepsAwaitingReaders(
                        StepsOrThrow(waitingSteps, state.Log)
                    ).ToList()
                )
            )
        );
        ApplySteps(due, flushed: false);
        NoteSettledSteps(
            staged,
            state,
            waitingSteps.Where(line =>
                StepsAwaitingReaders(
                    StepsOrThrow([line], state.Log)
                ).All(due.Contains)
            )
        );
    }

    private static IReadOnlyCollection<string> UnsettledSteps(StagedSteps staged, LogState state)
    {
        var settled = SettledLogSteps(staged);
        if (settled.Generation != state.Generation)
        {
            settled = new SettledSteps(state.Generation, 0, ImmutableHashSet<string>.Empty);
            staged.SettledSteps[0] = settled;
        }
        return state.WaitingSteps
            .Skip(settled.FirstCount)
            .Except(settled.Lines)
            .ToList();
    }

    private static SettledSteps SettledLogSteps(StagedSteps staged) =>
        staged.SettledSteps[0];

    private static void NoteSettledSteps(StagedSteps staged, LogState state, IEnumerable<string> lines)
    {
        var settled = SettledLogSteps(staged);
        // Carrying out a step twice leaves the same bytes. Noting it saves that work.
        var settledLines = settled.Lines.Union(lines);
        // The steps carried out at the start of the log are only counted, so a long log is not searched again from the
        // start.
        var firstCount = settled.FirstCount + state.WaitingSteps
            .Skip(settled.FirstCount)
            .TakeWhile(settledLines.Contains)
            .Count();
        staged.SettledSteps[0] = new SettledSteps(
            state.Generation,
            firstCount,
            firstCount == state.WaitingSteps.Count ? ImmutableHashSet<string>.Empty : settledLines
        );
    }

    private static async Task SettleDeferredSteps(string directory)
    {
        var waitingSteps = await WaitingSteps(directory);
        var due = StepsWithoutReaders(waitingSteps);
        if (due.Count == 0)
            return;
        ApplySteps(due, flushed: true);
        await KeepWaitingSteps(
            directory,
            waitingSteps
                .Except(due)
                .Concat(
                    Leftovers(due)
                        .Where(leftover => System.IO.File.Exists(leftover.File))
                        .Select<Leftover, OneOf<Erasure, Leftover>>(leftover => leftover)
                ).ToList()
        );
    }

    private static async Task<IReadOnlyCollection<OneOf<Erasure, Leftover>>> WaitingSteps(string directory) =>
        StepsAwaitingReaders(
            StepsOrThrow(
                await LinesOrNone(
                    WaitingStepsPath(directory)
                ),
                WaitingStepsPath(directory)
            )
        ).Distinct()
            .ToList();

    private static IReadOnlyList<OneOf<Erasure, Leftover>> StepsWithoutReaders(IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
    {
        var held = waitingSteps
            .Select(Waiting)
            .GroupBy(readers => (readers.Directory, readers.Name))
            .ToDictionary(
                entity => entity.Key,
                entity =>
                    GenerationsWithReaders(
                        entity.Key.Directory,
                        entity.Key.Name,
                        entity.Max(readers => readers.Generation)
                    )
            );
        return waitingSteps
            .Where(step => held[(Waiting(step).Directory, Waiting(step).Name)].All(generation => generation > Waiting(step).Generation))
            .ToList();
    }

    private static void ApplySteps(IReadOnlyCollection<OneOf<Erasure, Leftover>> due, bool flushed)
    {
        foreach (var erased in
            Erasures(due)
                .GroupBy(erasure => erasure.File)
                .Where(erased => System.IO.File.Exists(erased.Key))
        )
            OverwriteWithSpaces(erased.Key, erased.ToList(), flushed);
        foreach (var leftover in
            Leftovers(due)
                .Where(leftover => leftover.Waiting.Name != LOG_READERS_PREFIX)
        )
            Delete(leftover.File);
        DeleteOldestLogsFirst(
            Leftovers(due)
                .Where(leftover => leftover.Waiting.Name == LOG_READERS_PREFIX)
        );
    }

    private static void DeleteOldestLogsFirst(IEnumerable<Leftover> logs)
    {
        foreach (var log in logs.OrderBy(log => log.Waiting.Generation))
        {
            Delete(log.File);
            if (System.IO.File.Exists(log.File))
                return;
        }
    }

    private static IReadOnlyList<long> GenerationsWithReaders(string folder, string name, long last) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, $"{name}.*.reading")
                .SelectMany(mark =>
                    GenerationOfMark(mark, name)
                        .Where(generation => generation <= last && !HasNoReader(mark))
                ).ToList()
            : Array.Empty<long>();

    private static IEnumerable<long> GenerationOfMark(string mark, string name) =>
        long.TryParse(
            Path.GetFileName(mark)[(name.Length + 1)..^".reading".Length],
            out var generation
        )
            ? new[] { generation }
            : Array.Empty<long>();

    private static bool HasNoReader(string mark)
    {
        bool unheld;
        try
        {
            using var alone = new FileStream(mark, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            unheld = true;
        }
        catch (FileNotFoundException)
        {
            unheld = true;
        }
        catch (IOException)
        {
            unheld = false;
        }
        catch (UnauthorizedAccessException)
        {
            unheld = false;
        }
        return unheld;
    }

    private static async Task<IReadOnlyList<string>> LinesOrNone(string path) =>
        System.IO.File.Exists(path)
            ? await System.IO.File.ReadAllLinesAsync(path)
            : Array.Empty<string>();

    private static async Task KeepWaitingSteps(string directory, IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
    {
        if (waitingSteps.Count > 0)
            await ReplaceFileAtomically(
                directory,
                WaitingStepsPath(directory),
                UnfinishedWaitingStepsPath(directory),
                StepLines(waitingSteps)
            );
        else
            System.IO.File.Delete(
                WaitingStepsPath(directory)
            );
    }

    private static async Task ReplaceFileAtomically(string directory, string path, string draftPath, IEnumerable<string> lines)
    {
        Directory.CreateDirectory(directory);
        try
        {
            await using (var stream = System.IO.File.Open(draftPath, FileMode.Create, FileAccess.Write))
            {
                await using var writer = new StreamWriter(stream);
                foreach (var line in lines)
                    await writer.WriteLineAsync(line);
                await writer.FlushAsync();
                stream.Flush(flushToDisk: true);
            }
            System.IO.File.Move(draftPath, path, overwrite: true);
        }
        catch
        {
            Delete(draftPath);
            throw;
        }
    }

    private static void Clear(StagedSteps staged)
    {
        staged.Changes.Clear();
        staged.KeptSteps.Clear();
    }

    private static long ApproximateLogBytes(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes) =>
        changes.Sum(change => change.Match(saved => saved.Body.Length + 128L, _ => 128L));

    private static IEnumerable<string> StepLines(IEnumerable<OneOf<Erasure, Leftover>> steps) =>
        StepLines(
            steps.Select(step => step.Match<OneOf<PendingMove, Erasure, Leftover>>(erasure => erasure, leftover => leftover))
        );

    private static IEnumerable<string> StepLines(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
        steps.Select(new StepLineFormat().Line);

    private static IEnumerable<OneOf<PendingMove, Erasure, Leftover>> StepsOrThrow(IEnumerable<string> lines, string file)
    {
        var format = new StepLineFormat();
        // A list that was a record before still has the mark of a complete record at its end.
        return lines
            .Where(line => line != COMPLETE_MARK)
            .Select(line =>
                format.Value(line)
                    .Match(
                        step => step,
                        _ => throw new InvalidOperationException(
                            $"{file} holds a line that names no step of a publication: \"{line}\". The file is damaged, or an "
                            + "earlier version wrote it for a directory with a control character in its path. It stays where "
                            + "it stands, and none of its steps is carried out."
                        )
                    )
            );
    }

    private static IEnumerable<PendingMove> Moves(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
        steps.SelectMany(step => step.Match(move => new[] { move }, _ => Array.Empty<PendingMove>(), _ => Array.Empty<PendingMove>()));

    private static IEnumerable<OneOf<Erasure, Leftover>> StepsAwaitingReaders(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
        steps.SelectMany(step => step.Match(
            _ => Array.Empty<OneOf<Erasure, Leftover>>(),
            erasure => new OneOf<Erasure, Leftover>[] { erasure },
            leftover => new OneOf<Erasure, Leftover>[] { leftover }
        ));

    private static IEnumerable<Erasure> Erasures(IEnumerable<OneOf<Erasure, Leftover>> steps) =>
        steps.SelectMany(step => step.Match(erasure => new[] { erasure }, _ => Array.Empty<Erasure>()));

    private static IEnumerable<Leftover> Leftovers(IEnumerable<OneOf<Erasure, Leftover>> steps) =>
        steps.SelectMany(step => step.Match(_ => Array.Empty<Leftover>(), leftover => new[] { leftover }));

    private static Readers Waiting(OneOf<Erasure, Leftover> step) =>
        step.Match(erasure => erasure.Waiting, leftover => leftover.Waiting);

    private static void OverwriteWithSpaces(string file, IReadOnlyCollection<Erasure> erasures, bool flushed)
    {
        var spaces = new byte[erasures.Max(erasure => erasure.Length)];
        Array.Fill(spaces, (byte)' ');
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        foreach (var erasure in erasures.OrderBy(erasure => erasure.Offset))
        {
            stream.Seek(erasure.Offset, SeekOrigin.Begin);
            stream.Write(spaces, 0, erasure.Length);
        }
        if (flushed)
            stream.Flush(flushToDisk: true);
    }

    private static void Delete(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static string RecordPath(string directory) => Path.Combine(directory, ".apia.publication");

    private static string UnfinishedRecordPath(string directory) => Path.Combine(directory, ".apia.publication.written");

    private static string WaitingStepsPath(string directory) => Path.Combine(directory, ".apia.deferred");

    private static string UnfinishedWaitingStepsPath(string directory) => Path.Combine(directory, ".apia.deferred.written");

    /// <summary>Staged changes of entities, other staged steps, and the steps of the log already carried out.</summary>
    private sealed record StagedSteps(
        List<OneOf<EntitySave, EntityRemoval>> Changes,
        List<OneOf<PendingMove, Erasure, Leftover>> KeptSteps,
        SettledSteps[] SettledSteps
    );

    /// <summary>Steps of one log already carried out, the first ones as a count, later ones as lines.</summary>
    private sealed record SettledSteps(long Generation, int FirstCount, ImmutableHashSet<string> Lines);
}
