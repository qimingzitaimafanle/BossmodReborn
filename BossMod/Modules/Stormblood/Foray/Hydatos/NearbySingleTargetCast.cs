namespace BossMod.Stormblood.Foray.Hydatos;

// Normal enemies fighting other groups can be visible alongside an NM.
abstract class NearbySingleTargetCast(BossModule module, uint oid, uint aid, string hint)
    : Components.SingleTargetCast(module, aid, hint, AIHints.PredictedDamageType.None)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && caster.OID == oid && Raid.FindSlot(spell.TargetID) is >= 0 and < PartyState.MaxPartySize)
        {
            Casters.Add(caster);
        }
    }
}
