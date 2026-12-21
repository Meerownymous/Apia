namespace SocialNetwork.Backend;

/// <summary>The JSON that a row stores for one entity.</summary>
public interface IStoredJson<T>
{
    /// <summary>The entity that the JSON holds.</summary>
    T Entity(string json);
}
