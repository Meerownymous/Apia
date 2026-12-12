namespace Apia.Ram;

/// <summary>Kinds of queries that are noted, a query being of the kind it prints as.</summary>
public interface IQueryKinds
{
    /// <summary>Notes the kind and answers whether it is new.</summary>
    bool Note(string kind);

    /// <summary>Drops the kind from the noted kinds.</summary>
    void Forget(string kind);
}
