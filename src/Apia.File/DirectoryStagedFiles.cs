using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The staged files of one directory. Publishing appends the changed entities to the log as one frame, flushed to the
/// disk once, and merges a log that has grown into the indexes of its entity types, by files that move over their
/// targets together. Bytes and files that come to an end stay recorded until their readers have finished, and are
/// overwritten and deleted by a publication after that.
/// </summary>
/// <param name="directory">The directory the files lie in.</param>
/// <param name="visible">The guard that the moves run under.</param>
/// <param name="log">The log the changed entities are appended to.</param>
public sealed class DirectoryStagedFiles(string directory, IGuard visible, ICommitLog log) : IStagedFiles
{
    private const string COMPLETE_MARK = ".";
    // The most entities a log holds changed before it is merged into the indexes.
    private const int MAX_LOG_CHANGES = 256;
    // The most bytes a log grows to before it is merged into the indexes.
    private const long MAX_LOG_BYTES = 1 << 20;
    // The name the marks of a log's readers start with: .apia.<generation>.reading.
    private const string LOG_READERS_PREFIX = ".apia";

    // The changed entities, and apart from them the steps that are recorded.
    private readonly List<OneOf<EntitySave, EntityRemoval>> changed = new();
    private readonly List<OneOf<PendingMove, Erasure, Leftover>> kept = new();
    // The waiting steps of the current log that are carried out already, so that each is carried out once; carried out
    // again, they leave the same bytes.
    private readonly HashSet<string> settled = new();
    private long settledLog = -1;

    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps)
    {
        // One delegate of each kind serves every step, however many there are.
        Action<PendingMove> move = staged => kept.Add(staged);
        Action<Erasure> erasure = staged => kept.Add(staged);
        Action<Leftover> leftover = staged => kept.Add(staged);
        Action<EntitySave> saved = staged => changed.Add(staged);
        Action<EntityRemoval> removed = staged => changed.Add(staged);
        changed.EnsureCapacity(
            changed.Count + (steps.TryGetNonEnumeratedCount(out var count) ? count : 0)
        );
        foreach (var step in steps)
            step.Switch(move, erasure, leftover, saved, removed);
    }

    public async Task Publish()
    {
        var state = await log.State();
        if (changed.Count == 0 && kept.Count == 0)
            await Settle(state);
        else if (Moves(kept)
            .Any() || state.ChangeCount + changed.Count > MAX_LOG_CHANGES || state.Length + Size(changed) > MAX_LOG_BYTES
        )
            await Merge(state);
        else
            await Append(state);
    }

    public Task Discard()
    {
        foreach (var move in Moves(kept))
            Delete(move.Pending);
        Clear();
        return Task.CompletedTask;
    }

    public Task Resume() =>
        System.IO.File.Exists(RecordPath())
            ? visible.Outcome(Finish)
            : Task.CompletedTask;

    public Task<LogState> LogState() => log.State();

    /// <summary>Appends the staged changes to the log as one frame, which moves no file, then settles what waits.</summary>
    private async Task Append(LogState state)
    {
        await log.Append(
            state,
            changed,
            Later(kept)
                .Select(WaitingLine)
                .ToList()
        );
        Clear();
        await Settle(await log.State());
    }

    /// <summary>
    /// Merges the log and the staged changes into the indexes of their entity types and starts the next log, recorded
    /// beside every step that waits, then moves the files under the guard.
    /// </summary>
    private async Task Merge(LogState state)
    {
        var sequence = state.Sequence + 1;
        var merged = new List<OneOf<PendingMove, Erasure, Leftover>>();
        try
        {
            foreach (var (type, changes) in await Merged(state))
                merged.AddRange(
                    await new SortedEntityIndex(type.Directory, type.Type)
                        .MergeSteps(changes, sequence, type.Sequence)
                );
            merged.Add(
                await log.Successor(state, sequence)
            );
        }
        catch
        {
            foreach (var move in Moves(merged))
                Delete(move.Pending);
            throw;
        }
        // The steps the log leaves waiting move into the record, since the log goes once its readers have finished;
        // the erasures already carried out stand flushed by the merge, which appends to the same bodies.
        await Move(
            kept.Select(Line)
                .Concat(
                    merged.Select(step => step.Match(move => Line(move), erasure => Line(erasure), leftover => Line(leftover)))
                )
                .Concat(
                    state.WaitingSteps.Except(
                        Settled(state)
                    )
                )
                .Append(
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
    /// Each entity type the log or the staged changes touch, with what changed in it: the bytes of what the log
    /// holds, read from the log, and over them the staged changes.
    /// </summary>
    private async Task<IReadOnlyList<(TypeLog Type, IEnumerable<OneOf<EntitySave, EntityRemoval>> Changes)>> Merged(LogState state)
    {
        var merged = new Dictionary<string, (TypeLog Type, List<OneOf<EntitySave, EntityRemoval>> Changes)>();
        foreach (var (key, type) in state.Types)
        {
            var changes = new List<OneOf<EntitySave, EntityRemoval>>();
            foreach (var (id, entry) in type.Entries)
                changes.Add(
                    await entry.Match<Task<OneOf<EntitySave, EntityRemoval>>>(
                        async place =>
                            new EntitySave(
                                type.Directory,
                                type.Type,
                                id,
                                place.Version,
                                await Body(place)
                            ),
                        _ =>
                            Task.FromResult<OneOf<EntitySave, EntityRemoval>>(
                                new EntityRemoval(type.Directory, type.Type, id)
                            )
                    )
                );
            merged[key] = (type, changes);
        }
        // The changes of a type come one after another, so the type is looked up once per run of them, and they follow
        // what the log holds, so that they win over it.
        var run = (Directory: "", Type: "", Changes: new List<OneOf<EntitySave, EntityRemoval>>());
        foreach (var change in changed)
        {
            var (folder, name) = change.Match(saved => (saved.Directory, saved.Type), removed => (removed.Directory, removed.Type));
            if (run.Directory != folder || run.Type != name)
                run = (folder, name, Into(merged, folder, name));
            run.Changes.Add(change);
        }
        return merged.Values.Select(type => (type.Type, (IEnumerable<OneOf<EntitySave, EntityRemoval>>)type.Changes))
            .ToList();
    }

    /// <summary>The changes of the type in this directory under this name, none yet where the log holds none.</summary>
    private static List<OneOf<EntitySave, EntityRemoval>> Into(
        Dictionary<string, (TypeLog Type, List<OneOf<EntitySave, EntityRemoval>> Changes)> merged,
        string folder,
        string name
    )
    {
        if (!merged.TryGetValue(
            Path.Combine(folder, name),
            out var type
        ))
            merged[Path.Combine(folder, name)] = type = (
                new TypeLog(folder, name, 0, System.Collections.Immutable.ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty),
                new List<OneOf<EntitySave, EntityRemoval>>()
            );
        return type.Changes;
    }

    /// <summary>The bytes lying at a place.</summary>
    private static async Task<byte[]> Body(StoredPlace place)
    {
        using var held = System.IO.File.OpenHandle(place.File, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var body = new byte[place.Length];
        var read = 0;
        while (read < body.Length)
        {
            var brought = await RandomAccess.ReadAsync(
                held,
                body.AsMemory(read),
                place.Offset + read
            );
            read += brought > 0 ? brought : throw new EndOfStreamException($"{place.File} ends before the bytes its log names.");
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
            )
                .Append(COMPLETE_MARK)
        );
        // Once recorded, the staged files belong to the record: a move that fails here leaves them to be moved later,
        // and discarding deletes none of them.
        Clear();
        await visible.Outcome(Finish);
    }

    /// <summary>
    /// Moves the files a complete record names, gives back those moves and keeps the record's steps as the ones that
    /// wait on readers; an incomplete record, which only an earlier version leaves, is discarded with its files.
    /// </summary>
    private async Task<IReadOnlyCollection<PendingMove>> Finish() =>
        System.IO.File.Exists(RecordPath())
            ? Finished(
                await System.IO.File.ReadAllLinesAsync(RecordPath())
            )
            : [];

    /// <summary>The moves carried out for this record, none where the record is incomplete.</summary>
    private IReadOnlyCollection<PendingMove> Finished(IReadOnlyCollection<string> recorded) =>
        recorded.LastOrDefault() == COMPLETE_MARK ? Moved(recorded) : Discarded(recorded);

    /// <summary>The empty list of moves, once the files of an incomplete record and the record are gone.</summary>
    private IReadOnlyCollection<PendingMove> Discarded(IEnumerable<string> recorded)
    {
        foreach (var move in
            Moves(
                Steps(recorded)
            )
        )
            Delete(move.Pending);
        System.IO.File.Delete(RecordPath());
        return [];
    }

    /// <summary>The moves of a complete record, carried out.</summary>
    private IReadOnlyCollection<PendingMove> Moved(IEnumerable<string> recorded)
    {
        // Readers wait for these moves, so the lines of the steps that wait on readers are left unread.
        var moved = Moves(
            Steps(
                recorded.Where(line => line.StartsWith('M'))
            )
        )
            .Where(move => System.IO.File.Exists(move.Pending))
            .ToList();
        foreach (var move in moved)
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        // The record already holds every step that waits, so it becomes the list of them in one move; a
        // record the system refuses to move throws, since left standing it would finish its steps again.
        System.IO.File.Move(RecordPath(), DeferredPath(), overwrite: true);
        return moved;
    }

    /// <summary>
    /// Carries out what the log and the list of the directory leave waiting, once their readers have finished; one
    /// task at a time settles.
    /// </summary>
    private async Task Settle(LogState state)
    {
        await SettleLogged(state);
        await SettleDeferred();
    }

    /// <summary>
    /// Overwrites and deletes what the frames of the log leave waiting, once their readers have finished. The bytes
    /// are left unflushed: the log names them until a merge flushes the bodies they lie in, and carrying them out
    /// again leaves the same bytes.
    /// </summary>
    private async Task SettleLogged(LogState state)
    {
        var waiting = state.WaitingSteps.Except(
            Settled(state)
        )
            .ToList();
        var due = Due(
            Later(
                Steps(waiting)
            )
                .ToList()
        );
        if (due.Count == 0)
            return;
        // A read of an earlier state runs under the guard; taking the guard alone waits for it.
        Carry(
            await visible.Outcome(() => Task.FromResult(due)),
            flushed: false
        );
        settled.UnionWith(
            waiting.Where(line =>
                Later(
                    Steps([line])
                )
                    .All(due.Contains)
            )
        );
    }

    /// <summary>The waiting steps of this state's log carried out already, none where the log is a new one.</summary>
    private IReadOnlySet<string> Settled(LogState state)
    {
        if (settledLog != state.Generation)
        {
            settled.Clear();
            settledLog = state.Generation;
        }
        return settled;
    }

    /// <summary>
    /// Overwrites and deletes what the directory's list of waiting steps names, once their readers have
    /// finished, flushed to the disk, and records the steps still waiting.
    /// </summary>
    private async Task SettleDeferred()
    {
        var waiting = Later(
            Steps(
                await Lines(DeferredPath())
            )
        )
            .Distinct()
            .ToList();
        var due = Due(waiting);
        if (due.Count == 0)
            return;
        Carry(due, flushed: true);
        await Keep(
            waiting
                .Except(due)
                .Concat(
                    Leftovers(due)
                        .Where(leftover => System.IO.File.Exists(leftover.File))
                        .Select<Leftover, OneOf<Erasure, Leftover>>(leftover => leftover)
                )
                .ToList()
        );
    }

    /// <summary>The steps among these whose readers have all finished.</summary>
    private IReadOnlyList<OneOf<Erasure, Leftover>> Due(IReadOnlyCollection<OneOf<Erasure, Leftover>> waiting)
    {
        var held = waiting
            .Select(Waiting)
            .GroupBy(readers => (readers.Directory, readers.Type))
            .ToDictionary(
                type => type.Key,
                type =>
                    Held(
                        type.Key.Directory,
                        type.Key.Type,
                        type.Max(readers => readers.Generation)
                    )
            );
        return waiting
            .Where(step => held[(Waiting(step).Directory, Waiting(step).Type)].All(generation => generation > Waiting(step).Generation))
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
                .Where(leftover => leftover.Waiting.Type != LOG_READERS_PREFIX)
        )
            Delete(leftover.File);
        Retire(
            Leftovers(due)
                .Where(leftover => leftover.Waiting.Type == LOG_READERS_PREFIX)
        );
    }

    /// <summary>
    /// Deletes these logs, oldest first, up to the first one the system keeps, so every newer log stands as long
    /// as an older one does.
    /// </summary>
    private static void Retire(IEnumerable<Leftover> logs)
    {
        foreach (var log in logs.OrderBy(log => log.Waiting.Generation))
        {
            Delete(log.File);
            if (System.IO.File.Exists(log.File))
                return;
        }
    }

    /// <summary>The generations up to this one whose marks a reader of the type holds open.</summary>
    private static IReadOnlyList<long> Held(string folder, string type, long last) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, $"{type}.*.reading")
                .SelectMany(mark =>
                    Generations(mark, type)
                        .Where(generation => generation <= last && !Unheld(mark))
                )
                .ToList()
            : Array.Empty<long>();

    /// <summary>The generation a mark file names, none where its name holds none.</summary>
    private static IEnumerable<long> Generations(string mark, string type) =>
        long.TryParse(
            Path.GetFileName(mark)[(type.Length + 1)..^".reading".Length],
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
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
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

    /// <summary>Records the steps still waiting, or deletes the list where none do.</summary>
    private async Task Keep(IReadOnlyCollection<OneOf<Erasure, Leftover>> waiting)
    {
        if (waiting.Count > 0)
            await Write(
                DeferredPath(),
                DeferringPath(),
                waiting.Select(WaitingLine)
            );
        else
            System.IO.File.Delete(DeferredPath());
    }

    /// <summary>
    /// Writes these lines beside a file, flushed to the disk, and moves them over it, so that the file holds
    /// either all of them or what it held before.
    /// </summary>
    private async Task Write(string path, string beside, IEnumerable<string> lines)
    {
        Directory.CreateDirectory(directory);
        try
        {
            await using (var stream = System.IO.File.Open(beside, FileMode.Create, FileAccess.Write))
            {
                await using var writer = new StreamWriter(stream);
                foreach (var line in lines)
                    await writer.WriteLineAsync(line);
                await writer.FlushAsync();
                stream.Flush(flushToDisk: true);
            }
            System.IO.File.Move(beside, path, overwrite: true);
        }
        catch
        {
            Delete(beside);
            throw;
        }
    }

    /// <summary>Lets go of everything staged.</summary>
    private void Clear()
    {
        changed.Clear();
        kept.Clear();
    }

    /// <summary>About how many bytes the staged changes take in a frame of the log.</summary>
    private static long Size(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes) =>
        changes.Sum(change => change.Match(saved => saved.Body.Length + 128L, _ => 128L));

    /// <summary>The line a step that waits on readers is recorded as.</summary>
    private static string WaitingLine(OneOf<Erasure, Leftover> step) =>
        step.Match(erasure => Line(erasure), leftover => Line(leftover));

    /// <summary>The line a step is recorded as, its kind in the first field.</summary>
    private static string Line(OneOf<PendingMove, Erasure, Leftover> step) =>
        step.Match(
            move => $"M\t{move.Pending}\t{move.Target}",
            erasure => $"E\t{erasure.File}\t{erasure.Offset}\t{erasure.Length}\t{erasure.Waiting.Directory}\t{erasure.Waiting.Type}\t{erasure.Waiting.Generation}",
            leftover => $"L\t{leftover.File}\t{leftover.Waiting.Directory}\t{leftover.Waiting.Type}\t{leftover.Waiting.Generation}"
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

    /// <summary>Overwrites these bytes of one file with spaces, front to back, flushed to the disk where asked.</summary>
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

    /// <summary>The record of a publication under way.</summary>
    private string RecordPath() => Path.Combine(directory, ".apia.publication");

    /// <summary>The record while it is being written.</summary>
    private string RecordingPath() => Path.Combine(directory, ".apia.publication.written");

    /// <summary>The steps that wait on readers.</summary>
    private string DeferredPath() => Path.Combine(directory, ".apia.deferred");

    /// <summary>The waiting steps while they are being written.</summary>
    private string DeferringPath() => Path.Combine(directory, ".apia.deferred.written");
}
