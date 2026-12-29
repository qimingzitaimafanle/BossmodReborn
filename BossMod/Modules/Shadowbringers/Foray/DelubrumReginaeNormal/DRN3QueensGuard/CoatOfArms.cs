namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN3QueensGuard;

sealed class CoatOfArms(BossModule module) : Components.DirectionalParry(module, [(uint)OID.AetherialWard])
{
    public override void OnActorDeath(Actor actor) => ActorStates.Remove(actor.InstanceID);
    public override void OnActorDestroyed(Actor actor) => ActorStates.Remove(actor.InstanceID);

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && spell.Action.ID is (uint)AID.CoatOfArmsFB or (uint)AID.CoatOfArmsLR)
        {
            PredictParrySide(caster.InstanceID, Side.None);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var sides = spell.Action.ID switch
        {
            (uint)AID.CoatOfArmsFB => Side.Front | Side.Back,
            (uint)AID.CoatOfArmsLR => Side.Left | Side.Right,
            _ => Side.None
        };
        if (sides != Side.None)
        {
            PredictParrySide(caster.InstanceID, sides);
        }
    }
}
