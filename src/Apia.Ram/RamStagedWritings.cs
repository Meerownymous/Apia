namespace Apia.Ram;

/// <summary>
/// Writings held back in process; the memory's commits take turns, so one set of them serves every commit.
/// </summary>
public sealed class RamStagedWritings : IStagedWritings
{
    private readonly List<IWriting> staged = new();

    public void Stage(IWriting writing) => staged.Add(writing);

    public async Task Publish()
    {
        try
        {
            foreach (var writing in staged)
                await writing.Write();
        }
        finally
        {
            staged.Clear();
        }
    }

    public Task Discard()
    {
        staged.Clear();
        return Task.CompletedTask;
    }
}
