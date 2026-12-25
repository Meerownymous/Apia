using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Apia.Memory.Store;
using Microsoft.Win32.SafeHandles;
using OneOf;

namespace Apia.File;

/// <summary>The change set of the files of one directory.</summary>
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

    /// <summary>A change set with nothing staged yet.</summary>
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

    /// <summary>Stages these steps and keeps the changed entities apart from the others.</summary>
    private static void Stage(StagedSteps staged, IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps)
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
            // An interrupted run left this record. All its lines are read, so a damaged one throws before the first
            // move.
            ? visible.Run(() => Finish(directory, _ => true))
            : Task.CompletedTask;

    /// <summary>Appends the change set to the log.</summary>
    // What it replaces stays on the disk.
    private static async Task Append(string directory, ICommitLog log, StagedSteps staged, LogState state)
    {
        // After the commit, the flush reads this list. So a damaged list throws here, before the commit is stored.
        await WaitingSteps(directory);
        await log.Append(
            state,
            staged.Changes,
            // The next empty publication carries out these steps, which remove what the change set replaces.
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
        // Read before the merge, so a damaged list stops it before any file is written.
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
        // The log is deleted once its readers have finished, so the steps that wait in it move into the record.
        // Erasures that are already carried out are on the disk, for the merge flushes the same files.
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

    /// <summary>The entities in the log or the change set, each with its changes.</summary>
    // If both change an entity, the change set wins.
    private static IReadOnlyList<(EntityLog Log, IEnumerable<OneOf<EntitySave, EntityRemoval>> Changes)> Merged(StagedSteps staged, LogState state)
    {
        var mergedLogs = Logged(state);
        // Changes of one kind of entity follow each other, so its name is looked up once for each group. They come
        // after those of the log, so they win.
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

    /// <summary>The changes under this name in this directory, which is an empty list if the log has none.</summary>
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

    /// <summary>Each kind of entity in the log, with its changes.</summary>
    private static Dictionary<string, (EntityLog Log, List<OneOf<EntitySave, EntityRemoval>> Changes)> Logged(LogState state)
    {
        // A directory without a commit has no log yet, and its state names no entity.
        using var log = System.IO.File.Exists(state.Log)
            ? System.IO.File.OpenHandle(state.Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
            : new SafeFileHandle();
        return state.EntityLogs.ToDictionary(entity => entity.Key, entity => (entity.Value, Logged(log, entity.Value)));
    }

    /// <summary>The changes of one kind of entity, read from the open log.</summary>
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

    /// <summary>The bytes at a place of the log.</summary>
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

    /// <summary>Writes these steps into the record and then moves the files under the guard.</summary>
    private static async Task Move(string directory, IGuard visible, StagedSteps staged, IEnumerable<string> lines)
    {
        await Write(
            directory,
            RecordPath(directory),
            RecordingPath(directory),
            lines.Append(COMPLETE_MARK)
        );
        // Once recorded, the staged files belong to the record. If a move fails here, they are moved later, and
        // discarding deletes none of them.
        Clear(staged);
        // Readers wait for the moves, so only the lines of the moves are read here. The lines were just written, so
        // they need no check.
        await visible.Run(() => Finish(directory, line => line.StartsWith('M')));
    }

    /// <summary>The moves that the record names, once they are carried out.</summary>
    // An incomplete record is discarded with its files.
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

    /// <summary>The moves of this record, once they are carried out, or none if the record is incomplete.</summary>
    private static IReadOnlyCollection<PendingMove> Finished(string directory, IReadOnlyCollection<string> recordedLines, Func<string, bool> isRead) =>
        recordedLines.LastOrDefault() == COMPLETE_MARK
            ? Moved(
                directory,
                recordedLines.Where(isRead)
            )
            : Discarded(directory, recordedLines);

    /// <summary>No moves, once the incomplete record and its files are deleted.</summary>
    private static IReadOnlyCollection<PendingMove> Discarded(string directory, IEnumerable<string> recordedLines)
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
        return [];
    }

    /// <summary>The moves in these lines, once they are carried out.</summary>
    // A line that names no step throws before the first move.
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
        // The record already has every step that waits, so renaming it makes it the list of waiting steps.
        // If the rename fails, it throws, for a record that stays would be carried out again.
        System.IO.File.Move(
            RecordPath(directory),
            DeferredPath(directory),
            overwrite: true
        );
        return moves;
    }

    /// <summary>
    /// Carries out the steps that wait in the log and in the directory's list, if their readers have finished.
    /// </summary>
    private static async Task Settle(string directory, IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        await SettleLogged(visible, log, staged, state);
        await SettleDeferred(directory);
    }

    /// <summary>Overwrites and deletes what the log has marked as replaced, if its readers have finished.</summary>
    private static async Task SettleLogged(IGuard visible, ICommitLog log, StagedSteps staged, LogState state)
    {
        var waitingSteps = Unsettled(staged, state);
        if (waitingSteps.Count == 0)
            return;
        // The old bytes may go only after the frame that replaces them is on the disk.
        await log.Flush();
        // Reads of an earlier state run under the guard, and a stream leaves its mark file there. Taking the guard
        // alone waits for both, so the marks are checked inside it.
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

    /// <summary>The steps in this log that are still to be carried out, each once.</summary>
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

    /// <summary>The steps of the log that are noted as carried out.</summary>
    private static SettledSteps Settled(StagedSteps staged) =>
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        staged.SettledSteps.Value!;
#pragma warning restore STRICT1024

    /// <summary>Notes these steps of the log as carried out.</summary>
    private static void Note(StagedSteps staged, LogState state, IEnumerable<string> lines)
    {
        var settled = Settled(staged);
        // Carrying out a step twice leaves the same bytes. Noting it saves that work.
        var settledLines = settled.Lines.Union(lines);
        // The steps carried out at the start of the log are only counted, so a long log is not searched again from the
        // start.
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
    /// Overwrites and deletes what waits in the directory's list, if its readers have finished, and keeps the rest of
    /// the list.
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

    /// <summary>The waiting steps in the directory's list, each once.</summary>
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

    /// <summary>The steps whose readers have all finished.</summary>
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

    /// <summary>Overwrites the bytes and deletes the files that these steps name.</summary>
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

    /// <summary>Deletes these logs, oldest first, and stops at the first one that the system does not delete.</summary>
    private static void Retire(IEnumerable<Leftover> logs)
    {
        foreach (var log in logs.OrderBy(log => log.Waiting.Generation))
        {
            Delete(log.File);
            if (System.IO.File.Exists(log.File))
                return;
        }
    }

    /// <summary>The generations up to this one that a reader still uses, as its open mark file shows.</summary>
    private static IReadOnlyList<long> Held(string folder, string name, long last) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, $"{name}.*.reading")
                .SelectMany(mark =>
                    Generations(mark, name)
                        .Where(generation => generation <= last && !Unheld(mark))
                ).ToList()
            : Array.Empty<long>();

    /// <summary>The generation in the name of a mark file, or nothing if there is none.</summary>
    private static IEnumerable<long> Generations(string mark, string name) =>
        long.TryParse(
            Path.GetFileName(mark)[(name.Length + 1)..^".reading".Length],
            out var generation
        )
            ? new[] { generation }
            : Array.Empty<long>();

    /// <summary>Whether no reader has this mark file open.</summary>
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

    /// <summary>The lines of a file, or none if the file does not exist.</summary>
    private static async Task<IReadOnlyList<string>> Lines(string path) =>
        System.IO.File.Exists(path)
            ? await System.IO.File.ReadAllLinesAsync(path)
            : Array.Empty<string>();

    /// <summary>Writes these steps into the directory's list, or deletes the list if there are none.</summary>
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

    /// <summary>Writes these lines to a file, which keeps its old content if the writing is interrupted.</summary>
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

    /// <summary>The approximate number of bytes that the changes take in the log.</summary>
    private static long Size(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes) =>
        changes.Sum(change => change.Match(saved => saved.Body.Length + 128L, _ => 128L));

    /// <summary>These waiting steps, each as a line.</summary>
    private static IEnumerable<string> StepLines(IEnumerable<OneOf<Erasure, Leftover>> steps) =>
        StepLines(
            steps.Select(step => step.Match<OneOf<PendingMove, Erasure, Leftover>>(erasure => erasure, leftover => leftover))
        );

    /// <summary>These steps, each as a line.</summary>
    private static IEnumerable<string> StepLines(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps) =>
        steps.Select(new StepLineFormat().Line);

    /// <summary>Steps named by the lines of this file.</summary>
    // Throws for a line without a step.
    private static IEnumerable<OneOf<PendingMove, Erasure, Leftover>> Steps(IEnumerable<string> lines, string file)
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

    /// <summary>The steps that wait for readers, in their order.</summary>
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

    /// <summary>Overwrites these bytes of a file with spaces and, if asked, flushes them to the disk.</summary>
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

    /// <summary>The path of the record, which lists the steps of one publication.</summary>
    private static string RecordPath(string directory) => Path.Combine(directory, ".apia.publication");

    /// <summary>The path of a record that is still being written.</summary>
    private static string RecordingPath(string directory) => Path.Combine(directory, ".apia.publication.written");

    /// <summary>The path of the list of steps that wait for readers.</summary>
    private static string DeferredPath(string directory) => Path.Combine(directory, ".apia.deferred");

    /// <summary>The path of a list of waiting steps that is still being written.</summary>
    private static string DeferringPath(string directory) => Path.Combine(directory, ".apia.deferred.written");

    /// <summary>
    /// The staged changes of entities, the other staged steps, and the steps of the log that are carried out.
    /// </summary>
    private sealed record StagedSteps(
        List<OneOf<EntitySave, EntityRemoval>> Changes,
        List<OneOf<PendingMove, Erasure, Leftover>> KeptSteps,
        StrongBox<SettledSteps> SettledSteps
    );

    /// <summary>
    /// The steps of one log that are carried out: a count of the first ones, and the lines of later ones.
    /// </summary>
    private sealed record SettledSteps(long Generation, int FirstCount, ImmutableHashSet<string> Lines);
}
