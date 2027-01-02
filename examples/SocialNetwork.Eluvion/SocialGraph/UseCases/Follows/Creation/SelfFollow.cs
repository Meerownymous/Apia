using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>Unacceptable if members want to follow themselves.</summary>
public sealed class SelfFollow()
    : CraftEnvelope<FollowCreation.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<FollowCreation.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => wish.FollowerId == wish.FollowedId,
            _ => new Unacceptable("A member follows others.")
        )
    );
