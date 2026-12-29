namespace BossMod.Shadowbringers.Foray.Skirmish.UltimaDemons;

public enum OID : uint
{
    Boss = 0x3363
}

public enum AID : uint
{
    Lifeless = 24790,
    DarkHoly = 24791,
    Cannon = 24408,
    MagitekNapalm = 24414
}

sealed class Lifeless(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lifeless, new AOEShapeCone(30f, 45f.Degrees()));
sealed class DarkHoly(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkHoly, 8f);
sealed class Cannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cannon, 12f);
sealed class MagitekNapalm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekNapalm, 5f);

sealed class UltimaDemonsStates : StateMachineBuilder
{
    public UltimaDemonsStates(UltimaDemons module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Lifeless>()
            .ActivateOnEnter<DarkHoly>()
            .ActivateOnEnter<Cannon>()
            .ActivateOnEnter<MagitekNapalm>()
            .Raw.Update = () => !module.HasDemons();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1724u)]
public sealed class UltimaDemons(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly WPos _center = new(131.74f, 799.35f);

    // Gilbrisbert vanishes at the start. The four demons turn hostile together
    // and the first one can despawn well before the others die.
    internal bool HasDemons(bool engaged = false)
    {
        foreach (var demon in Enemies((uint)OID.Boss))
            if (demon.FateID == 1724 && !demon.IsDeadOrDestroyed && (!engaged || demon.InCombat && demon.IsTargetable && !demon.IsAlly))
                return true;
        return false;
    }

    // A patrolling gunship may cast Napalm during the opening, before the demons
    // are targetable. Only include that interval when the client is in this FATE.
    private bool InEncounter => WorldState.Client.ActiveFate.ID == 1724 ? HasDemons() : HasDemons(true);

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1724
        && Raid.Player()?.Position.InCircle(_center, 50f) == true && InEncounter;

    public override bool CheckReset() => Raid.Player()?.Position.InCircle(_center, 60f) != true || !InEncounter;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var demon in Enemies((uint)OID.Boss))
            if (demon.FateID == 1724 && demon.IsTargetable && !demon.IsAlly && !demon.IsDeadOrDestroyed)
                Arena.Actor(demon);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
        {
            var demon = enemy.Actor;
            if (demon.OID == (uint)OID.Boss && demon.FateID == 1724 && demon.InCombat && demon.IsTargetable && !demon.IsAlly && !demon.IsDeadOrDestroyed)
                enemy.Priority = 1;
        }
    }
}
