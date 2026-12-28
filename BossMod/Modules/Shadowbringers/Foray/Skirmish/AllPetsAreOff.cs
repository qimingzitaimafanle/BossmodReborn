namespace BossMod.Shadowbringers.Foray.Skirmish.AllPetsAreOff;

public enum OID : uint
{
    Boss = 0x2F52 // R2.000, spirulina
}

public enum AID : uint
{
    AutoAttack = 21264, // Boss->player, no cast, single-target

    Spiritus = 21348 // Boss->self, 3.0s cast, range 5 60-degree cone
}

sealed class Spiritus(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spiritus, new AOEShapeCone(5f, 30f.Degrees()));

sealed class AllPetsAreOffStates : StateMachineBuilder
{
    public AllPetsAreOffStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Spiritus>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1604u)]
public sealed class AllPetsAreOff(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    // Check against live PrimaryActor position because OpenWorldFate's Arena.Center stays at spawn position until after CheckPull succeeds.
    protected override bool CheckPull() => PrimaryActor.IsTargetable && PrimaryActor.InCombat && (Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) ?? false);
    public override bool CheckReset() => !PrimaryActor.InCombat || !(Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) ?? false);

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
