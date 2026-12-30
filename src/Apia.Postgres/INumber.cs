namespace Apia.Postgres;

/// <summary>Number, such as a count.</summary>
public interface INumber
{
    /// <summary>Current value of the number.</summary>
    Task<int> Value();
}
