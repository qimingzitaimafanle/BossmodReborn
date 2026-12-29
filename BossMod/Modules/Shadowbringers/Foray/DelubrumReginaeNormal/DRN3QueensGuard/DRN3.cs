namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN3QueensGuard;

sealed class OptimalPlaySword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OptimalPlaySword, 10f);
sealed class OptimalPlayShield(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OptimalPlayShield, new AOEShapeDonut(5f, 60f));
sealed class BloodAndBoneQueenShotUnseen(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.BloodAndBoneKnight, (uint)AID.BloodAndBoneSoldier, (uint)AID.BloodAndBoneWarrior, (uint)AID.QueensShotUnseen]);
sealed class RapidSeverShotInTheDark(BossModule module) : Components.SingleTargetCasts(module, [(uint)AID.RapidSeverKnight, (uint)AID.RapidSeverSoldier, (uint)AID.RapidSeverWarrior, (uint)AID.ShotInTheDark]);
sealed class Enrages(BossModule module) : Components.CastHints(module, [(uint)AID.BloodAndBoneKnightEnrage, (uint)AID.BloodAndBoneSoldierEnrage, (uint)AID.BloodAndBoneWarriorEnrage, (uint)AID.QueensShotEnrage], "Enrage!", true);

sealed class PawnOff(BossModule module) : NormalPawnOff(module, (uint)OID.SoldierAvatar, (uint)OID.QueensSoldier, (uint)AID.SecretsRevealedExtra, (uint)AID.PawnOffReal, (uint)AID.PawnOffFake);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "The Combat Reborn Team (Malediktus, LTS)", PrimaryActorOID = (uint)OID.QueensKnight, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 760, NameID = 9838)]
public sealed class DRN3QueensGuard(WorldState ws, Actor primary) : QueensGuard(ws, primary)
{
    private static readonly uint[] guards = [(uint)OID.QueensKnight, (uint)OID.QueensWarrior, (uint)OID.QueensSoldier, (uint)OID.QueensGunner];

    // The active guard need not be the knight, especially when joining mid-fight.
    protected override bool CheckPull() => IsAnyActorInCombat(guards);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var oid in guards)
        {
            Arena.Actors(Enemies(oid));
        }
    }
}
