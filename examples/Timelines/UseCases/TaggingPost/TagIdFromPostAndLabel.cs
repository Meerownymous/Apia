using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Timelines.UseCases.TaggingPost;

/// <summary>The id of a tag derived from its post and label, so that labelling twice is one tag and a racing label meets the first.</summary>
public sealed class TagIdFromPostAndLabel : IIdentity<PostAndLabel>
{
    public Guid Of(PostAndLabel entity)
        => new(MD5.HashData(Encoding.UTF8.GetBytes($"{entity.PostId:N}/{entity.Label}")));
}
