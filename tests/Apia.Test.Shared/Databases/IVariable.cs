namespace Apia.Test.Shared.Databases;

/// <summary>A variable, read as text.</summary>
public interface IVariable
{
    /// <summary>The text of the variable, empty where it is not set.</summary>
    string Text();
}
