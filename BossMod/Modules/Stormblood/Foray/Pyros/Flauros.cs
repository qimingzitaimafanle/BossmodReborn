namespace BossMod.Stormblood.Foray.Pyros.Flauros;

public enum OID : uint
{
    Boss = 0x248E // R4.2
}

public enum AID : uint
{
    CrackleHiss = 13405, // Boss->self, 4.0s
    ElectricBurst = 13406, // Boss->self, 4.0s
    Electrification = 13407, // Boss->player, 5.0s, stack marker 93
    SpikeFlail = 13408, // Boss->self, 3.0s, rear cone
    WildCharge = 13409, // Boss->self, 3.0s, 12y forward knockback
    ErraticBlaster = 13410, // Boss->self, 4.0s, gaze sets HP to 1
    CriticalRip = 13411 // Boss->player, 4.0s
}

sealed class CrackleHiss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrackleHiss, new AOEShapeCone(29.2f, 60f.Degrees()));
sealed class ElectricBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.ElectricBurst);
sealed class Electrification(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Electrification, 5f);
sealed class SpikeFlail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpikeFlail, new AOEShapeCone(29.2f, 30f.Degrees()));
sealed class WildCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WildCharge, new AOEShapeRect(34.2f, 5f));
sealed class WildChargeKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.WildCharge, 12f, shape: new AOEShapeRect(34.2f, 5f), kind: Kind.DirForward);
sealed class ErraticBlaster(BossModule module) : Components.CastGaze(module, (uint)AID.ErraticBlaster, range: 40f);
sealed class CriticalRip(BossModule module) : Components.SingleTargetCast(module, (uint)AID.CriticalRip);

sealed class FlaurosStates : StateMachineBuilder
{
    public FlaurosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrackleHiss>()
            .ActivateOnEnter<ElectricBurst>()
            .ActivateOnEnter<Electrification>()
            .ActivateOnEnter<SpikeFlail>()
            .ActivateOnEnter<WildCharge>()
            .ActivateOnEnter<WildChargeKB>()
            .ActivateOnEnter<ErraticBlaster>()
            .ActivateOnEnter<CriticalRip>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1389, SortOrder = 2)]
public sealed class Flauros(WorldState ws, Actor primary) : PyrosNM(ws, primary);
