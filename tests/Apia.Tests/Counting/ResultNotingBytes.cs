using Apia.Memory.Branch.Questions;

namespace Apia.Tests.Counting;

/// <summary>Result bytes that note every result they are asked about, except missing ones.</summary>
public sealed class ResultNotingBytes(IResultBytes inner, List<object> askedResults) : IResultBytes
{
    public byte[] Bytes<T>(T result, Func<Type, object, Guid> sharedId)
    {
        if (result is { } present)
            askedResults.Add(present);
        return inner.Bytes(result, sharedId);
    }
}
