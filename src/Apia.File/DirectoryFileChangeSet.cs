using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Apia.Memory.Store;
using Microsoft.Win32.SafeHandles;
using OneOf;

namespace Apia.File;

/// <summary>
/// The change set of the files of one directory; publishing it empty overwrites and deletes what earlier ones replaced.
/// </summary>
public sealed class DirectoryFileChangeSet : FileChangeSetEnvelope
{
    private const string COMPLETE_MARK = ".";
    // The most entities a log holds changed before it is merged into the indexes.
    private const int MAX_LOG_CHANGES = 1024;
    // The most bytes a log grows to before it is merged into the indexes.
    private const long MAX_LOG_BYTES = 1 << 20;
    // The name the marks of a log's readers start with: .apia.<generation>.reading.
    private const string LOG_READERS_PREFIX = ".apia";

    /// <summary>A change set with nothing staged.</summary>
    public DirectoryFileChangeSet(string directory, IGuard visible, ICommitLog log)
        : this(
            directory,
            visible,
            log,
            new StagedSteps(
                new List<OneOf<EntitySave, EntityRemoval>>(),
                new List<OneOf<PendingMove, Erasure, Leftover>>(),
                new StrongBox<SettledSteps>(
                    new SettledSteps(-1, 0, ImmutableHashSet<string>.Empty)
                )
            )
        )
    {
    }

    private DirectoryFileChangeSet(string directory, IGuard visible, ICommitLog log, StagedSteps staged)
        : base(
            steps => Stage(staged, steps),
            () => Publish(directory, visible, log, staged),
            () => Discard(staged),
            () => Resume(directory, visible),
            log.State
        )
    {
    }

