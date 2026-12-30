namespace BossMod.Shadowbringers.Foray.Skirmish.AttackOfTheSupersoldiers;

public enum OID : uint
{
    Boss = 0x33C7, // R4.000, Delta Gabriel Kai
    MagitekBit = 0x33C8, // R0.660, magitek bit
    FourthLegionSatellite = 0x33C9 // R2.300, 4th Legion satellite
}

public enum AID : uint
{
    AutoAttack = 25096, // Boss->player, no cast, single-target

    MagitekCannon = 24975, // Boss->location, 3.0s cast, range 3 circle
    MagitekRay = 24976, // MagitekBit->self, 3.0s cast, range 75 width 4 rect
    DiffractiveLaser = 24977, // MagitekBit->self, 3.0s cast, range 20 60-degree cone
    ThrownFlames = 24978, // FourthLegionSatellite->self, 4.0s cast, range 8 circle
    CubicRay = 25097 // FourthLegionSatellite->self, 4.0s cast, range 20 width 20 rect
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 3f);
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, new AOEShapeRect(75f, 2f));
sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, new AOEShapeCone(20f, 30f.Degrees()));
sealed class ThrownFlames(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThrownFlames, 8f);
sealed class CubicRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CubicRay, new AOEShapeRect(20f, 10f));

sealed class AttackOfTheSupersoldiersStates : StateMachineBuilder
{
    public AttackOfTheSupersoldiersStates(AttackOfTheSupersoldiers module) : base(module)
    {
        TrivialPhase()
            .WithNorthernPatrols()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<ThrownFlames>()
            .ActivateOnEnter<CubicRay>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && !module.HasNearbyEnemies(false);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1740u)]
public sealed class AttackOfTheSupersoldiers(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] _units = [(uint)OID.Boss, (uint)OID.MagitekBit, (uint)OID.FourthLegionSatellite];

    // Five Gabriels share the encounter. Their satellites and bits can still
    // be casting when the last Gabriel dies and only disengage a few seconds later.
    private static bool Engaged(Actor unit) => unit.FateID == 1740 && unit.InCombat && !unit.IsAlly && !unit.IsDeadOrDestroyed;

    internal bool HasNearbyEnemies(bool pulling)
    {
        if (Raid.Player() is not { } player)
            return false;
        foreach (var oid in _units)
        {
            if (pulling && oid != (uint)OID.Boss)
                continue;
            foreach (var unit in Enemies(oid))
                if (Engaged(unit) && (!pulling || unit.IsTargetable) && player.Position.InCircle(unit.Position, pulling ? 50f : 60f))
                    return true;
        }
        return false;
    }

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1740 && HasNearbyEnemies(true);
    public override bool CheckReset() => !HasNearbyEnemies(false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var oid in _units)
            foreach (var unit in Enemies(oid))
                if (Engaged(unit))
                    Arena.Actor(unit);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss when Engaged(e.Actor) && e.Actor.IsTargetable => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}
