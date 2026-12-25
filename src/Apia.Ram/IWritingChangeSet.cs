namespace Apia.Ram;

/// <summary>Writings staged first, then written together.</summary>
public interface IWritingChangeSet
{
    /// <summary>Stages a writing.</summary>
    void Stage(IWriting writing);

    /// <summary>Writes all staged writings, in the order staged.</summary>
    Task Publish();

    /// <summary>Discards all staged writings.</summary>
    Task Discard();
}
