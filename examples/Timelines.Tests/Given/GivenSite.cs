using Apia.Memory;
using Timelines.Web;

namespace Timelines.Tests.Given;

/// <summary>The website over the memory, open on a free port of this machine.</summary>
public sealed class GivenSite(IMemory memory) : IGiven<ISite>
{
    public async Task<ISite> Result()
    {
        var site = new TimelineSite(memory, new StepClock(), "http://127.0.0.1:0");
        await site.Open();
        return site;
    }
}
