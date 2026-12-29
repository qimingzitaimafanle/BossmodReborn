namespace BossMod.Shadowbringers.Foray.Skirmish.Gilbrisbert;

public enum OID : uint
{
    Boss = 0x3374,
    Archaeodemon = 0x3375
}

public enum AID : uint
{
    Lifeless = 25055,
    DarkHoly = 25056
}

// The puppeteer's three short elemental spells hit single targets. Both
// avoidable mechanics come from the summoned archaeodemons, often in parallel.
sealed class Lifeless(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lifeless, new AOEShapeCone(30f, 45f.Degrees()));
sealed class DarkHoly(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkHoly, 8f);

sealed class GilbrisbertStates : StateMachineBuilder
{
    public GilbrisbertStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lifeless>()
            .ActivateOnEnter<DarkHoly>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1732u)]
public sealed class Gilbrisbert(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override bool CheckPull() => PrimaryActor.FateID == 1732 && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    // The puppeteer withdraws before the remaining summons leave combat.
    public override bool CheckReset() => !PrimaryActor.InCombat || !PrimaryActor.IsTargetable
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Archaeodemon));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor)
                enemy.Priority = 1;
    }
}
