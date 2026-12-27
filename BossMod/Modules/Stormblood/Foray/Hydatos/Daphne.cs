namespace BossMod.Stormblood.Foray.Hydatos.Daphne;

public enum OID : uint
{
    Boss = 0x2744, // R6.875, x1
    Tentacle = 0x276E, // R7.2
    Gorpokkur = 0x26BA, // R1.0-3.0
    Helper1 = 0x276A, // R0.500, x0 (spawn during fight)
    Helper2 = 0x276B // R0.500, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack1 = 14926, // Boss->player, no cast, single-target
    AutoAttack2 = 15223, // Gorpokkur->player, no cast, single-target
    AutoAttackMutated = 15180, // Gorpokkur->player, no cast, single-target

    SpellwindCast = 15031, // Boss->self, 4.0s cast, single-target
    SpellwindAOE = 15032, // Helper1->location, no cast, range 40 circle
    Upburst = 15025, // Tentacle->self, 3.5s cast, range 8 circle
    RoilingReach = 15029, // Boss->self, 4.5s cast, range 32 width 7 cross
    Wallop = 15027, // Tentacle->self, 4.0s cast, range 50 width 7 rect
    ChillingGlare = 15030, // Boss->self, 4.0s cast, range 40 circle
    NetherwaterVisual = 15037, // Boss->self, 6.0s cast, single-target
    Netherwater = 15033, // Helper2->player, no cast, range 6 circle

    Tentacle = 15034, // Boss->self, no cast, single-target
    TentacleFinish = 15044, // Tentacle->self, no cast, single-target

    Mutation = 15142, // Gorpokkur->self, 5.0s cast, grows to R3
    Spiritus = 15417, // Gorpokkur->self, 3.0s interruptible cast, range 5 60-degree cone, can inflict Dropsy
    BullersDrop = 15487 // Gorpokkur->player, 3.0s cast, single-target after Mutation
}

public enum IconID : uint
{
    Stackmarker = 62 // player->self
}

class Spellwind(BossModule module) : Components.RaidwideCast(module, (uint)AID.SpellwindCast);
class Upburst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Upburst, 8f);
class RoilingReach(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RoilingReach, new AOEShapeCross(32f, 3.5f));
class Wallop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wallop, new AOEShapeRect(50f, 3.5f));
class ChillingGlare(BossModule module) : Components.CastGaze(module, (uint)AID.ChillingGlare);
class Netherwater(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Stackmarker, (uint)AID.Netherwater, 6, 4.9f, 4, 24);
class Spiritus(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spiritus, new AOEShapeCone(5, 30f.Degrees()));
sealed class BullersDrop(BossModule module) : NearbySingleTargetCast(module, (uint)OID.Gorpokkur, (uint)AID.BullersDrop, "Single-target damage (Gorpokkur)");

// Both casts target the caster. Use the enemy's combat target to avoid calling
// for interrupts or announcing mutations on behalf of a different party.
sealed class SpiritusInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Spiritus, hintExtra: "Spiritus can inflict Dropsy", showNameInHint: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Interruptible && caster.OID == (uint)OID.Gorpokkur && Raid.FindSlot(caster.TargetID) is >= 0 and < PartyState.MaxPartySize)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

sealed class Mutation(BossModule module) : Components.CastHint(module, (uint)AID.Mutation, "Gorpokkur is mutating!")
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && caster.OID == (uint)OID.Gorpokkur && Raid.FindSlot(caster.TargetID) is >= 0 and < PartyState.MaxPartySize)
        {
            Casters.Add(caster);
        }
    }
}

class DaphneStates : StateMachineBuilder
{
    public DaphneStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Spellwind>()
            .ActivateOnEnter<Upburst>()
            .ActivateOnEnter<RoilingReach>()
            .ActivateOnEnter<Wallop>()
            .ActivateOnEnter<ChillingGlare>()
            .ActivateOnEnter<Netherwater>()
            .ActivateOnEnter<Spiritus>()
            .ActivateOnEnter<SpiritusInterrupt>()
            .ActivateOnEnter<Mutation>()
            .ActivateOnEnter<BullersDrop>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1417, SortOrder = 5)]
public class Daphne(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Gorpokkur));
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
