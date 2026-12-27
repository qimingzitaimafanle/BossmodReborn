namespace BossMod.Stormblood.Foray.Pyros.Iris;

public enum OID : uint
{
    Boss = 0x2492, // R6
    Tear = 0x258F, // R2.4
    RainbowDrop = 0x2590,
    NorthernSwallow = 0x24FA // R2, non-FATE
}

public enum AID : uint
{
    Hydrocannon = 13650, // Boss->self, 3.0s
    ElectricSwipe = 13651, // Boss->self, 2.5s
    Immersion = 13652, // Boss->self, 3.0s
    ElectricWhorl = 13653, // Boss->self, 4.0s, paralysis
    Hydrowave = 13654, // Boss->adds, 3.0s, orders adds to attack
    Hydroburst = 13655, // Tear->self, 2.0s
    LightningBolt = 13656, // RainbowDrop->target, 2.0s, variable length
    BodySlam = 13657, // Boss->location, 4.0s
    SwallowHydrocannon = 13921 // NorthernSwallow->self, 3.0s, type 12
}

sealed class Hydrocannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Hydrocannon, new AOEShapeRect(28f, 3f));
sealed class ElectricSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricSwipe, new AOEShapeCone(23f, 30f.Degrees()));
sealed class Immersion(BossModule module) : Components.RaidwideCast(module, (uint)AID.Immersion);
// Cast type 2, but targets at 7.6y were safe and targets at 8y were hit. The inner edge is approximate.
sealed class ElectricWhorl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricWhorl, new AOEShapeDonut(8f, 60f));
sealed class Hydrowave(BossModule module) : Components.CastHint(module, (uint)AID.Hydrowave, "Watch for charges and exploding tears");
sealed class Hydroburst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Hydroburst, 10.4f);
sealed class LightningBolt(BossModule module) : Components.ChargeAOEs(module, (uint)AID.LightningBolt, 2f);
sealed class BodySlam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BodySlam, 10f);

sealed class SwallowHydrocannon(BossModule module) : TriggerAOE(module, (uint)OID.NorthernSwallow, (uint)AID.SwallowHydrocannon, new AOEShapeRect(15f, 3f));

sealed class IrisStates : StateMachineBuilder
{
    public IrisStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Hydrocannon>()
            .ActivateOnEnter<ElectricSwipe>()
            .ActivateOnEnter<Immersion>()
            .ActivateOnEnter<ElectricWhorl>()
            .ActivateOnEnter<Hydrowave>()
            .ActivateOnEnter<Hydroburst>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<BodySlam>()
            .ActivateOnEnter<SwallowHydrocannon>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1397, SortOrder = 10)]
public sealed class Iris(WorldState ws, Actor primary) : PyrosNM(ws, primary);
