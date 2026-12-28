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
    public AttackOfTheSupersoldiersStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<ThrownFlames>()
            .ActivateOnEnter<CubicRay>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1740u)]
public sealed class AttackOfTheSupersoldiers(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.MagitekBit, (uint)OID.FourthLegionSatellite];

    // Check against live PrimaryActor position because OpenWorldFate's Arena.Center stays at spawn position until after CheckPull succeeds.
    protected override bool CheckPull() => PrimaryActor.IsTargetable && PrimaryActor.InCombat && (Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) ?? false);
    public override bool CheckReset() => !PrimaryActor.InCombat || !(Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) ?? false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}
