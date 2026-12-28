namespace BossMod.Stormblood.Foray.Hydatos.Daphne;

public enum OID : uint
{
    Boss = 0x2744, // R6.875, x1
    Tentacle = 0x276E, // R7.2
    Gorpokkur = 0x26BA, // R1.0-3.0
    ValMantis = 0x26BB, // R1.8-3.3, outside the FATE
    HydatosSquib = 0x26BC, // R1.32, outside the FATE
    ValMole = 0x26BD, // R1.4-8.7, outside the FATE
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
    BullersDrop = 15487, // Gorpokkur->player, 3.0s cast, single-target after Mutation
    MantisAutoAttack = 15224, // ValMantis->player, no cast, single-target
    StandingChine = 15419, // ValMantis->player, 2.0s cast, single-target
    MantisMutation = 15143, // ValMantis->self, 5.0s cast
    MantisAutoAttackMutated = 15181, // ValMantis->player, no cast, single-target
    StandingChineMutated = 15420, // ValMantis->player, 3.0s cast, single-target
    Puncture = 15421, // ValMantis->self, 3.0s cast, range 7 width 3 rect
    Rush = 15423, // HydatosSquib->self, 2.5s cast, range 10 width 3 rect
    MoleAutoAttack = 15226, // ValMole->player, no cast, single-target
    MoleAWhack = 15424, // ValMole->self, 3.0s cast, range 6 circle
    HeadButt = 15425, // ValMole->self, 3.0s cast, range 6 120-degree cone
    MoleMutation = 15144, // ValMole->self, 5.0s cast
    MoleAutoAttackMutated = 15182, // ValMole->player, no cast, single-target
    Trounce = 15426 // ValMole->self, 3.5s cast, range 20 60-degree cone
}

public enum IconID : uint
{
    Stackmarker = 62 // player->self
}

class Spellwind(BossModule module) : Components.RaidwideCast(module, (uint)AID.SpellwindCast)
{
    // The helper resolves at Daphne's position when the visual cast finishes.
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, 40f);
                if (targets != default)
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
            }
        }
    }
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.PrimaryActor.CastInfo is { } spell && actor.Position.InCircle(spell.LocXZ, 40f))
            base.AddGlobalHints(actor, hints);
    }
}
class Upburst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Upburst, 8f);
class RoilingReach(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RoilingReach, new AOEShapeCross(32f, 3.5f));
class Wallop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wallop, new AOEShapeRect(50f, 3.5f));
class ChillingGlare(BossModule module) : Components.CastGaze(module, (uint)AID.ChillingGlare, range: 40f);

// Icon 62 appears after the visual begins. The helper hits about a second after the visual ends.
class Netherwater(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Stackmarker, (uint)AID.Netherwater, 6f, 5.9d, 4, 24)
{
    public override void Update()
    {
        base.Update();
        if (Stacks.Count > 0 && (Stacks[0].Target.IsDeadOrDestroyed || Stacks[0].Activation.AddSeconds(0.7d) < WorldState.CurrentTime))
            Stacks.Clear();
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.NetherwaterVisual && !spell.EventHappened && Stacks.Count > 0 && Stacks[0].Activation > WorldState.FutureTime(1.3d))
            Stacks.Clear();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Stacks.Count == 0 || Stacks[0].Target.IsDeadOrDestroyed)
            return;
        var stack = Stacks[0];
        // A solo player can share with a marked player outside the party. Don't chase an unreachable mark or override an earlier dodge.
        if (stack.Target != actor && Raid.WithSlot().Length == 1)
        {
            var center = stack.Target.Position.Quantized();
            var remaining = Math.Max(0f, (float)(stack.Activation - WorldState.CurrentTime).TotalSeconds);
            if (!actor.Position.InCircle(center, stack.Radius + 6f * remaining))
                return;
            foreach (var zone in hints.ForbiddenZones)
                if (zone.activation <= stack.Activation.AddSeconds(0.5d) && zone.shapeDistance.Contains(center))
                    return;
            hints.AddForbiddenZone(new SDInvertedCircle(center, stack.Radius), stack.Activation);
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }
}

sealed class StandingChine(BossModule module) : NearbySingleTargetCast(module, (uint)OID.ValMantis, (uint)AID.StandingChine, "Single-target damage (Val Mantis)");
sealed class StandingChineMutated(BossModule module) : NearbySingleTargetCast(module, (uint)OID.ValMantis, (uint)AID.StandingChineMutated, "Single-target damage (Val Mantis)");

