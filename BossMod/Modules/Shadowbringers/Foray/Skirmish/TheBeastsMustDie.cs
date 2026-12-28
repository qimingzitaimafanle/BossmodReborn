namespace BossMod.Shadowbringers.Foray.Skirmish.TheBeastsMustDie;

public enum OID : uint
{
    Boss = 0x2F7B, // R2.625, tamed panther (unique to FATE 1599; 0x2EC9 Xeven is shared with FATE 1606)
    XevenTheVengeful = 0x2EC9, // R0.500, Xeven the Vengeful
    Beastmaster = 0x2F7A, // R0.500, 4th Legion beastmaster
    TamedZiz = 0x2F7C // R1.800, tamed ziz
}

public enum AID : uint
{
    FastBlade = 20155, // Beastmaster->player, no cast, single-target
    FlamesOfBozja = 21273, // XevenTheVengeful->target, 2.5s cast, range 5 circle (single-target/target-centered)
    StormsOfBozja = 21275, // XevenTheVengeful->target, 2.5s cast, range 5 circle
    TripledSpell = 21276, // XevenTheVengeful->self, no cast, single-target

    SnowsOfBozja = 21274, // XevenTheVengeful->location, 2.5s cast, range 5 circle
    GloryOfBozja = 21277, // XevenTheVengeful->location, 5.0s cast, range 15 circle
    Megablaster = 21393, // Boss->self, 3.0s cast, range 12 90-degree cone
    WideBlaster = 21394 // Boss->self, 3.0s cast, range 31 120-degree cone
}

sealed class SnowsOfBozja(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SnowsOfBozja, 5f);
sealed class GloryOfBozja(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GloryOfBozja, 15f);
sealed class Megablaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Megablaster, new AOEShapeCone(12f, 45f.Degrees()));
sealed class WideBlaster(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WideBlaster, new AOEShapeCone(31f, 60f.Degrees()));

sealed class TheBeastsMustDieStates : StateMachineBuilder
{
    public TheBeastsMustDieStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SnowsOfBozja>()
            .ActivateOnEnter<GloryOfBozja>()
            .ActivateOnEnter<Megablaster>()
            .ActivateOnEnter<WideBlaster>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1599u)]
public sealed class TheBeastsMustDie(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.XevenTheVengeful, (uint)OID.Beastmaster, (uint)OID.TamedZiz];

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
