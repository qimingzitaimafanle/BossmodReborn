namespace BossMod.Shadowbringers.Foray.Skirmish.Clarricie;

public enum OID : uint
{
    Boss = 0x339A,
    Lyuba = 0x33CA
}

public enum AID : uint
{
    TrunkTawse = 24660, // Lyuba->self, 4.0s cast, range 27 120-degree cone
    AncientStone = 25012, // Lyuba->location, 3.0s cast, range 5 circle
    BloodCyclone = 25052, // Boss->self, 3.0s cast, range 5 circle
    LastEffort = 25029 // Boss->Lyuba, 4.0s cast, interruptible
}

abstract class SkirmishAOE(BossModule module, AID aid, OID source, AOEShape shape) : Components.SimpleAOEs(module, (uint)aid, shape)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)source && caster.FateID == 1734 && !caster.IsAlly)
            base.OnCastStarted(caster, spell);
    }
}

sealed class TrunkTawse(BossModule module) : SkirmishAOE(module, AID.TrunkTawse, OID.Lyuba, new AOEShapeCone(27f, 60f.Degrees()));
sealed class AncientStone(BossModule module) : SkirmishAOE(module, AID.AncientStone, OID.Lyuba, new AOEShapeCircle(5f));
sealed class BloodCyclone(BossModule module) : SkirmishAOE(module, AID.BloodCyclone, OID.Boss, new AOEShapeCircle(5f));

sealed class LastEffort(BossModule module) : Components.CastInterruptHint(module, (uint)AID.LastEffort, showNameInHint: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Interruptible)
            base.OnCastStarted(caster, spell);
    }
}

sealed class ClarricieStates : StateMachineBuilder
{
    public ClarricieStates(Clarricie module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TrunkTawse>()
            .ActivateOnEnter<AncientStone>()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<LastEffort>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed && !module.InEncounter(false);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1734u)]
public sealed class Clarricie(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly WPos _center = new(-345.09f, -552.77f);

    private static bool Engaged(Actor actor) => actor.FateID == 1734 && !actor.IsAlly && !actor.IsDeadOrDestroyed && actor.IsTargetable && actor.InCombat;

    internal bool InEncounter(bool pulling)
    {
        if (Raid.Player()?.Position.InCircle(_center, pulling ? 50f : 60f) != true)
            return false;

        // Lyuba can still be fighting after Clarricie withdraws.
        if (Engaged(PrimaryActor))
            return true;
        foreach (var beast in Enemies((uint)OID.Lyuba))
            if (Engaged(beast))
                return true;
        return false;
    }

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1734 && !PrimaryActor.IsAlly && InEncounter(true);
    public override bool CheckReset() => !InEncounter(false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (Engaged(PrimaryActor))
            Arena.Actor(PrimaryActor);
        foreach (var beast in Enemies((uint)OID.Lyuba))
            if (Engaged(beast))
                Arena.Actor(beast);
    }
}
