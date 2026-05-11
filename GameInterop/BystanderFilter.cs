using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace PrettyFly.GameInterop;

public sealed unsafe class BystanderFilter(Configuration.Configuration config)
{
    // Caller passes Character pointers for an event where the local player is neither source nor target.
    public bool ShouldSuppress(Character* source, Character* target)
    {
        if (!AnyFilterEnabled()) return false;
        if (config.FilterAllBystanders) return true;

        var src = Classify(source);
        var tgt = Classify(target);

        return (src, tgt) switch
        {
            (ActorKind.Npc, ActorKind.Npc) => config.FilterNpcToNpc,
            (ActorKind.PartyPlayer, ActorKind.Npc) => config.FilterPartyToNpc,
            (ActorKind.OtherPlayer, ActorKind.Npc) => config.FilterOtherPlayersToNpc,
            (ActorKind.OtherPlayer, ActorKind.OtherPlayer)
                or (ActorKind.OtherPlayer, ActorKind.PartyPlayer)
                or (ActorKind.PartyPlayer, ActorKind.OtherPlayer)
                or (ActorKind.PartyPlayer, ActorKind.PartyPlayer)
                => config.FilterOtherPlayersToOtherPlayers,
            _ => false
        };
    }

    private bool AnyFilterEnabled()
    {
        return config.FilterAllBystanders
               || config.FilterNpcToNpc
               || config.FilterPartyToNpc
               || config.FilterOtherPlayersToNpc
               || config.FilterOtherPlayersToOtherPlayers;
    }

    private static ActorKind Classify(Character* c)
    {
        if (c == null) return ActorKind.Unknown;
        if (c->GameObject.ObjectKind != ObjectKind.Pc) return ActorKind.Npc;
        return c->IsPartyMember ? ActorKind.PartyPlayer : ActorKind.OtherPlayer;
    }

    private enum ActorKind
    {
        Unknown,
        Npc,
        PartyPlayer,
        OtherPlayer
    }
}