    /// <summary>Stages these steps, the changed entities apart from the others.</summary>
    private static void Stage(StagedSteps staged, IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps)
    {
        // One delegate of each kind serves every step, however many there are.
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
            await Settle(directory, visible, log, staged, state);
        else if (Moves(staged.KeptSteps)
            .Any() || state.ChangeCount + staged.Changes.Count > MAX_LOG_CHANGES || state.Length + Size(staged.Changes) > MAX_LOG_BYTES
        )
            await Merge(directory, visible, log, staged, state);
        else
            await Append(directory, log, staged, state);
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
            // An earlier run left this record, so each of its lines is read ahead of the first move.
            ? visible.Run(() => Finish(directory, _ => true))
            : Task.CompletedTask;

    /// <summary>Appends the change set to the log, what it replaces left to the next empty publication.</summary>
    private static async Task Append(string directory, ICommitLog log, StagedSteps staged, LogState state)
    {
        // The flush reads this list once the commit is stored, so a damaged one throws here, ahead of it.
        await WaitingSteps(directory);
        await log.Append(
            state,
            staged.Changes,
            StepLines(
                Later(staged.KeptSteps)
            ).ToList()
        );
        Clear(staged);
    }

    /// <summary>Merges the log and the change set into the indexes of their entities.</summary>
    private static async Task Merge(string directory, IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        var sequence = state.Sequence + 1;
        // Read ahead of the merge, so a damaged list stops it before any file is written.
        var waitingSteps = await WaitingSteps(directory);
        var mergedSteps = new List<OneOf<PendingMove, Erasure, Leftover>>();
        try
        {
            foreach (var (entity, changes) in Merged(staged, state))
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
        // The steps the log leaves waiting move into the record, since the log goes once its readers have finished;
        // the erasures already carried out stand flushed by the merge, which appends to the same bodies.
        await Move(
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
                Unsettled(staged, state)
            ).Concat(
                StepLines(waitingSteps)
            )
        );
        await Settle(directory, visible, log, staged, await log.State());
    }

    /// <summary>
    /// The entities the log or the change set touches, each with its changes; the change set wins over the log.
    /// </summary>
    private static IReadOnlyList<(EntityLog Log, IEnumerable<OneOf<EntitySave, EntityRemoval>> Changes)> Merged(StagedSteps staged, LogState state)
    {
        var mergedLogs = Logged(state);
        // The changes under one name come one after another, so the name is looked up once per run of them, and they follow
        // what the log holds, so that they win over it.
        var run = (Directory: "", Name: "", Changes: new List<OneOf<EntitySave, EntityRemoval>>());
        foreach (var change in staged.Changes)
        {
            var (folder, name) = change.Match(saved => (saved.Directory, saved.Name), removed => (removed.Directory, removed.Name));
            if (run.Directory != folder || run.Name != name)
                run = (folder, name, Into(mergedLogs, folder, name));
            run.Changes.Add(change);
        }
        return mergedLogs.Values.Select(entity => (entity.Log, entity.Changes.AsEnumerable()))
            .ToList();
    }

    /// <summary>The changes in this directory under this name, none yet where the log holds none.</summary>
    private static List<OneOf<EntitySave, EntityRemoval>> Into(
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

    /// <summary>The entities the log touches, each with the changes the log holds of it.</summary>
    private static Dictionary<string, (EntityLog Log, List<OneOf<EntitySave, EntityRemoval>> Changes)> Logged(LogState state)
    {
        // A directory without a commit has no log yet, and its state names no entity.
        using var log = System.IO.File.Exists(state.Log)
            ? System.IO.File.OpenHandle(state.Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
            : new SafeFileHandle();
        return state.EntityLogs.ToDictionary(entity => entity.Key, entity => (entity.Value, Logged(log, entity.Value)));
    }

    /// <summary>The changes the log holds of one entity, read from the log held open.</summary>
    private static List<OneOf<EntitySave, EntityRemoval>> Logged(SafeFileHandle log, EntityLog entity) =>
        entity.Entries
            .Select(entry =>
                entry.Value.Match<OneOf<EntitySave, EntityRemoval>>(
                    place =>
                        new EntitySave(
                            entity.Directory,
                            entity.Name,
                            entry.Key,
                            place.Version,
                            Body(log, place)
                        ),
                    _ => new EntityRemoval(entity.Directory, entity.Name, entry.Key)
                )
            ).ToList();

    /// <summary>The bytes lying at a place of the log.</summary>
    private static byte[] Body(SafeFileHandle log, StoredPlace place)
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
            readBytes += broughtBytes > 0 ? broughtBytes : throw new EndOfStreamException($"{place.File} ends before the bytes its log names.");
        }
        return body;
    }

    /// <summary>Records these steps, then moves the files under the guard.</summary>
    private static async Task Move(string directory, IGuard visible, StagedSteps staged, IEnumerable<string> lines)
    {
        await Write(
            directory,
            RecordPath(directory),
            RecordingPath(directory),
            lines.Append(COMPLETE_MARK)
        );
        // Once recorded, the staged files belong to the record: a move that fails here leaves them to be moved later,
        // and discarding deletes none of them.
        Clear(staged);
        // The lines written just now name steps, and readers wait for the moves. So the lines of the moves alone are read.
        await visible.Run(() => Finish(directory, line => line.StartsWith('M')));
    }

    /// <summary>The moves the record names, carried out; an incomplete record is discarded with its files.</summary>
    private static async Task<IReadOnlyCollection<PendingMove>> Finish(string directory, Func<string, bool> isRead) =>
        System.IO.File.Exists(
            RecordPath(directory)
        )
            ? Finished(
                directory,
                await System.IO.File.ReadAllLinesAsync(
                    RecordPath(directory)
                ),
                isRead
            )
            : [];

    /// <summary>The moves carried out for this record, none where the record is incomplete.</summary>
    private static IReadOnlyCollection<PendingMove> Finished(string directory, IReadOnlyCollection<string> recordedLines, Func<string, bool> isRead) =>
        recordedLines.LastOrDefault() == COMPLETE_MARK
            ? Moved(
                directory,
                recordedLines.Where(isRead)
            )
            : Discarded(directory, recordedLines);

    /// <summary>The empty list of moves, once the files of an incomplete record and the record are gone.</summary>
    private static IReadOnlyCollection<PendingMove> Discarded(string directory, IEnumerable<string> recordedLines)
    {
        // The record may end within a line, which then names no step.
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
        return [];
    }

    /// <summary>The moves among these lines of a complete record, carried out; a line that names no step throws ahead of them.</summary>
    private static IReadOnlyCollection<PendingMove> Moved(string directory, IEnumerable<string> recordedLines)
    {
        var moves = Moves(
            Steps(
                recordedLines,
                RecordPath(directory)
            )
        ).Where(move => System.IO.File.Exists(move.Pending))
            .ToList();
        foreach (var move in moves)
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        // The record already holds every step that waits, so it becomes the list of them in one move; a
        // record the system refuses to move throws, since left standing it would finish its steps again.
        System.IO.File.Move(
            RecordPath(directory),
            DeferredPath(directory),
            overwrite: true
        );
        return moves;
    }

    /// <summary>
    /// Carries out what the log and the list of the directory leave waiting, once their readers have finished.
    /// </summary>
    private static async Task Settle(string directory, IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        await SettleLogged(visible, log, staged, state);
        await SettleDeferred(directory);
    }

    /// <summary>
    /// Overwrites and deletes what the frames of the log leave waiting, as far as its readers have finished.
    /// </summary>
    private static async Task SettleLogged(IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        var waitingSteps = Unsettled(staged, state);
        if (waitingSteps.Count == 0)
            return;
        // The bytes go once the frame that replaces them stands on the disk.
        await log.Flush();
        // A read of an earlier state runs under the guard, and a stream leaves its mark there; taking the guard alone
        // waits for both, so the marks are looked up within it.
        var due = await visible.Run(() =>
            Task.FromResult(
                Due(
                    Later(
                        Steps(waitingSteps, state.Log)
                    ).ToList()
                )
            )
        );
        Carry(due, flushed: false);
        Note(
            staged,
            state,
            waitingSteps.Where(line =>
                Later(
                    Steps([line], state.Log)
                ).All(due.Contains)
            )
        );
    }

    /// <summary>The waiting steps of this state's log that are still to be carried out, each once.</summary>
    private static IReadOnlyCollection<string> Unsettled(StagedSteps staged, LogState state)
    {
        var settled = Settled(staged);
        if (settled.Generation != state.Generation)
        {
            settled = new SettledSteps(state.Generation, 0, ImmutableHashSet<string>.Empty);
            staged.SettledSteps.Value = settled;
        }
        return state.WaitingSteps
            .Skip(settled.FirstCount)
            .Except(settled.Lines)
            .ToList();
    }

    /// <summary>The steps of the log noted as carried out last.</summary>
    private static SettledSteps Settled(StagedSteps staged) =>
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        staged.SettledSteps.Value!;
#pragma warning restore STRICT1024

    /// <summary>Notes these steps of this state's log as carried out.</summary>
    private static void Note(StagedSteps staged, LogState state, IEnumerable<string> lines)
    {
        var settled = Settled(staged);
        var settledLines = settled.Lines.Union(lines);
        // The steps settled up to the first one that waits are counted, so a log that grows long is not read over again.
        var firstCount = settled.FirstCount + state.WaitingSteps
            .Skip(settled.FirstCount)
            .TakeWhile(settledLines.Contains)
            .Count();
        staged.SettledSteps.Value = new SettledSteps(
            state.Generation,
            firstCount,
            firstCount == state.WaitingSteps.Count ? ImmutableHashSet<string>.Empty : settledLines
        );
    }

    /// <summary>
    /// Overwrites and deletes the waiting steps of the directory whose readers have finished, and records the others.
    /// </summary>
    private static async Task SettleDeferred(string directory)
    {
        var waitingSteps = await WaitingSteps(directory);
        var due = Due(waitingSteps);
        if (due.Count == 0)
            return;
        Carry(due, flushed: true);
        await Keep(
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

    /// <summary>The waiting steps the directory lists, each once.</summary>
    private static async Task<IReadOnlyCollection<OneOf<Erasure, Leftover>>> WaitingSteps(string directory) =>
        Later(
            Steps(
                await Lines(
                    DeferredPath(directory)
                ),
                DeferredPath(directory)
            )
        ).Distinct()
            .ToList();

    /// <summary>The steps among these whose readers have all finished.</summary>
    private static IReadOnlyList<OneOf<Erasure, Leftover>> Due(IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
    {
        var held = waitingSteps
            .Select(Waiting)
            .GroupBy(readers => (readers.Directory, readers.Name))
            .ToDictionary(
                entity => entity.Key,
                entity =>
                    Held(
                        entity.Key.Directory,
                        entity.Key.Name,
                        entity.Max(readers => readers.Generation)
                    )
            );
        return waitingSteps
            .Where(step => held[(Waiting(step).Directory, Waiting(step).Name)].All(generation => generation > Waiting(step).Generation))
            .ToList();
    }

    /// <summary>Overwrites the bytes and deletes the files these steps name.</summary>
    private static void Carry(IReadOnlyCollection<OneOf<Erasure, Leftover>> due, bool flushed)
    {
        foreach (var erased in
            Erasures(due)
                .GroupBy(erasure => erasure.File)
                .Where(erased => System.IO.File.Exists(erased.Key))
        )
            Erase(erased.Key, erased.ToList(), flushed);
        foreach (var leftover in
            Leftovers(due)
                .Where(leftover => leftover.Waiting.Name != LOG_READERS_PREFIX)
        )
            Delete(leftover.File);
        Retire(
            Leftovers(due)
                .Where(leftover => leftover.Waiting.Name == LOG_READERS_PREFIX)
        );
    }

    /// <summary>Deletes these logs, oldest first, up to the first one the system keeps.</summary>
    private static void Retire(IEnumerable<Leftover> logs)
    {
        foreach (var log in logs.OrderBy(log => log.Waiting.Generation))
        {
            Delete(log.File);
            if (System.IO.File.Exists(log.File))
                return;
        }
    }

    /// <summary>The generations up to this one whose marks a reader holds open.</summary>
    private static IReadOnlyList<long> Held(string folder, string name, long last) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, $"{name}.*.reading")
                .SelectMany(mark =>
                    Generations(mark, name)
                        .Where(generation => generation <= last && !Unheld(mark))
                ).ToList()
            : Array.Empty<long>();

    /// <summary>The generation a mark file names, none where its name holds none.</summary>
    private static IEnumerable<long> Generations(string mark, string name) =>
        long.TryParse(
            Path.GetFileName(mark)[(name.Length + 1)..^".reading".Length],
            out var generation
        )
            ? new[] { generation }
            : Array.Empty<long>();

    /// <summary>Whether no reader holds this mark open.</summary>
    private static bool Unheld(string mark)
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

    /// <summary>The lines of a file, none where it is absent.</summary>
    private static async Task<IReadOnlyList<string>> Lines(string path) =>
        System.IO.File.Exists(path)
            ? await System.IO.File.ReadAllLinesAsync(path)
            : Array.Empty<string>();

    /// <summary>Records these steps, or deletes the list where there are none.</summary>
    private static async Task Keep(string directory, IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
    {
        if (waitingSteps.Count > 0)
            await Write(
                directory,
                DeferredPath(directory),
                DeferringPath(directory),
                StepLines(waitingSteps)
            );
        else
            System.IO.File.Delete(
                DeferredPath(directory)
            );
    }

    /// <summary>
    /// Writes these lines beside a file and moves them over it; the file holds all of them or what it held before.
    /// </summary>
    private static async Task Write(string directory, string path, string draftPath, IEnumerable<string> lines)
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

    /// <summary>Empties the change set.</summary>
    private static void Clear(StagedSteps staged)
    {
        staged.Changes.Clear();
        staged.KeptSteps.Clear();
    }

    /// <summary>About how many bytes the changes take in a frame of the log.</summary>
    private static long Size(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes) =>
        changes.Sum(change => change.Match(saved => saved.Body.Length + 128L, _ => 128L));

    /// <summary>Each of these waiting steps as a line.</summary>
    private static IEnumerable<string> StepLines(IEnumerable<OneOf<Erasure, Leftover>> steps) =>
        StepLines(
            steps.Select(step => step.Match<OneOf<PendingMove, Erasure, Leftover>>(erasure => erasure, leftover => leftover))
        );

    /// <summary>Each of these steps as a line.</summary>
    private static IEnumerable<string> StepLines(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
        steps.Select(new StepLineFormat().Line);

    /// <summary>Every step the lines of this file name; a line that names none throws.</summary>
    private static IEnumerable<OneOf<PendingMove, Erasure, Leftover>> Steps(IEnumerable<string> lines, string file)
    {
        var format = new StepLineFormat();
        // A list that was a record keeps its mark.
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

    /// <summary>The steps that wait on readers, in order.</summary>
    private static IEnumerable<OneOf<Erasure, Leftover>> Later(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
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

    /// <summary>Overwrites these bytes of one file with spaces, flushed to the disk where asked.</summary>
    private static void Erase(string file, IReadOnlyCollection<Erasure> erasures, bool flushed)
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

    /// <summary>The path of the record of a publication.</summary>
    private static string RecordPath(string directory) => Path.Combine(directory, ".apia.publication");

    /// <summary>The path the record of a publication is written to.</summary>
    private static string RecordingPath(string directory) => Path.Combine(directory, ".apia.publication.written");

    /// <summary>The steps that wait on readers.</summary>
    private static string DeferredPath(string directory) => Path.Combine(directory, ".apia.deferred");

    /// <summary>The path the list of waiting steps is written to.</summary>
    private static string DeferringPath(string directory) => Path.Combine(directory, ".apia.deferred.written");

    /// <summary>The changed entities staged, the other steps kept beside them, and the settled steps of the log.</summary>
    // A settled step carried out again would leave the same bytes; noting it spares the writing.
    private sealed record StagedSteps(
        List<OneOf<EntitySave, EntityRemoval>> Changes,
        List<OneOf<PendingMove, Erasure, Leftover>> KeptSteps,
        StrongBox<SettledSteps> SettledSteps
    );

    /// <summary>The waiting steps of one log that are carried out: the first ones, counted, and lines behind them.</summary>
    private sealed record SettledSteps(long Generation, int FirstCount, ImmutableHashSet<string> Lines);
}
