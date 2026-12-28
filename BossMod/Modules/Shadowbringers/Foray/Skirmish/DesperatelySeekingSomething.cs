namespace BossMod.Shadowbringers.Foray.Skirmish.DesperatelySeekingSomething;

public enum OID : uint
{
    Boss = 0x2F90, // 4th Legion enemy
    Add = 0x2F8F
}

public enum AID : uint
{
    DeathSpin = 21247 // Boss->self, 3.0s cast, range 8 circle
}

sealed class DeathSpin(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeathSpin, 8f);

sealed class DesperatelySeekingSomethingStates : StateMachineBuilder
{
    public DesperatelySeekingSomethingStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DeathSpin>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "Local replay evidence (partial)", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1622u)]
public sealed class DesperatelySeekingSomething(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Add];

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
