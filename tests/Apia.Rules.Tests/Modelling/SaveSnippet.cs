namespace Apia.Rules.Tests.Modelling;

/// <summary>A snippet with a use case that saves the changed post, followed by further code.</summary>
public sealed class SaveSnippet(string changedPost, string furtherCode) : ISnippet
{
    /// <summary>A snippet of a use case that saves the changed post.</summary>
    public SaveSnippet(string changedPost) : this(changedPost, string.Empty) { }

    public string Code() =>
        $$"""
        using System;
        using System.Collections.Generic;
        using System.Collections.Immutable;
        using System.Linq;
        using System.Threading.Tasks;
        using Apia.Memory.Branch;

        namespace Apia.Memory.Branch
        {
            public interface IBranch { Task Save<T>(T entity); }
        }

        public sealed record Post(
            Guid PostId = default,
            string Title = "",
            int Likes = 0,
            decimal? Rating = null,
            bool Hidden = false,
            DateTime Due = default
        )
        {
            public IReadOnlyList<string> LikedBy { get; init; } = [];
            public ImmutableDictionary<string, int> Votes { get; init; } = ImmutableDictionary<string, int>.Empty;
        }

        public sealed class PostLiking(IBranch branch)
        {
            public Task Run(Post post, string title) => branch.Save({{changedPost}});
        }

        {{furtherCode}}
        """;
}
