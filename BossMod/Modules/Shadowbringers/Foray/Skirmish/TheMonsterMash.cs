namespace BossMod.Shadowbringers.Foray.Skirmish.TheMonsterMash;

public enum OID : uint
{
    Boss = 0x2FB5, // R1.000, Hernais the Tenacious
    TamedManticore = 0x2FB6, // R2.500, tamed manticore
    TamedDrake = 0x2FB7, // R2.700, tamed drake
    TamedZiz = 0x2FB8, // R1.800, tamed ziz
    Beastmaster = 0x2FB9 // R0.500, 4th Legion beastmaster
}

public enum AID : uint
{
    AutoAttack = 21263, // Boss/TamedManticore/TamedZiz->player, no cast, single-target

    BurningCyclone = 21514, // TamedDrake->self, 4.0s cast, range 6 120-degree cone
    BoneShaker = 21515 // TamedManticore->self, 4.0s cast, range 30 circle, raidwide
}

sealed class BurningCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BurningCyclone, new AOEShapeCone(6f, 60f.Degrees()));
sealed class BoneShaker(BossModule module) : Components.RaidwideCast(module, (uint)AID.BoneShaker);

sealed class TheMonsterMashStates : StateMachineBuilder
{
    public TheMonsterMashStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BurningCyclone>()
            .ActivateOnEnter<BoneShaker>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1607u)]
public sealed class TheMonsterMash(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.TamedManticore, (uint)OID.TamedDrake, (uint)OID.TamedZiz, (uint)OID.Beastmaster];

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
