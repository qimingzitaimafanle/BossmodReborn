namespace BossMod.Shadowbringers.Foray.Skirmish.MagitekScouts;

public enum OID : uint
{
    Boss = 0x33C5, // Reconnaissance slasher. The same OID also appears on an allied NPC.
    AirSupport = 0x33C6
}

public enum AID : uint
{
    Airstrike = 24990 // AirSupport->location, 4.0s cast, range 6 circle
}

sealed class Airstrike(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Airstrike, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        // The support unit itself is untargetable and is not the center of the blast.
        if (MagitekScouts.IsSupport(caster))
            base.OnCastStarted(caster, spell);
    }
}

sealed class MagitekScoutsStates : StateMachineBuilder
{
    public MagitekScoutsStates(MagitekScouts module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Airstrike>()
            .Raw.Update = () => !module.InEncounter(false);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u)]
public sealed class MagitekScouts(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static bool Scout(Actor actor) => actor.OID == (uint)OID.Boss && actor.NameID == 9595 && actor.FateID == 1721;

    private static bool Engaged(Actor actor) => Scout(actor) && !actor.IsAlly && actor.InCombat && actor.IsTargetable && !actor.IsDeadOrDestroyed;

    internal static bool IsSupport(Actor actor) => actor.OID == (uint)OID.AirSupport && actor.FateID == 1721 && !actor.IsAlly;

    internal bool InEncounter(bool pulling)
    {
        if (Raid.Player() is not { } pc)
            return false;

        var range = pulling ? 50f : 60f;
        foreach (var scout in Enemies((uint)OID.Boss))
            if (Engaged(scout) && pc.Position.InCircle(scout.Position, range))
                return true;

        // Allow a cast in progress to finish even after the last scout disappears.
        foreach (var helper in Enemies((uint)OID.AirSupport))
            if (IsSupport(helper) && helper.CastInfo is { } cast && cast.Action.ID == (uint)AID.Airstrike && pc.Position.InCircle(cast.LocXZ, range))
                return true;
        return false;
    }

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && Scout(PrimaryActor) && InEncounter(true);
    public override bool CheckReset() => !InEncounter(false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var scout in Enemies((uint)OID.Boss))
            if (Engaged(scout))
                Arena.Actor(scout);
    }
}
