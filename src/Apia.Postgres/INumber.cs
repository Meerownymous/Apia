namespace Apia.Postgres;

/// <summary>Number, such as a count.</summary>
public interface INumber
{
    /// <summary>Number, read now.</summary>
    Task<int> Value();
}
