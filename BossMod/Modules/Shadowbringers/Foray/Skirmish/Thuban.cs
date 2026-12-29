namespace BossMod.Shadowbringers.Foray.Skirmish.Thuban;

public enum OID : uint
{
    Boss = 0x3333
}

public enum AID : uint
{
    Swing = 24724,
    Meteor = 24725,
    FlameStream = 24726,
    Fireball = 24727,
    DiffractiveLaser = 24422,
    MagitekNapalm = 24424,
    GrandSword = 24425
}

sealed class Swing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Swing, new AOEShapeCone(29f, 60f.Degrees()));
// A 40y hit covers the local arena. Warn for damage without forbidding the whole map.
sealed class Meteor(BossModule module) : Components.RaidwideCast(module, (uint)AID.Meteor);
sealed class FlameStream(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlameStream, 6f);
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, new AOEShapeRect(45f, 8f));
sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, 5f);
sealed class MagitekNapalm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekNapalm, 8f);
sealed class GrandSword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandSword, new AOEShapeCone(12f, 60f.Degrees()));

sealed class ThubanStates : StateMachineBuilder
{
    public ThubanStates(Thuban module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Swing>()
            .ActivateOnEnter<Meteor>()
            .ActivateOnEnter<FlameStream>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<MagitekNapalm>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<DeltaGabriel.MagitekLaser>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed || module.PrimaryActor.IsDead && !module.InFate;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1726u)]
public sealed class Thuban(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override bool CheckPull() => PrimaryActor.FateID == 1726 && !PrimaryActor.IsDeadOrDestroyed && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    // Patrolling enemies can finish casts in the last seconds between Thuban's
    // death and the client leaving the FATE. Keep their AOEs until that handoff.
    internal bool InFate => WorldState.Client.ActiveFate.ID == 1726;

    public override bool CheckReset() => (!PrimaryActor.IsDead || !InFate) && (!PrimaryActor.InCombat || !PrimaryActor.IsTargetable)
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor && !PrimaryActor.IsDeadOrDestroyed)
                enemy.Priority = 1;
    }
}
