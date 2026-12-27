namespace BossMod.Stormblood.Foray.Pagos.CopycatCassie;

public enum OID : uint
{
    Boss = 0x23C7, // R6.875
    IceCream = 0x23C8,
    IceField = 0x23C9,
    Anila = 0x23D7, // R2.16
    FoulApa = 0x23D8 // R3.6
}

public enum AID : uint
{
    Griplash = 11800,
    ExtensibleTendrils = 11801, // cast rotation already includes the 45-degree offset
    Inhale = 11802, // range 40+R, attracts and stuns
    RaveningMaw = 11803, // range 5+R, follows Inhale
    MiasmicBreath = 11804, // visual only
    IceCream = 11806, // IceCream->location, 6s cast
    BasicVomit = 11807,
    ChillingVapor = 11808,
    Pulp = 11809, // player-targeted circle
    FreezingVapor = 11812,
    AncientAero = 11861, // Anila->self, interruptible
    WaterIII = 11862 // FoulApa->location, interruptible
}

sealed class Griplash(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Griplash);
sealed class ExtensibleTendrils(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExtensibleTendrils, new AOEShapeCross(32f, 3.5f));
sealed class Inhale(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Inhale, new AOEShapeCone(46.875f, 30f.Degrees()));
sealed class InhalePull(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Inhale, 40f, shape: new AOEShapeCone(46.875f, 30f.Degrees()), kind: Kind.TowardsOrigin);

sealed class RaveningMaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RaveningMaw, new AOEShapeCone(11.875f, 60f.Degrees()))
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Inhale)
        {
            // The bite has only a 1.5s cast. Show the wider cone as soon as the pull resolves.
            Casters.Clear();
            Casters.Add(new(Shape, caster.Position, spell.Rotation, WorldState.FutureTime(3.6d), actorID: caster.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor)
        {
            Casters.Clear();
        }
        base.OnCastStarted(caster, spell);
    }

    public override void Update()
    {
        if (Casters.Count != 0 && Casters[0].Activation < WorldState.CurrentTime && Module.PrimaryActor.CastInfo == null)
        {
            Casters.Clear();
        }
    }
}

sealed class MiasmicBreath(BossModule module) : Components.CastHint(module, (uint)AID.MiasmicBreath, "Miasmic Breath", true);
sealed class IceCream(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IceCream, 30f);
sealed class BasicVomit(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BasicVomit, new AOEShapeCone(36.875f, 60f.Degrees()));
sealed class Vapor(BossModule module) : PagosRaidwide(module, 40f, [(uint)AID.ChillingVapor, (uint)AID.FreezingVapor]);
sealed class Pulp(BossModule module) : TargetedCircle(module, (uint)AID.Pulp, 6f, "Pulp");
sealed class AncientAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientAero, new AOEShapeRect(42.16f, 4f));
sealed class WaterIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WaterIII, 8f);
sealed class InterruptAero(BossModule module) : Components.CastInterruptHint(module, (uint)AID.AncientAero, showNameInHint: true);
sealed class InterruptWater(BossModule module) : Components.CastInterruptHint(module, (uint)AID.WaterIII, showNameInHint: true);

sealed class CopycatCassieStates : PagosStates
{
    public CopycatCassieStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Griplash>()
            .ActivateOnEnter<ExtensibleTendrils>()
            .ActivateOnEnter<Inhale>()
            .ActivateOnEnter<InhalePull>()
            .ActivateOnEnter<RaveningMaw>()
            .ActivateOnEnter<MiasmicBreath>()
            .ActivateOnEnter<IceCream>()
            .ActivateOnEnter<BasicVomit>()
            .ActivateOnEnter<Vapor>()
            .ActivateOnEnter<Pulp>()
            .ActivateOnEnter<AncientAero>()
            .ActivateOnEnter<WaterIII>()
            .ActivateOnEnter<InterruptAero>()
            .ActivateOnEnter<InterruptWater>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1365, SortOrder = 16)]
public sealed class CopycatCassie(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Anila, (uint)OID.FoulApa);
