namespace BossMod.Shadowbringers.Foray.Skirmish.RedChocoboAlert;

public enum OID : uint
{
    Boss = 0x2F55, // Daguza the Shrewd (engages immediately; Red Comet 0x2F98 stays untargetable initially)
    RedComet = 0x2F98, // Red Comet
    Henchman1 = 0x2F95, // Daguza's henchman
    Henchman2 = 0x2F96, // Daguza's henchman
    RedChocobo = 0x2F97 // red chocobo
}

public enum AID : uint
{
    ChocoKick = 21404, // RedChocobo->player, no cast, single-target
    Heave = 21477, // DaguzaTheShrewd->player, no cast, single-target

    ChocoComet = 21389, // RedChocobo->location, 3.0s cast, range 5 circle
    Lunge = 21478, // Boss->self, 3.0s cast, range 4 width 3 rect
    Iai = 21288 // Henchman2->self, 3.0s cast, range 6 120-degree cone
}

sealed class ChocoComet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ChocoComet, 5f);
sealed class Lunge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class Iai(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Iai, new AOEShapeCone(6f, 60f.Degrees()));

sealed class RedChocoboAlertStates : StateMachineBuilder
{
    public RedChocoboAlertStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ChocoComet>()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<Iai>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u)]
public sealed class RedChocoboAlert(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.RedComet, (uint)OID.Henchman1, (uint)OID.Henchman2, (uint)OID.RedChocobo];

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
