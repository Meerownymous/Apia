using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of an album: its AlbumId.</summary>
public sealed class AlbumIdentity() : IdentityEnvelope<Album>(album => album.AlbumId);
