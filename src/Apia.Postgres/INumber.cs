namespace Apia.Postgres;

/// <summary>A number, such as a count.</summary>
public interface INumber
{
    /// <summary>The number, read now.</summary>
    Task<int> Value();
}
