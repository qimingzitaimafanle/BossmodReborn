namespace BossMod.Shadowbringers.Foray.Skirmish.YamatsumiReturns;

public enum OID : uint
{
    Boss = 0x32FF,
    Shikigami = 0x3300,
    Koja = 0x3301,
    Mystic = 0x335E
}

public enum AID : uint
{
    Wheel = 24677,
    Wings = 24678,
    Gravity = 24679,
    Needles = 24681,
    EarDrop = 24682
}

sealed class Wheel(BossModule module) : SkirmishAOE(module, (uint)AID.Wheel, new AOEShapeCircle(12f));
sealed class Wings(BossModule module) : SkirmishAOE(module, (uint)AID.Wings, new AOEShapeCone(40f, 30f.Degrees()));
sealed class Gravity(BossModule module) : SkirmishAOE(module, (uint)AID.Gravity, new AOEShapeCircle(6f));
sealed class Needles(BossModule module) : SkirmishAOE(module, (uint)AID.Needles, new AOEShapeRect(8f, 1.5f));
sealed class EarDrop(BossModule module) : SkirmishAOE(module, (uint)AID.EarDrop, new AOEShapeCone(5f, 60f.Degrees()));

sealed class YamatsumiReturnsStates : BozjaSkirmishStates
{
    public YamatsumiReturnsStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<Wheel>()
            .ActivateOnEnter<Wings>()
            .ActivateOnEnter<Gravity>()
            .ActivateOnEnter<Needles>()
            .ActivateOnEnter<EarDrop>();
    }
}

public abstract class YamatsumiReturnsSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1736, new(199.6f, -357.9f), [(uint)OID.Boss, (uint)OID.Shikigami, (uint)OID.Koja, (uint)OID.Mystic]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1736u)]
public sealed class YamatsumiReturns(WorldState ws, Actor primary) : YamatsumiReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1736u,
    PrimaryActorOID = (uint)OID.Shikigami, StatesType = typeof(YamatsumiReturnsStates))]
public sealed class Shikigami(WorldState ws, Actor primary) : YamatsumiReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1736u,
    PrimaryActorOID = (uint)OID.Koja, StatesType = typeof(YamatsumiReturnsStates))]
public sealed class Koja(WorldState ws, Actor primary) : YamatsumiReturnsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1736u,
    PrimaryActorOID = (uint)OID.Mystic, StatesType = typeof(YamatsumiReturnsStates))]
public sealed class Mystic(WorldState ws, Actor primary) : YamatsumiReturnsSkirmish(ws, primary);
