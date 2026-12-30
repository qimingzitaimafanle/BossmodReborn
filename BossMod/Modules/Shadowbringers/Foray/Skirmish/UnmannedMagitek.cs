namespace BossMod.Shadowbringers.Foray.Skirmish.UnmannedMagitek;

public enum OID : uint
{
    Boss = 0x2F0C
}

public enum AID : uint
{
    AutoAttack = 21260,
    CermetScythe = 21240
}

// The Slasher only uses instant single-target attacks. Track its pack and nearby patrol casts.
sealed class UnmannedMagitekStates : BozjaSkirmishStates
{
    public UnmannedMagitekStates(BossModule module) : base(module)
    {
        SkirmishPhase();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1598u)]
public sealed class UnmannedMagitek(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1598, new(273.6f, 729.9f), [(uint)OID.Boss]);
