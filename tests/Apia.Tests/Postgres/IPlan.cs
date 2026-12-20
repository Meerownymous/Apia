namespace Apia.Tests.Postgres;

/// <summary>The way a database takes to answer a statement.</summary>
public interface IPlan
{
    /// <summary>The steps of the plan, one line each, as the database explains them.</summary>
    Task<string> Text();
}
