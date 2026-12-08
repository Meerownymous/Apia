using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Timelines.Web.Visitors;

/// <summary>The id a visitor's timelines are kept under, so that the same name finds them again.</summary>
public sealed class OwnerIdentityOfVisitor() : IdentityEnvelope<Visitor>(
    entity =>
        new Guid(
            MD5.HashData(
                Encoding.UTF8.GetBytes(entity.Name)
            )
        )
);
