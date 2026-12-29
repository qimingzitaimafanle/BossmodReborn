namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN3QueensGuard;

sealed class TurretsTour(BossModule module) : NormalTurretsTour(module, (uint)OID.AutomaticTurret, (uint)AID.TurretsTourFirst, (uint)AID.TurretsTourRest1, (uint)AID.TurretsTourRest2)
{
    public override void OnActorUntargetable(Actor actor)
    {
        if (actor.OID == (uint)OID.QueensGunner)
        {
            Reset();
        }
    }
}
