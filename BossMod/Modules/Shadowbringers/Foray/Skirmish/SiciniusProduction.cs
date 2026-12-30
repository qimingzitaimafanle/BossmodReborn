namespace BossMod.Shadowbringers.Foray.Skirmish.SiciniusProduction;

public enum OID : uint
{
    Boss = 0x338D,
    Slasher = 0x338C
}

public enum AID : uint
{
    Alarm = 24874,
    DrillCannons = 24875,
    Discharge = 24876,
    Overload = 24877
}

sealed class Alarm(BossModule module) : SkirmishAOE(module, (uint)AID.Alarm, new AOEShapeCircle(4f));
sealed class DrillCannons(BossModule module) : SkirmishAOE(module, (uint)AID.DrillCannons, new AOEShapeRect(30f, 2.5f));
sealed class Discharge(BossModule module) : SkirmishAOE(module, (uint)AID.Discharge, new AOEShapeCircle(4f));
sealed class Overload(BossModule module) : SkirmishAOE(module, (uint)AID.Overload, new AOEShapeCone(8f, 60f.Degrees()));

sealed class SiciniusProductionStates : BozjaSkirmishStates
{
    public SiciniusProductionStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<Alarm>()
            .ActivateOnEnter<DrillCannons>()
            .ActivateOnEnter<Discharge>()
            .ActivateOnEnter<Overload>()
            .ActivateOnEnter<AirRaidLarge>()
            .ActivateOnEnter<AirRaidSmall>()
            .ActivateOnEnter<AirRaidMedium>();
    }
}

public abstract class SiciniusProductionSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1742, new(-467.9f, -395.2f), [(uint)OID.Boss, (uint)OID.Slasher]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1742u)]
public sealed class SiciniusProduction(WorldState ws, Actor primary) : SiciniusProductionSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1742u,
    PrimaryActorOID = (uint)OID.Slasher, StatesType = typeof(SiciniusProductionStates))]
public sealed class Slasher(WorldState ws, Actor primary) : SiciniusProductionSkirmish(ws, primary);
