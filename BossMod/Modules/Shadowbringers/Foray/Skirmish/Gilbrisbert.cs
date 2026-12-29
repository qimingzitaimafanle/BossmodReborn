namespace BossMod.Shadowbringers.Foray.Skirmish.Gilbrisbert;

public enum OID : uint
{
    Boss = 0x3374,
    Archaeodemon = 0x3375
}

public enum AID : uint
{
    Lifeless = 25055,
    DarkHoly = 25056,
    MagitekLaser = 24417,
    AirstrikeLarge = 24703,
    AirstrikeSmall = 24704
}

// The puppeteer's three short elemental spells hit single targets. Both
// summoned attacks come from the archaeodemons, often in parallel.
sealed class Lifeless(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lifeless, new AOEShapeCone(30f, 45f.Degrees()));
sealed class DarkHoly(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkHoly, 8f);

// A nearby patrol can fire through the skirmish even though it has no FATE ID.
sealed class MagitekLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekLaser, new AOEShapeRect(38f, 3f));

// The neighboring bombardment can overlap the east edge of the skirmish.
// Keep casts so moving into range during the telegraph still exposes them.
abstract class Airstrike(BossModule module, AID aid, float radius) : Components.SimpleAOEs(module, (uint)aid, radius)
{
    // The pathfinding square can lag the player's position by up to 5y.
    private readonly float _reach = AIHints.DefaultBounds.Radius + 5f + radius;
    private readonly List<AOEInstance> _nearby = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _nearby.Clear();
        foreach (ref readonly var aoe in base.ActiveAOEs(slot, actor))
            if (aoe.Origin.InSquare(actor.Position, _reach))
                _nearby.Add(aoe);
        return CollectionsMarshal.AsSpan(_nearby);
    }
}

sealed class AirstrikeLarge(BossModule module) : Airstrike(module, AID.AirstrikeLarge, 10f);
sealed class AirstrikeSmall(BossModule module) : Airstrike(module, AID.AirstrikeSmall, 4f);

sealed class GilbrisbertStates : StateMachineBuilder
{
    public GilbrisbertStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lifeless>()
            .ActivateOnEnter<DarkHoly>()
            .ActivateOnEnter<MagitekLaser>()
            .ActivateOnEnter<AirstrikeLarge>()
            .ActivateOnEnter<AirstrikeSmall>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1732u)]
public sealed class Gilbrisbert(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override bool CheckPull() => PrimaryActor.FateID == 1732 && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    // Dark Holy can resolve after the puppeteer withdraws. Other summons may
    // start new casts and cancel them when they disengage a moment later.
    public override bool CheckReset()
    {
        if (Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true)
            return true;
        if (PrimaryActor.InCombat && PrimaryActor.IsTargetable)
            return false;
        foreach (var demon in Enemies((uint)OID.Archaeodemon))
            if (demon.FateID == 1732 && demon.InCombat && !demon.IsDeadOrDestroyed)
                return false;
        return true;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Archaeodemon));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor && PrimaryActor.IsTargetable && PrimaryActor.InCombat)
                enemy.Priority = 1;
    }
}
