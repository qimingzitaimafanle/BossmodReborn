namespace BossMod.Stormblood.Foray.Pyros.Skoll;

public enum OID : uint
{
    Boss = 0x2488, // R6.75
    FirestoneGolem = 0x25A2, // R6.38
    CarrionGriffin = 0x25A3,
    Ice = 0x25A4,
    Helper = 0x25A5,
    StackHelper = 0x25A7
}

public enum AID : uint
{
    HardHead = 14039, // Golem->self, 3.0s
    Trounce = 14040, // Golem->self, 4.0s
    Freefall = 14042, // Griffin->location, 3.0s
    HeavenswardHowl = 14043, // Boss->self, 4.0s
    TheStormWithin = 14044, // Boss->self, 3.0s, visual
    TheStormWithout = 14045, // Boss->self, 3.0s, visual
    EclipticBite = 14046, // Boss->player, 3.0s
    EndlessFrost = 14047, // Boss->self, 4.0s
    HoarhoundHalo = 14048, // Boss->self, 3.0s, 5y knockback
    AncientGlacier = 14049, // Boss->self, 3.0s, visual
    ArcaneHowl = 14051, // Boss->self, 3.0s
    TheStormWithinAOE = 14053, // Helper->self, no cast, 10y
    TheStormWithoutAOE = 14054, // Helper->self, no cast, 10-40y
    AncientGlacierAOE = 14055, // Helper->location, 2.8s, 6y
    MockingHowl = 14056, // Helper->location, 2.3s, inflicts Ice Resistance Down
    MockingHowlStack = 14057, // StackHelper->player, 5.0s from icon, no visible cast in replay
    BallOfIce = 14058 // Ice->self, no cast
}

public enum IconID : uint
{
    Stack = 62
}

sealed class HardHead(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HardHead, new AOEShapeCone(16.38f, 60f.Degrees()));
sealed class Trounce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Trounce, new AOEShapeCone(46.38f, 30f.Degrees()));
sealed class Freefall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Freefall, 8f);
sealed class HeavenswardHowl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeavenswardHowl, new AOEShapeCone(14.75f, 60f.Degrees()));
// The helpers resolve at the end of the boss cast. Use the origin after Ecliptic Bite.
sealed class TheStormWithin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheStormWithin, 10f);
sealed class TheStormWithout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheStormWithout, new AOEShapeDonut(10f, 40f));
sealed class EclipticBite(BossModule module) : Components.SingleTargetCast(module, (uint)AID.EclipticBite, "Jump to target");
sealed class EndlessFrost(BossModule module) : Components.RaidwideCast(module, (uint)AID.EndlessFrost);
sealed class BallOfIce(BossModule module) : Components.Voidzone(module, 6f, static m => AliveActors(m, (uint)OID.Ice));
// No omen. The recorded knockback targets were out of view, so the swipe angle is approximate.
sealed class HoarhoundHalo(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HoarhoundHalo, new AOEShapeCone(26.75f, 45f.Degrees()));
sealed class HoarhoundHaloKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.HoarhoundHalo, 5f, shape: module.FindComponent<HoarhoundHalo>()!.Shape);
sealed class ArcaneHowl(BossModule module) : Components.CastHint(module, (uint)AID.ArcaneHowl, "Damage up");
sealed class AncientGlacier(BossModule module) : Components.CastHint(module, (uint)AID.AncientGlacier, "Watch for ground circles");
sealed class IceAOEs(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.AncientGlacierAOE, (uint)AID.MockingHowl], 6f);
sealed class Adds(BossModule module) : PyrosAdds(module, [(uint)OID.FirestoneGolem, (uint)OID.CarrionGriffin]);

sealed class MockingHowlStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Stack, (uint)AID.MockingHowlStack, 6f, 5d)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (Stacks.Count == 0 && actor.Type == ActorType.Player)
        {
            base.OnEventIcon(actor, iconID, targetID);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == StackAction && WorldState.Actors.Find(spell.TargetID) is { } target)
        {
            Stacks.Clear();
            AddStack(target, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == StackAction && !spell.EventHappened)
        {
            Stacks.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        // Receiving the effect without an earlier icon must not consume the next stack.
        if (Stacks.Count != 0)
        {
            base.OnEventCast(caster, spell);
        }
    }

    public override void Update()
    {
        // An icon can arrive without its helper's damage packet if the player leaves render range.
        if (Stacks.Count != 0 && (Stacks[0].Target.IsDeadOrDestroyed || WorldState.CurrentTime > Stacks[0].Activation.AddSeconds(1d)))
        {
            Stacks.Clear();
        }
    }
}

sealed class SkollStates : PyrosAddStates
{
    public SkollStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HardHead>()
            .ActivateOnEnter<Trounce>()
            .ActivateOnEnter<Freefall>()
            .ActivateOnEnter<HeavenswardHowl>()
            .ActivateOnEnter<TheStormWithin>()
            .ActivateOnEnter<TheStormWithout>()
            .ActivateOnEnter<EclipticBite>()
            .ActivateOnEnter<EndlessFrost>()
            .ActivateOnEnter<BallOfIce>()
            .ActivateOnEnter<HoarhoundHalo>()
            .ActivateOnEnter<HoarhoundHaloKnockback>()
            .ActivateOnEnter<ArcaneHowl>()
            .ActivateOnEnter<AncientGlacier>()
            .ActivateOnEnter<IceAOEs>()
            .ActivateOnEnter<Adds>()
            .ActivateOnEnter<MockingHowlStack>();

        LingeringCasts(4f)
            .ActivateOnEnter<HardHead>()
            .ActivateOnEnter<Trounce>()
            .ActivateOnEnter<Freefall>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1403, SortOrder = 17)]
public sealed class Skoll(WorldState ws, Actor primary) : PyrosNM(ws, primary);
