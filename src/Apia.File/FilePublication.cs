namespace Apia.File;

/// <summary>
/// The publication of one directory: staged files move over their targets together, and the next run finishes
/// or discards an interrupted publication.
/// </summary>
public sealed class FilePublication(string directory) : IPublication
{
    private const string Complete = ".";
    private readonly string record = Path.Combine(directory, ".apia.publication");
    private readonly List<PendingMove> staged = new();

    public void Stage(PendingMove move) => staged.Add(move);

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
        foreach (var move in staged)
            Delete(move.Pending);
        staged.Clear();
        return Task.CompletedTask;
    }

    public async Task Resume()
    {
        if (!System.IO.File.Exists(record))
            return;
        var recorded = await System.IO.File.ReadAllLinesAsync(record);
        if (recorded.LastOrDefault() == Complete)
            Apply(Moves(recorded));
        else
            foreach (var move in Moves(recorded))
                Delete(move.Pending);
        Forget();
    }

    public bool Unfinished() => System.IO.File.Exists(record);

    private async Task Record(IEnumerable<PendingMove> moves)
    {
        Directory.CreateDirectory(directory);
        await using var stream = System.IO.File.Open(record, FileMode.Create, FileAccess.Write);
        await using var lines = new StreamWriter(stream);
        foreach (var move in moves)
            await lines.WriteLineAsync($"{move.Pending}\t{move.Target}");
        await lines.WriteLineAsync(Complete);
        await lines.FlushAsync();
        stream.Flush(flushToDisk: true);
    }

    /// <summary>Every move the record names.</summary>
    private static IEnumerable<PendingMove> Moves(IEnumerable<string> recorded)
        => recorded
            .Select(line => line.Split('\t'))
            .Where(parts => parts.Length == 2)
            .Select(parts => new PendingMove(parts[0], parts[1]));

    private static void Apply(IEnumerable<PendingMove> moves)
    {
        foreach (var move in moves.Where(move => System.IO.File.Exists(move.Pending)))
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
    }

    private void Forget() => Delete(record);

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
