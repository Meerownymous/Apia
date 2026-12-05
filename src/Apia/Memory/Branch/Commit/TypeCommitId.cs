using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>The id a <see cref="TypeCommit"/> is stored under: the record of its type it was written to.</summary>
public sealed class TypeCommitId : IIdentity<TypeCommit>
{
    public Guid Of(TypeCommit entity) => entity.Id;
}
