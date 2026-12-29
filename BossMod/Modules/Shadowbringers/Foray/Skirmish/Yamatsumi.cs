namespace BossMod.Shadowbringers.Foray.Skirmish.Yamatsumi;

public enum OID : uint
{
    Boss = 0x3362, // Tenma survives Yamatsumi's retreat
    Koja = 0x3361,
    Mystic = 0x3360,
    Yamatsumi = 0x3399
}

public enum AID : uint
{
    ThousandNeedles = 25010,
    EarFlap = 25011,
    TenguCrush = 25023,
    TenguWind = 25024,
    TenguTrick = 25025,
    MountainDance = 25026,
    GrandSword = 24425
}

sealed class ThousandNeedles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThousandNeedles, new AOEShapeRect(8f, 1.5f));
sealed class EarFlap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarFlap, new AOEShapeCone(5f, 60f.Degrees()));
sealed class MountainDance(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MountainDance, new AOEShapeRect(40f, 3f));
sealed class GrandSword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandSword, new AOEShapeCone(12f, 60f.Degrees()));
sealed class TenguCrush(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TenguCrush);
sealed class TenguWind(BossModule module) : Components.RaidwideCast(module, (uint)AID.TenguWind);
sealed class TenguTrick(BossModule module) : Components.CastHint(module, (uint)AID.TenguTrick, "Incoming bleed", true);

sealed class YamatsumiStates : StateMachineBuilder
{
    public YamatsumiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThousandNeedles>()
            .ActivateOnEnter<EarFlap>()
            .ActivateOnEnter<MountainDance>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<TenguCrush>()
            .ActivateOnEnter<TenguWind>()
            .ActivateOnEnter<TenguTrick>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1728u)]
public sealed class Yamatsumi(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] _adds = [(uint)OID.Koja, (uint)OID.Mystic, (uint)OID.Yamatsumi];

    protected override bool CheckPull() => PrimaryActor.FateID == 1728 && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    public override bool CheckReset() => !PrimaryActor.InCombat || !PrimaryActor.IsTargetable
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        foreach (var oid in _adds)
            foreach (var enemy in Enemies(oid))
                if (!enemy.IsAlly)
                    Arena.Actor(enemy);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor.FateID == 1728 && !enemy.Actor.IsAlly && enemy.Actor.OID is (uint)OID.Boss or (uint)OID.Koja or (uint)OID.Mystic or (uint)OID.Yamatsumi)
                enemy.Priority = 1;
    }
}
