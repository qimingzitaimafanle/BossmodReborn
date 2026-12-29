namespace BossMod.Shadowbringers.Foray.Skirmish.YamatsumiTheOnmyoji;

public enum OID : uint
{
    Boss = 0x3397,
    Shikigami = 0x33A8,
    Mystic = 0x33A9
}

public enum AID : uint
{
    RedMagic = 24950,
    DeathSpin = 24413
}

// The mystic and Yamatsumi use a single-target spell (24934). The cross
// comes from the shikigami. A nearby patrolling enemy can add a circle.
sealed class RedMagic(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RedMagic, new AOEShapeCross(15f, 2f));
sealed class DeathSpin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeathSpin, 8f);

sealed class YamatsumiTheOnmyojiStates : StateMachineBuilder
{
    public YamatsumiTheOnmyojiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RedMagic>()
            .ActivateOnEnter<DeathSpin>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1720u)]
public sealed class YamatsumiTheOnmyoji(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    protected override bool CheckPull() => PrimaryActor.FateID == 1720 && PrimaryActor.InCombat && PrimaryActor.IsTargetable
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    public override bool CheckReset() => !PrimaryActor.InCombat || !PrimaryActor.IsTargetable
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Shikigami));
        Arena.Actors(Enemies((uint)OID.Mystic));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor)
                enemy.Priority = 1;
    }
}
