namespace Apia.Postgres;

/// <summary>A number, such as a count.</summary>
public interface INumber
{
    /// <summary>The value of the number.</summary>
    Task<int> Value();
}
