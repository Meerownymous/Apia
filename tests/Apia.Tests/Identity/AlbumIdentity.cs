using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of an album, which is its AlbumId.</summary>
public sealed class AlbumIdentity() : IdentityEnvelope<Album>(album => album.AlbumId);
