namespace BossMod.Shadowbringers.Foray.Skirmish.CanCarnivorousPlantsBloom;

public enum OID : uint
{
    Boss = 0x2F50 // R3.000, blooming snapweed
}

public enum AID : uint
{
    NepenthicPlunge = 21158 // Boss->self, 3.0s cast, range 10 90-degree cone
}

sealed class NepenthicPlunge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NepenthicPlunge, new AOEShapeCone(10f, 45f.Degrees()));

sealed class CanCarnivorousPlantsBloomStates : StateMachineBuilder
{
    public CanCarnivorousPlantsBloomStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<NepenthicPlunge>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1602u)]
public sealed class CanCarnivorousPlantsBloom(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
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