// Wild enemies can be fighting other groups beyond the arena. Recheck the cast footprint as the player moves.
abstract class NearbyAOEs(BossModule module, AID aid, AOEShape shape) : Components.SimpleAOEs(module, (uint)aid, shape)
{
    private readonly List<AOEInstance> _nearby = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _nearby.Clear();
        var radius = Arena.Bounds.Radius;
        foreach (ref readonly var aoe in base.ActiveAOEs(slot, actor))
        {
            var offset = actor.Position - aoe.Origin;
            var dir = aoe.Rotation.ToDirection();
            var visible = Shape switch
            {
                AOEShapeCircle circle => Intersect.CircleCircle(offset, radius, circle.Radius),
                AOEShapeCone cone => Intersect.CircleCone(offset, radius, cone.Radius, dir, cone.HalfAngle),
                AOEShapeRect rect => Intersect.CircleRect(offset - dir * (rect.LengthFront * 0.5f), radius, dir, rect.HalfWidth, rect.LengthFront * 0.5f),
                _ => true
            };
            if (visible)
                _nearby.Add(aoe);
        }
        return CollectionsMarshal.AsSpan(_nearby);
    }
}

sealed class Rush(BossModule module) : NearbyAOEs(module, AID.Rush, new AOEShapeRect(10f, 1.5f));
sealed class Puncture(BossModule module) : NearbyAOEs(module, AID.Puncture, new AOEShapeRect(7f, 1.5f));
sealed class MoleAWhack(BossModule module) : NearbyAOEs(module, AID.MoleAWhack, new AOEShapeCircle(6f));
sealed class HeadButt(BossModule module) : NearbyAOEs(module, AID.HeadButt, new AOEShapeCone(6f, 60f.Degrees()));
sealed class Trounce(BossModule module) : NearbyAOEs(module, AID.Trounce, new AOEShapeCone(20f, 30f.Degrees()));
sealed class Spiritus(BossModule module) : NearbyAOEs(module, AID.Spiritus, new AOEShapeCone(5f, 30f.Degrees()));

sealed class AvoidValMolePulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.ValMole)
{
    private readonly Netherwater _stack = module.FindComponent<Netherwater>()!;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_stack.Stacks.Count == 0)
            base.AddAIHints(slot, actor, assignment, hints);
    }
}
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

abstract class NearbyMutation(BossModule module, OID oid, AID aid, string hint) : Components.CastHint(module, (uint)aid, hint)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && caster.OID == (uint)oid && Raid.FindSlot(caster.TargetID) is >= 0 and < PartyState.MaxPartySize)
        {
            Casters.Add(caster);
        }
    }
}

sealed class Mutation(BossModule module) : NearbyMutation(module, OID.Gorpokkur, AID.Mutation, "Gorpokkur is mutating!");
sealed class MantisMutation(BossModule module) : NearbyMutation(module, OID.ValMantis, AID.MantisMutation, "Val Mantis is mutating!");
sealed class MoleMutation(BossModule module) : NearbyMutation(module, OID.ValMole, AID.MoleMutation, "Val Mole is mutating!");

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
            .ActivateOnEnter<Spiritus>()
            .ActivateOnEnter<SpiritusInterrupt>()
            .ActivateOnEnter<Mutation>()
            .ActivateOnEnter<BullersDrop>()
            .ActivateOnEnter<StandingChine>()
            .ActivateOnEnter<MantisMutation>()
            .ActivateOnEnter<StandingChineMutated>()
            .ActivateOnEnter<Puncture>()
            .ActivateOnEnter<Rush>()
            .ActivateOnEnter<MoleMutation>()
            .ActivateOnEnter<MoleAWhack>()
            .ActivateOnEnter<HeadButt>()
            .ActivateOnEnter<Trounce>()
            .ActivateOnEnter<Netherwater>()
            .ActivateOnEnter<AvoidValMolePulls>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1417, SortOrder = 5)]
public class Daphne(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override bool CheckPull() => base.CheckPull() && !PrimaryActor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Gorpokkur));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Priority is < 0 and not AIHints.Enemy.PriorityUndesirable)
                continue;
            if (e.Actor == PrimaryActor)
                e.Priority = 1;
            else if (e.Actor.InCombat && (e.Actor.FateID == PrimaryActor.FateID || e.Actor.AggroPlayer || e.Actor.TargetID == actor.InstanceID))
                e.Priority = 0;
            else
                e.Priority = AIHints.Enemy.PriorityUndesirable;
        }
    }
}
