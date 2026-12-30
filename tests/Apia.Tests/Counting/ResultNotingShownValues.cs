using Apia.Memory.Branch.Questions;

namespace Apia.Tests.Counting;

/// <summary>Shown values that note every result they are asked about, except missing ones.</summary>
public sealed class ResultNotingShownValues(IShownValues inner, List<object> askedResults) : IShownValues
{
    public byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId)
    {
        if (result is { } present)
            askedResults.Add(present);
        return inner.Bytes(result, sharedId);
    }
}
