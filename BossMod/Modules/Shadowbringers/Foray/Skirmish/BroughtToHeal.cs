namespace BossMod.Shadowbringers.Foray.Skirmish.BroughtToHeal;

public enum OID : uint
{
    Boss = 0x2F57, // R0.500, Dyunbu the Blessed (unique to FATE 1606; 0x2EC9 Xeven is shared with FATE 1599)
    XevenTheVengeful = 0x2EC9, // R0.500, Xeven the Vengeful
    Signifer = 0x2E99, // R0.500, 4th Legion signifer
    Hoplomachus = 0x2F65, // R0.500, 4th Legion hoplomachus
    AqueousFamiliar = 0x2F67 // R2.400, aqueous familiar
}

public enum AID : uint
{
    Fire = 21587, // Signifer->player, 1.0s cast, single-target
    FastBlade = 21532, // Hoplomachus->player, no cast, single-target
    AutoAttack = 21263, // Hoplomachus->player, no cast, single-target
    Water = 21323, // AqueousFamiliar->player, no cast, single-target
    FieldMedicine = 21279, // Boss->ally, 3.0s cast, single-target
    TacticalStone = 21282, // Boss->player, no cast, single-target
    MarchingBreath = 21281, // Boss->self, 10.0s cast, range 10 circle, interruptible heal

    TacticalTornado = 21283, // Boss->location, 3.0s cast, range 6 circle
    TacticalAero = 21284, // Boss->self, 2.5s cast, range 40 width 8 rect
    TacticalWater = 21285, // Boss->location, 3.5s cast, range 8 circle
    SnowsOfBozja = 21274, // XevenTheVengeful->location, 2.5s cast, range 5 circle
    GloryOfBozja = 21277, // XevenTheVengeful->location, 5.0s cast, range 15 circle
    Flood = 21321, // AqueousFamiliar->self, 3.0s cast, range 8 circle
    AetherialSpark = 21322 // AqueousFamiliar->self, 2.5s cast, range 12 width 4 rect
}

sealed class MarchingBreath(BossModule module) : Components.CastHint(module, (uint)AID.MarchingBreath, "Interrupt!", true);
sealed class TacticalTornado(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalTornado, 6f);
sealed class TacticalAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalAero, new AOEShapeRect(40f, 4f));
sealed class TacticalWater(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TacticalWater, 8f);
sealed class SnowsOfBozja(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SnowsOfBozja, 5f);
sealed class GloryOfBozja(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GloryOfBozja, 15f);
sealed class Flood(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Flood, 8f);
sealed class AetherialSpark(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AetherialSpark, new AOEShapeRect(12f, 2f));

sealed class BroughtToHealStates : StateMachineBuilder
{
    public BroughtToHealStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MarchingBreath>()
            .ActivateOnEnter<TacticalTornado>()
            .ActivateOnEnter<TacticalAero>()
            .ActivateOnEnter<TacticalWater>()
            .ActivateOnEnter<SnowsOfBozja>()
            .ActivateOnEnter<GloryOfBozja>()
            .ActivateOnEnter<Flood>()
            .ActivateOnEnter<AetherialSpark>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1606u)]
public sealed class BroughtToHeal(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.XevenTheVengeful, (uint)OID.Signifer, (uint)OID.Hoplomachus, (uint)OID.AqueousFamiliar];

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
