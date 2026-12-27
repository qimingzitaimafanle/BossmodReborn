namespace BossMod.Stormblood.Foray.Pyros.Aetolus;

public enum OID : uint
{
    Boss = 0x248F, // R4
    Thunderhead = 0x259C
}

public enum AID : uint
{
    LightningBolt = 13836, // Thunderhead->self, 5.0s
    AeroBlast = 13839, // Boss->self, 4.0s
    Flamespitter = 13840, // Boss->self, 4.0s
    TailSwipe = 13841, // Boss->self, 2.5s
    MoldyGale = 13842, // Boss->self, 3.0s
    Levinspitter = 13843 // Boss->player, 8.0s, stack marker 100
}

sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 8f);
sealed class AeroBlast(BossModule module) : Components.RaidwideCast(module, (uint)AID.AeroBlast);
sealed class Flamespitter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Flamespitter, new AOEShapeCone(10f, 60f.Degrees()));
sealed class TailSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSwipe, new AOEShapeCone(16f, 45f.Degrees()));
sealed class MoldyGale(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MoldyGale, new AOEShapeRect(44f, 2.5f));
sealed class Levinspitter(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Levinspitter, 6f);

sealed class AetolusStates : PyrosAddStates
{
    public AetolusStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<AeroBlast>()
            .ActivateOnEnter<Flamespitter>()
            .ActivateOnEnter<TailSwipe>()
            .ActivateOnEnter<MoldyGale>()
            .ActivateOnEnter<Levinspitter>();

        LingeringCasts(5f)
            .ActivateOnEnter<LightningBolt>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1394, SortOrder = 7)]
public sealed class Aetolus(WorldState ws, Actor primary) : PyrosNM(ws, primary);
