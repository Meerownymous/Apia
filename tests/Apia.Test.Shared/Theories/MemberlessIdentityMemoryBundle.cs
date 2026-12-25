using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memories that accept an identity which computes its id: Ram and File.</summary>
public sealed class MemberlessIdentityMemoryBundle : TheoryData<ITheoryMemory>
{
    public MemberlessIdentityMemoryBundle()
    {
        Add(new RamTheoryMemory());
        Add(new FileTheoryMemory());
    }
}
