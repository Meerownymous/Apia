using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using SocialNetwork.SocialGraph.UseCases.Follows;
using Tonga;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.Creation;

/// <summary>Conflict if the member already follows the other one.</summary>
public sealed class FollowedBefore(IBranch branch)
    : CraftEnvelope<FollowCreation.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<FollowCreation.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish =>
                branch.Entities<Follow>()
                    .Entity(
                        new WishedFollowIdentity()
                            .Of(wish)
                    ).Match(follow => true, _ => false),
            _ => new Conflict("You already follow this member.")
        )
    );
