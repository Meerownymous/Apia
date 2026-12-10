using System.Text;
using Apia.Memory.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>A type has one id, whichever version of its assembly names it.</summary>
public sealed class TypeNameIdentityTests
{
    [Fact]
    public void Of_LeavesTheAssemblyOut_WhenTheTypeIsMadeOfAnother()
    {
        Assert.Equal(
            new HashIdentity()
                .Of(
                    Encoding.UTF8.GetBytes("Apia.Memory.Blobs.BlobHead`1[Apia.Tests.Entities.Poster]")
                ),
            new TypeNameIdentity()
                .Of(typeof(BlobHead<Poster>))
        );
    }
}
