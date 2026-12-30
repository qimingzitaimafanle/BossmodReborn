namespace BossMod.Shadowbringers.Foray.Skirmish.LovroRematch;

public enum OID : uint
{
    Boss = 0x33A1
}

public enum AID : uint
{
    Veraero = 24941,
    Verthunder = 24942,
    Puncture = 24943,
    CrimsonCataclysm = 24935,
    WhiteManaWave = 24985,
    BlackManaWave = 24986,
    Jolt = 24938
}

// These mana orbs cast lines and rings, unlike the bursts in skirmish 1731.
sealed class Veraero(BossModule module) : SkirmishAOE(module, (uint)AID.Veraero, new AOEShapeCircle(5f));
sealed class Verthunder(BossModule module) : SkirmishAOE(module, (uint)AID.Verthunder, new AOEShapeCircle(5f));
sealed class Puncture(BossModule module) : SkirmishAOE(module, (uint)AID.Puncture, new AOEShapeCircle(5f));
sealed class CrimsonCataclysm(BossModule module) : SkirmishAOE(module, (uint)AID.CrimsonCataclysm, new AOEShapeCircle(15f));
sealed class WhiteManaWave(BossModule module) : SkirmishAOE(module, (uint)AID.WhiteManaWave, new AOEShapeRect(40f, 2f));
sealed class BlackManaWave(BossModule module) : SkirmishAOE(module, (uint)AID.BlackManaWave, new AOEShapeDonut(10f, 20f));
sealed class Jolt(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Jolt, "Jolt");

sealed class LovroRematchStates : BozjaSkirmishStates
{
    public LovroRematchStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<Lovro.Prey>()
            .ActivateOnEnter<Veraero>()
            .ActivateOnEnter<Verthunder>()
            .ActivateOnEnter<Puncture>()
            .ActivateOnEnter<CrimsonCataclysm>()
            .ActivateOnEnter<WhiteManaWave>()
            .ActivateOnEnter<BlackManaWave>()
            .ActivateOnEnter<Jolt>()
            .ActivateOnEnter<AirRaidLarge>()
            .ActivateOnEnter<AirRaidSmall>()
            .ActivateOnEnter<AirRaidMedium>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1741u)]
public sealed class LovroRematch(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1741, new(-345.1f, -552.8f), [(uint)OID.Boss]);
