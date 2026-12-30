using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Timelines.Web.Visitors;

/// <summary>Identity that gives visitors with the same name the same id.</summary>
public sealed class VisitorIdentity() : IdentityEnvelope<Visitor>(
    new AsIdentity<Visitor>(entity =>
        new Guid(
            MD5.HashData(
                Encoding.UTF8.GetBytes(entity.Name)
            )
        )
    )
);
