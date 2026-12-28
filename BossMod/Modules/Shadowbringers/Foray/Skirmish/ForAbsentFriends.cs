namespace BossMod.Shadowbringers.Foray.Skirmish.ForAbsentFriends;

public enum OID : uint
{
    Boss = 0x2FAA, // R0.500, Dyunbu the Blessed
    Beastmaster = 0x2FAB, // R0.500, 4th Legion beastmaster
    TamedBandersnatch = 0x2FAC // R2.500, tamed bandersnatch
}

public enum AID : uint
{
    FastBlade = 20155, // Beastmaster->player, no cast, single-target
    FieldMedicine = 21279, // Boss->ally, 3.0s cast, single-target
    TacticalStone = 21282, // Boss->player, no cast, single-target
    MarchingBreath = 21281, // Boss->self, 10.0s cast, range 10 circle, interruptible heal

    TacticalTornado = 21283, // Boss->location, 3.0s cast, range 6 circle
    TacticalAero = 21284, // Boss->self, 2.5s cast, range 40 width 8 rect
    TacticalWater = 21285, // Boss->location, 3.5s cast, range 8 circle
    CatchingClaws = 21197, // TamedBandersnatch->self, 3.0s cast, range 9 90-degree cone
    FireII = 21198 // TamedBandersnatch->location, 3.0s cast, range 5 circle
}

sealed class MarchingBreath(BossModule module) : Components.CastHint(module, (uint)AID.MarchingBreath, "Interrupt!", true);
sealed class TacticalTornado(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalTornado, 6f);
sealed class TacticalAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalAero, new AOEShapeRect(40f, 4f));
sealed class TacticalWater(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalWater, 8f);
sealed class CatchingClaws(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CatchingClaws, new AOEShapeCone(9f, 45f.Degrees()));
sealed class FireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireII, 5f);

sealed class ForAbsentFriendsStates : StateMachineBuilder
{
    public ForAbsentFriendsStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MarchingBreath>()
            .ActivateOnEnter<TacticalTornado>()
            .ActivateOnEnter<TacticalAero>()
            .ActivateOnEnter<TacticalWater>()
            .ActivateOnEnter<CatchingClaws>()
            .ActivateOnEnter<FireII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1625u)]
public sealed class ForAbsentFriends(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.Beastmaster, (uint)OID.TamedBandersnatch];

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
