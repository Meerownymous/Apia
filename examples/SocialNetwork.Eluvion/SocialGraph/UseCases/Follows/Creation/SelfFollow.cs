using Eluvion.Craft;
using OneOf;
using OneOf.Types;
using Replycate;
using Tonga;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>Unacceptable if members want to follow themselves.</summary>
public sealed class SelfFollow()
    : CraftEnvelope<FollowCreation.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<FollowCreation.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => wish.FollowerId == wish.FollowedId,
            _ => new Unacceptable("A member follows others.")
        )
    );
