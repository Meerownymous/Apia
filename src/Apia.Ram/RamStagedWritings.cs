namespace Apia.Ram;

/// <summary>Staged writings kept in the process, staged and published by one task at a time.</summary>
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
