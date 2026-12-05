using OneOf;

namespace Apia.File;

/// <summary>
/// The publication of one directory: staged files move over their targets together, then the staged erasures
/// are overwritten, and the next run finishes or discards an interrupted publication.
/// </summary>
public sealed class FilePublication(string directory) : IPublication
{
    private const string Complete = ".";
    private readonly string record = Path.Combine(directory, ".apia.publication");
    private readonly List<OneOf<PendingMove, Erasure>> staged = new();

    public void Stage(OneOf<PendingMove, Erasure> step) => staged.Add(step);

    public async Task Publish()
    {
        if (staged.Count == 0)
            return;
        await Record(staged);
        // Once recorded, the staged files belong to the record: a move that fails here leaves them for the
        // next run to finish, and a discard that follows deletes none of them.
        var recorded = staged.ToList();
        staged.Clear();
        Apply(recorded);
        Forget();
    }

    public Task Discard()
    {
        foreach (var step in staged)
            step.Switch(move => Delete(move.Pending), _ => { });
        staged.Clear();
        return Task.CompletedTask;
    }

    public async Task Resume()
    {
        if (!System.IO.File.Exists(record))
            return;
        var recorded = await System.IO.File.ReadAllLinesAsync(record);
        if (recorded.LastOrDefault() == Complete)
            Apply(Steps(recorded));
        else
            foreach (var step in Steps(recorded))
                step.Switch(move => Delete(move.Pending), _ => { });
        Forget();
    }

    public bool Unfinished() => System.IO.File.Exists(record);

    private async Task Record(IEnumerable<OneOf<PendingMove, Erasure>> steps)
    {
        Directory.CreateDirectory(directory);
        await using var stream = System.IO.File.Open(record, FileMode.Create, FileAccess.Write);
        await using var lines = new StreamWriter(stream);
        foreach (var step in steps)
            await lines.WriteLineAsync(
                step.Match(
                    move => $"{move.Pending}\t{move.Target}",
                    erasure => $"{erasure.File}\t{erasure.Offset}\t{erasure.Length}"));
        await lines.WriteLineAsync(Complete);
        await lines.FlushAsync();
        stream.Flush(flushToDisk: true);
    }

    /// <summary>Every step the record names: a move takes two fields, an erasure three.</summary>
    private static IEnumerable<OneOf<PendingMove, Erasure>> Steps(IEnumerable<string> recorded)
        => recorded
            .Select(line => line.Split('\t'))
            .Where(parts => parts.Length is 2 or 3)
            .Select(parts => parts.Length == 2
                ? OneOf<PendingMove, Erasure>.FromT0(new PendingMove(parts[0], parts[1]))
                : new Erasure(parts[0], long.Parse(parts[1]), int.Parse(parts[2])));

    /// <summary>Moves every file, then overwrites every erasure, so a target is whole before old bytes go.</summary>
    private static void Apply(IEnumerable<OneOf<PendingMove, Erasure>> recorded)
    {
        var steps = recorded.ToList();
        foreach (var move in Moves(steps).Where(move => System.IO.File.Exists(move.Pending)))
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        foreach (var erased in Erasures(steps).GroupBy(erasure => erasure.File).Where(erased => System.IO.File.Exists(erased.Key)))
            Erase(erased.Key, erased.ToList());
    }

    private static IEnumerable<PendingMove> Moves(IEnumerable<OneOf<PendingMove, Erasure>> steps)
        => steps.SelectMany(step => step.Match(move => new[] { move }, _ => Array.Empty<PendingMove>()));

    private static IEnumerable<Erasure> Erasures(IEnumerable<OneOf<PendingMove, Erasure>> steps)
        => steps.SelectMany(step => step.Match(_ => Array.Empty<Erasure>(), erasure => new[] { erasure }));

    /// <summary>Overwrites these bytes of one file with spaces, front to back, and flushes them to the disk.</summary>
    private static void Erase(string file, IReadOnlyCollection<Erasure> erasures)
    {
        var spaces = new byte[erasures.Max(erasure => erasure.Length)];
        Array.Fill(spaces, (byte)' ');
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
        foreach (var erasure in erasures.OrderBy(erasure => erasure.Offset))
        {
            stream.Seek(erasure.Offset, SeekOrigin.Begin);
            stream.Write(spaces, 0, erasure.Length);
        }
        stream.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Deletes the record and throws where the system refuses: a record left standing would erase its bytes
    /// again on every later run, and after a compaction those bytes belong to other entities.
    /// </summary>
    private void Forget() => System.IO.File.Delete(record);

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
}
