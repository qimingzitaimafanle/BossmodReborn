namespace BossMod.Shadowbringers.Foray.Skirmish.MoreMachineNowThanMan;

public enum OID : uint
{
    Boss = 0x2F73, // R5.400, Gamma R-1
    ArmoredWeaponEscort = 0x2F72 // R5.400, armored weapon escort
}

public enum AID : uint
{
    AutoAttack = 21250, // Boss/ArmoredWeaponEscort->player, no cast, single-target
    MagitekCannon = 21337, // Boss->player, no cast, single-target

    DiffractiveLaserEscort = 21251, // ArmoredWeaponEscort->location, 3.0s cast, range 5 circle
    DiffractiveLaserBoss = 21336 // Boss->location, 2.5s cast, range 5 circle
}

sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.DiffractiveLaserEscort, (uint)AID.DiffractiveLaserBoss], 5f);

sealed class MoreMachineNowThanManStates : StateMachineBuilder
{
    public MoreMachineNowThanManStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DiffractiveLaser>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1601u)]
public sealed class MoreMachineNowThanMan(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.ArmoredWeaponEscort];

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
