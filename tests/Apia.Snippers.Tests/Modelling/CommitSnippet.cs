namespace Apia.Snippers.Tests.Modelling;

/// <summary>Snippet with a method that contains the given statements, and the commit they await.</summary>
public sealed class CommitSnippet(string statements) : ISnippet
{
    public string Code() =>
        $$"""
        using System;
        using System.Threading.Tasks;
        using Apia.Memory.Branch.Commit;
        using OneOf;

        namespace OneOf
        {
            public sealed record OneOf<T0, T1>(object Value)
            {
                public void Switch(Action<T0> first, Action<T1> second) { }
            }
        }

        namespace Apia.Memory.Branch.Commit
        {
            public sealed record Committed;
            public sealed record Stale;
        }

        public sealed record Post;

        public static class Chaining
        {
            public static Task<T> Then<T>(this Task done, Func<Task<T>> next) => next();
        }

        public sealed class Snippet
        {
            public async Task Answer() { {{statements}} }
            private static Task<OneOf<Committed, Stale>> Commit() => throw new Exception();
            private static Task<OneOf<Committed, Post>> CommitOr(Post answer) => throw new Exception();
            private static Task<OneOf<Post, Stale>> Run(Func<Task>? work = null) => throw new Exception();
            private static Task Save() => throw new Exception();
        }
        """;
}
