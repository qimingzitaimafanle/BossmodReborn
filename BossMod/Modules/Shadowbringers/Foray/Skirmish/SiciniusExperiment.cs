namespace BossMod.Shadowbringers.Foray.Skirmish.SiciniusExperiment;

public enum OID : uint
{
    Boss = 0x2F9D
}

public enum AID : uint
{
    GrandSword = 21565
}

sealed class GrandSword(BossModule module) : SkirmishAOE(module, (uint)AID.GrandSword, new AOEShapeCone(6f, 60f.Degrees()));

sealed class SiciniusExperimentStates : BozjaSkirmishStates
{
    public SiciniusExperimentStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<GrandSword>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1628u)]
public sealed class SiciniusExperiment(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1628, new(-384f, 369.6f), [(uint)OID.Boss]);
