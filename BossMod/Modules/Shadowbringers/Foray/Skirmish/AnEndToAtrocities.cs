namespace BossMod.Shadowbringers.Foray.Skirmish.AnEndToAtrocities;

public enum OID : uint
{
    Boss = 0x3385, // R0.500, Fabineau the Heedless
    Signifer = 0x3386, // R0.500, 4th Legion signifer
    Aquilifer = 0x3387, // R0.500, 4th Legion aquilifer
    Wepwawet = 0x3388, // R4.200, Wepwawet
    HapiAnkh = 0x3389, // R4.600, Hapi-ankh
    LabChocobo = 0x338A, // laboratory chocobo
    PerverseShade = 0x338B // R2.400, perverse shade
}

public enum AID : uint
{
    FireBoss = 24957, // Boss->player, 2.5s cast, single-target
    FireSignifer = 24981, // Signifer->player, 2.5s cast, single-target
    MagickedMark = 24980, // Aquilifer->player, 2.5s cast, single-target
    WakingTheDead = 24956, // Aquilifer->self, 3.0s cast, single-target
    AutoAttackShade = 24966, // PerverseShade->player, no cast, single-target

    BreakIII = 24958, // Boss->location, 3.0s cast, range 5 circle
    RequiemOfFlame = 24959, // Boss->location, 8.0s cast, range 18 circle
    PredatorClaws = 24963, // Wepwawet->self, 3.0s cast, range 9 90-degree cone (no omen; angle estimated from standard Predator Claws)
    LightningBolt = 24965, // Wepwawet->location, 3.0s cast, range 8 circle
    ArrestingGaze = 24960, // HapiAnkh->self, 4.0s cast, range 40 90-degree cone
    Jettatura = 24961, // HapiAnkh->location, 3.5s cast, range 8 circle
    MalevolentGaze = 24962, // HapiAnkh->self, 3.0s cast, gaze
    DarkArrivisme = 24967 // PerverseShade->location, 3.0s cast, range 5 circle
}

sealed class BreakIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BreakIII, 5f);
sealed class RequiemOfFlame(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RequiemOfFlame, 18f);
sealed class PredatorClaws(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PredatorClaws, new AOEShapeCone(9f, 45f.Degrees()));
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 8f);
sealed class ArrestingGaze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ArrestingGaze, new AOEShapeCone(40f, 45f.Degrees()));
sealed class Jettatura(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Jettatura, 8f);
sealed class MalevolentGaze(BossModule module) : Components.CastGaze(module, (uint)AID.MalevolentGaze);
sealed class DarkArrivisme(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkArrivisme, 5f);

sealed class AnEndToAtrocitiesStates : StateMachineBuilder
{
    public AnEndToAtrocitiesStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BreakIII>()
            .ActivateOnEnter<RequiemOfFlame>()
            .ActivateOnEnter<PredatorClaws>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<ArrestingGaze>()
            .ActivateOnEnter<Jettatura>()
            .ActivateOnEnter<MalevolentGaze>()
            .ActivateOnEnter<DarkArrivisme>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1727u)]
public sealed class AnEndToAtrocities(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Signifer, (uint)OID.Aquilifer, (uint)OID.Wepwawet, (uint)OID.HapiAnkh, (uint)OID.LabChocobo, (uint)OID.PerverseShade];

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
