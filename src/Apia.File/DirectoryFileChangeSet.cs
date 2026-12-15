using System.Collections.Immutable;
using Apia.Memory.Store;
using Microsoft.Win32.SafeHandles;
using OneOf;

namespace Apia.File;

/// <summary>
/// The change set of the files of one directory; publishing it empty overwrites and deletes what earlier ones replaced.
/// </summary>
/// <param name="visible">The guard that the moves run under.</param>
public sealed class DirectoryFileChangeSet(string directory, IGuard visible, ICommitLog log) : IFileChangeSet
{
    private const string COMPLETE_MARK = ".";
    // The most entities a log holds changed before it is merged into the indexes.
    private const int MAX_LOG_CHANGES = 1024;
    // The most bytes a log grows to before it is merged into the indexes.
    private const long MAX_LOG_BYTES = 1 << 20;
    // The name the marks of a log's readers start with: .apia.<generation>.reading.
    private const string LOG_READERS_PREFIX = ".apia";

    // The changed entities, and apart from them the steps that are recorded.
    private readonly List<OneOf<EntitySave, EntityRemoval>> changes = new();
    private readonly List<OneOf<PendingMove, Erasure, Leftover>> keptSteps = new();
    // The waiting steps of the current log that are carried out already, so that each is carried out once; carried out
    // again, they leave the same bytes.
    private SettledSteps settledSteps = new(-1, 0, ImmutableHashSet<string>.Empty);

    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps)
    {
        // One delegate of each kind serves every step, however many there are.
        Action<PendingMove> move = staged => keptSteps.Add(staged);
        Action<Erasure> erasure = staged => keptSteps.Add(staged);
        Action<Leftover> leftover = staged => keptSteps.Add(staged);
        Action<EntitySave> saved = staged => changes.Add(staged);
        Action<EntityRemoval> removed = staged => changes.Add(staged);
        changes.EnsureCapacity(
            changes.Count + (steps.TryGetNonEnumeratedCount(out var count) ? count : 0)
        );
        foreach (var step in steps)
            step.Switch(move, erasure, leftover, saved, removed);
    }

    public async Task Publish()
    {
        var state = await log.State();
        if (changes.Count == 0 && keptSteps.Count == 0)
            await Settle(state);
        else if (Moves(keptSteps)
            .Any() || state.ChangeCount + changes.Count > MAX_LOG_CHANGES || state.Length + Size(changes) > MAX_LOG_BYTES
        )
            await Merge(state);
        else
            await Append(state);
    }

    public Task Discard()
    {
        foreach (var move in Moves(keptSteps))
            Delete(move.Pending);
        Clear();
        return Task.CompletedTask;
    }

    public Task Resume() =>
        System.IO.File.Exists(RecordPath())
            ? visible.Run(Finish)
            : Task.CompletedTask;

    public Task<LogState> LogState() => log.State();

    /// <summary>Appends the change set to the log, what it replaces left to the next empty publication.</summary>
    private async Task Append(LogState state)
    {
        await log.Append(
            state,
            changes,
            Later(keptSteps)
                .Select(WaitingLine)
                .ToList()
        );
        Clear();
    }

    /// <summary>Merges the log and the change set into the indexes of their entities.</summary>
    private async Task Merge(LogState state)
    {
        var sequence = state.Sequence + 1;
        var mergedSteps = new List<OneOf<PendingMove, Erasure, Leftover>>();
        try
        {
            foreach (var (entity, changes) in Merged(state))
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
            keptSteps.Select(Line)
                .Concat(
                    mergedSteps.Select(step => step.Match(move => Line(move), erasure => Line(erasure), leftover => Line(leftover)))
                ).Concat(
                    Unsettled(state)
                ).Append(
                    Line(
                        new Leftover(
                            state.Log,
                            new Readers(directory, LOG_READERS_PREFIX, state.Generation)
                        )
                    )
                )
        );
        await Settle(await log.State());
    }

    /// <summary>
    /// The entities the log or the change set touches, each with its changes; the change set wins over the log.
    /// </summary>
    private IReadOnlyList<(EntityLog Log, IEnumerable<OneOf<EntitySave, EntityRemoval>> Changes)> Merged(LogState state)
    {
        var mergedLogs = Logged(state);
        // The changes under one name come one after another, so the name is looked up once per run of them, and they follow
        // what the log holds, so that they win over it.
        var run = (Directory: "", Name: "", Changes: new List<OneOf<EntitySave, EntityRemoval>>());
        foreach (var change in changes)
        {
            var (folder, name) = change.Match(saved => (saved.Directory, saved.Name), removed => (removed.Directory, removed.Name));
            if (run.Directory != folder || run.Name != name)
                run = (folder, name, Into(mergedLogs, folder, name));
            run.Changes.Add(change);
        }
        return mergedLogs.Values.Select(entity => (entity.Log, (IEnumerable<OneOf<EntitySave, EntityRemoval>>)entity.Changes))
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

    /// <summary>Records these steps beside every step recorded before, then moves the files under the guard.</summary>
    private async Task Move(IEnumerable<string> lines)
    {
        await Write(
            RecordPath(),
            RecordingPath(),
            lines.Concat(
                await Lines(DeferredPath())
            ).Append(COMPLETE_MARK)
        );
        // Once recorded, the staged files belong to the record: a move that fails here leaves them to be moved later,
        // and discarding deletes none of them.
        Clear();
        await visible.Run(Finish);
    }

    /// <summary>The moves the record names, carried out; an incomplete record is discarded with its files.</summary>
    private async Task<IReadOnlyCollection<PendingMove>> Finish() =>
        System.IO.File.Exists(RecordPath())
            ? Finished(
                await System.IO.File.ReadAllLinesAsync(RecordPath())
            )
            : [];

    /// <summary>The moves carried out for this record, none where the record is incomplete.</summary>
    private IReadOnlyCollection<PendingMove> Finished(IReadOnlyCollection<string> recordedLines) =>
        recordedLines.LastOrDefault() == COMPLETE_MARK ? Moved(recordedLines) : Discarded(recordedLines);

    /// <summary>The empty list of moves, once the files of an incomplete record and the record are gone.</summary>
    private IReadOnlyCollection<PendingMove> Discarded(IEnumerable<string> recordedLines)
    {
        foreach (var move in
            Moves(
                Steps(recordedLines)
            )
        )
            Delete(move.Pending);
        System.IO.File.Delete(RecordPath());
        return [];
    }

    /// <summary>The moves of a complete record, carried out.</summary>
    private IReadOnlyCollection<PendingMove> Moved(IEnumerable<string> recordedLines)
    {
        // Readers wait for these moves, so the lines of the steps that wait on readers are left unread.
        var moves = Moves(
            Steps(
                recordedLines.Where(line => line.StartsWith('M'))
            )
        ).Where(move => System.IO.File.Exists(move.Pending))
            .ToList();
        foreach (var move in moves)
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        // The record already holds every step that waits, so it becomes the list of them in one move; a
        // record the system refuses to move throws, since left standing it would finish its steps again.
        System.IO.File.Move(RecordPath(), DeferredPath(), overwrite: true);
        return moves;
    }

    /// <summary>
    /// Carries out what the log and the list of the directory leave waiting, once their readers have finished.
    /// </summary>
    private async Task Settle(LogState state)
    {
        await SettleLogged(state);
        await SettleDeferred();
    }

    /// <summary>
    /// Overwrites and deletes what the frames of the log leave waiting, as far as its readers have finished.
    /// </summary>
    private async Task SettleLogged(LogState state)
    {
        var waitingSteps = Unsettled(state);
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
                        Steps(waitingSteps)
                    ).ToList()
                )
            )
        );
        Carry(due, flushed: false);
        Note(
            state,
            waitingSteps.Where(line =>
                Later(
                    Steps([line])
                ).All(due.Contains)
            )
        );
    }

    /// <summary>The waiting steps of this state's log that are still to be carried out, each once.</summary>
    private IReadOnlyCollection<string> Unsettled(LogState state)
    {
        if (settledSteps.Generation != state.Generation)
            settledSteps = new SettledSteps(state.Generation, 0, ImmutableHashSet<string>.Empty);
        return state.WaitingSteps
            .Skip(settledSteps.FirstCount)
            .Except(settledSteps.Lines)
            .ToList();
    }

    /// <summary>Notes these steps of this state's log as carried out.</summary>
    private void Note(LogState state, IEnumerable<string> lines)
    {
        var settledLines = settledSteps.Lines.Union(lines);
        // The steps settled up to the first one that waits are counted, so a log that grows long is not read over again.
        var firstCount = settledSteps.FirstCount + state.WaitingSteps
            .Skip(settledSteps.FirstCount)
            .TakeWhile(settledLines.Contains)
            .Count();
        settledSteps = new SettledSteps(
            state.Generation,
            firstCount,
            firstCount == state.WaitingSteps.Count ? ImmutableHashSet<string>.Empty : settledLines
        );
    }

    /// <summary>
    /// Overwrites and deletes the waiting steps of the directory whose readers have finished, and records the others.
    /// </summary>
    private async Task SettleDeferred()
    {
        var waitingSteps = Later(
            Steps(
                await Lines(DeferredPath())
            )
        ).Distinct()
            .ToList();
        var due = Due(waitingSteps);
        if (due.Count == 0)
            return;
        Carry(due, flushed: true);
        await Keep(
            waitingSteps
                .Except(due)
                .Concat(
                    Leftovers(due)
                        .Where(leftover => System.IO.File.Exists(leftover.File))
                        .Select<Leftover, OneOf<Erasure, Leftover>>(leftover => leftover)
                ).ToList()
        );
    }

    /// <summary>The steps among these whose readers have all finished.</summary>
    private IReadOnlyList<OneOf<Erasure, Leftover>> Due(IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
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
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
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
    private async Task Keep(IReadOnlyCollection<OneOf<Erasure, Leftover>> waitingSteps)
    {
        if (waitingSteps.Count > 0)
            await Write(
                DeferredPath(),
                DeferringPath(),
                waitingSteps.Select(WaitingLine)
            );
        else
            System.IO.File.Delete(DeferredPath());
    }

    /// <summary>
    /// Writes these lines beside a file and moves them over it; the file holds all of them or what it held before.
    /// </summary>
    private async Task Write(string path, string draftPath, IEnumerable<string> lines)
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
    private void Clear()
    {
        changes.Clear();
        keptSteps.Clear();
    }

    /// <summary>About how many bytes the changes take in a frame of the log.</summary>
    private static long Size(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes) =>
        changes.Sum(change => change.Match(saved => saved.Body.Length + 128L, _ => 128L));

    /// <summary>The line a step that waits on readers is recorded as.</summary>
    private static string WaitingLine(OneOf<Erasure, Leftover> step) =>
        step.Match(erasure => Line(erasure), leftover => Line(leftover));

    /// <summary>The line a step is recorded as, its kind in the first field.</summary>
    private static string Line(OneOf<PendingMove, Erasure, Leftover> step) =>
        step.Match(
            move => $"M\t{move.Pending}\t{move.Target}",
            erasure => $"E\t{erasure.File}\t{erasure.Offset}\t{erasure.Length}\t{erasure.Waiting.Directory}\t{erasure.Waiting.Name}\t{erasure.Waiting.Generation}",
            leftover => $"L\t{leftover.File}\t{leftover.Waiting.Directory}\t{leftover.Waiting.Name}\t{leftover.Waiting.Generation}"
        );

    /// <summary>Every step the lines name, each by its first field.</summary>
    private static IEnumerable<OneOf<PendingMove, Erasure, Leftover>> Steps(IEnumerable<string> lines) =>
        lines
            .Select(line => line.Split('\t'))
            .Where(fields => fields is ["M", _, _] or ["E", _, _, _, _, _, _] or ["L", _, _, _, _])
            .Select<string[], OneOf<PendingMove, Erasure, Leftover>>(fields =>
                fields[0] switch
            {
                "M" => new PendingMove(fields[1], fields[2]),
                "E" => new Erasure(
                    fields[1],
                    long.Parse(fields[2]),
                    int.Parse(fields[3]),
                    new Readers(
                        fields[4],
                        fields[5],
                        long.Parse(fields[6])
                    )
                ),
                _ => new Leftover(
                    fields[1],
                    new Readers(
                        fields[2],
                        fields[3],
                        long.Parse(fields[4])
                    )
                )
            });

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
    private string RecordPath() => Path.Combine(directory, ".apia.publication");

    /// <summary>The path the record of a publication is written to.</summary>
    private string RecordingPath() => Path.Combine(directory, ".apia.publication.written");

    /// <summary>The steps that wait on readers.</summary>
    private string DeferredPath() => Path.Combine(directory, ".apia.deferred");

    /// <summary>The path the list of waiting steps is written to.</summary>
    private string DeferringPath() => Path.Combine(directory, ".apia.deferred.written");

    /// <summary>The waiting steps of one log that are carried out: the first ones, counted, and lines behind them.</summary>
    private sealed record SettledSteps(long Generation, int FirstCount, ImmutableHashSet<string> Lines);
}
