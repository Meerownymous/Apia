namespace Apia.Ram;

/// <summary>Writings that are staged first and then written together.</summary>
public interface IWritingChangeSet
{
    /// <summary>Stages the given writing.</summary>
    void Stage(IWriting writing);

    /// <summary>Writes every staged writing in the order it was staged.</summary>
    // Afterwards none is staged.
    Task Publish();

    /// <summary>Discards every staged writing.</summary>
    Task Discard();
}
