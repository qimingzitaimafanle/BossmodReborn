namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN3QueensGuard;

sealed class AboveBoard(BossModule module) : NormalAboveBoard(module, (uint)OID.AetherialBolt, (uint)OID.AetherialBurst, 14d,
    (uint)AID.Bombslinger, (uint)AID.ReversalOfForces, (uint)AID.ReversalOfForcesExtra, (uint)AID.AboveBoard, (uint)AID.LotsCastBigLong, (uint)AID.LotsCastSmallLong)
{
    public override void OnActorUntargetable(Actor actor)
    {
        if (actor.OID == (uint)OID.QueensWarrior)
        {
            Reset();
        }
    }
}
