namespace BossMod.Stormblood.Foray.Pyros.Lesath;

public enum OID : uint
{
    Boss = 0x2483, // R3.6
    Helper = 0x25A0,
    BirdEater = 0x24F4 // R2.4, non-FATE
}

public enum AID : uint
{
    FlyingPress = 13875, // Boss->location, 2.0s, 50y knockback 18
    MoltenSilkDonut = 13876, // Boss->self, 2.8s
    MoltenSilkFront = 13877, // Boss->self, 2.8s
    MoltenSilkRear = 13878, // Boss->self, 2.8s
    Magma = 13881, // Helper->location, 9.0s
    DeadlyThrust = 13912, // BirdEater->self, 3.0s, 10+R, poison
    Silkscreen = 14035 // BirdEater->self, 3.0s, 15+R width 4
}

sealed class MoltenSilkDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MoltenSilkDonut, new AOEShapeDonut(5f, 10f));
// The cast rotation already includes the turn for the rear version.
sealed class MoltenSilkCone(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.MoltenSilkFront, (uint)AID.MoltenSilkRear], new AOEShapeCone(11.6f, 135f.Degrees()));
sealed class Magma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Magma, 8f);
sealed class FlyingPress(BossModule module) : Components.RaidwideCast(module, (uint)AID.FlyingPress, "Raidwide + knockback away from landing point");
// No omen for Deadly Thrust. Stationary players were hit at 43.65 degrees off-axis and safe at 46.94.
sealed class DeadlyThrust(BossModule module) : TriggerAOE(module, (uint)OID.BirdEater, (uint)AID.DeadlyThrust, new AOEShapeCone(12.4f, 45f.Degrees()));
sealed class Silkscreen(BossModule module) : TriggerAOE(module, (uint)OID.BirdEater, (uint)AID.Silkscreen, new AOEShapeRect(17.4f, 2f));
sealed class BirdEaters(BossModule module) : AvoidPulls(module, (uint)OID.BirdEater, "bird eaters");

sealed class FlyingPressKB(BossModule module) : KnockbackIntoCircles(module, (uint)AID.FlyingPress, 18f, 50f, 8f)
{
    private readonly Magma _magma = module.FindComponent<Magma>()!;

    protected override void CollectHazards(List<WPos> centers)
    {
        foreach (ref readonly var aoe in _magma.ActiveCasters)
        {
            centers.Add(aoe.Origin);
        }
    }
}

sealed class LesathStates : StateMachineBuilder
{
    public LesathStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MoltenSilkDonut>()
            .ActivateOnEnter<MoltenSilkCone>()
            .ActivateOnEnter<Magma>()
            .ActivateOnEnter<FlyingPress>()
            .ActivateOnEnter<FlyingPressKB>()
            .ActivateOnEnter<DeadlyThrust>()
            .ActivateOnEnter<Silkscreen>()
            .ActivateOnEnter<BirdEaters>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1395, SortOrder = 8)]
public sealed class Lesath(WorldState ws, Actor primary) : PyrosNM(ws, primary);
