namespace BossMod.Shadowbringers.Foray.Skirmish.ScavengersOfMansSorrow;

public enum OID : uint
{
    Boss = 0x2F48, // necrophagous vodoriga
    NecrophagousHound = 0x2F47 // necrophagous hound
}

public enum AID : uint
{
    TerrorEye = 21331 // Boss->location, 3.5s cast, range 6 circle
}

sealed class TerrorEye(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TerrorEye, 6f);

sealed class ScavengersOfMansSorrowStates : StateMachineBuilder
{
    public ScavengersOfMansSorrowStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TerrorEye>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "Local replay evidence (partial)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1614u)]
public sealed class ScavengersOfMansSorrow(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.NecrophagousHound];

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
