using Apia.Memory.Branch.Commit;
using Apia.Tests.Entities;
using Apia.Tests.Storing;

namespace Apia.Tests.Postgres;

/// <summary>The given commit, which refuses every write that saves the post.</summary>
public sealed class PostRefusingCommit(ICommit inner, Guid postId)
    : CommitEnvelope(staged =>
        staged.Changes(new WriteRefusingStores())
            .Writes()
            .Contains(
                new Changed(typeof(Post), postId)
            )
                ? throw new InvalidOperationException($"The post {postId} is refused.")
                : inner.Write(staged)
    );
