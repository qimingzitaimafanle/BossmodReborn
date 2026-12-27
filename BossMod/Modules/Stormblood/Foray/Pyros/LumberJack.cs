namespace BossMod.Stormblood.Foray.Pyros.LumberJack;

public enum OID : uint
{
    Boss = 0x248D, // R3.3, appears after the Weeping Willow
    WeepingWillow = 0x257B, // R6, first phase
    SobbingSapling = 0x257C, // R0.75
    SubsidenceHelper = 0x2583,
    OrogenyHelper = 0x2584,
    BedrockUpliftHelper = 0x2585
}

public enum AID : uint
{
    Mildew = 13489, // SobbingSapling->self, 4.0s, 6y circle + sleep
    SubsidenceAOE = 13499, // Helper->self, no cast, 50y
    BedrockUpliftAOE = 13500, // BedrockUpliftHelper->location, 3.0s, three simultaneous circles
    OrogenyOuter = 13501, // Helper->self, 3.0s, 20-30y
    OrogenyMiddle = 13502, // Helper->self, 3.0s, 10-20y
    OrogenyInner = 13503, // Helper->self, 3.0s, 10y
    RhinoAttack = 13504, // Boss->player, 4.0s, first hit
    RhinoAttackRepeat = 13505, // Boss->player, no cast, three more hits
    RhinoGuard = 13506, // Boss->self, 3.0s
    RhinoWrecker = 13507, // Boss->self, 2.5s, 10y forward knockback
    Subsidence = 13508, // Boss->self, 4.0s, helper damage at cast finish
    BedrockUplift = 13523, // Boss->self, 4.0s, visual
    Orogeny = 13524, // Boss->self, 4.0s
    RiseAndFall = 13530, // WeepingWillow->self, 3.5s, interrupted by death in replay
    ArborealStorm = 13531, // WeepingWillow->self, 3.5s, sheet only
    AcornBomb = 13532, // WeepingWillow->location, 3.5s
    BackhandBlow = 13533 // WeepingWillow->self, 2.8s, sheet only
}

public enum SID : uint
{
    EvasionUp = 1706
}

// Saplings are still moving when the cast starts. SimpleAOEs uses the cast location, which matches
// the position at resolution. The sapling's initial position can be over 3y away.
sealed class Mildew(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Mildew, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.SobbingSapling && !caster.IsDeadOrDestroyed && !spell.EventHappened)
        {
            base.OnCastStarted(caster, spell);
        }
    }

    public override void Update()
    {
        // A missed cast end must not leave the encounter active indefinitely after Jack dies.
        var cutoff = WorldState.FutureTime(-0.5d);
        for (var i = Casters.Count - 1; i >= 0; --i)
        {
            var aoe = Casters[i];
            if (aoe.Activation < cutoff || WorldState.Actors.Find(aoe.ActorID) is not { IsDead: false })
            {
                Casters.RemoveAt(i);
            }
        }
    }
}

abstract class DuelStates(BossModule module) : StateMachineBuilder(module)
{
    // On phase entry the framework replays current casts with their remaining time. Drop the dead
    // boss's mechanics, but keep the saplings until Jack takes over or the last cast ends.
    protected void AddSaplingPhase()
    {
        SimplePhase(1u, id => SimpleState(id, 4f, "Mildew"), "Lingering saplings")
            .ActivateOnEnter<Mildew>()
            .Raw.Update = () =>
            {
                if (Module.PrimaryActor.OID == (uint)OID.WeepingWillow)
                {
                    if (Module.Enemies((uint)OID.Boss).Exists(static a => a.IsTargetable && a.InCombat && !a.IsDeadOrDestroyed))
                    {
                        return true;
                    }
                    // The first cast can start in the ~2s gap between bosses. Wait at most one cast
                    // duration for a live sapling to start, even if the next boss never appears.
                    if (Module.StateMachine.TimeSincePhaseEnter < 4f && Module.Enemies((uint)OID.SobbingSapling).Exists(static a => a.InCombat && !a.IsDeadOrDestroyed))
                    {
                        return false;
                    }
                }
                return Module.FindComponent<Mildew>()!.Casters.Count == 0;
            };
    }
}

// The willow dies before Jack spawns. Register both stages so a late arrival can start with either actor.
sealed class RiseAndFall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RiseAndFall, new AOEShapeCone(14f, 135f.Degrees()));
sealed class ArborealStorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ArborealStorm, 12f);
sealed class AcornBomb(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AcornBomb, 6f);
sealed class BackhandBlow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BackhandBlow, new AOEShapeCone(18f, 60f.Degrees()));

sealed class WeepingWillowStates : DuelStates
{
    public WeepingWillowStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RiseAndFall>()
            .ActivateOnEnter<ArborealStorm>()
            .ActivateOnEnter<AcornBomb>()
            .ActivateOnEnter<BackhandBlow>()
            .ActivateOnEnter<Mildew>();
        AddSaplingPhase();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1400, PrimaryActorOID = (uint)OID.WeepingWillow, SortOrder = 13)]
public sealed class WeepingWillow(WorldState ws, Actor primary) : PyrosNM(ws, primary);

sealed class Subsidence(BossModule module) : Components.RaidwideCast(module, (uint)AID.Subsidence);
sealed class BedrockUplift(BossModule module) : Components.CastHint(module, (uint)AID.BedrockUplift, "Watch for ground circles");
sealed class BedrockUpliftAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BedrockUpliftAOE, 8f);
sealed class RhinoGuard(BossModule module) : Components.Dispel(module, (uint)SID.EvasionUp, (uint)AID.RhinoGuard);
sealed class RhinoWrecker(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RhinoWrecker, new AOEShapeRect(23.3f, 2.5f));
sealed class RhinoWreckerKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.RhinoWrecker, 10f, shape: new AOEShapeRect(23.3f, 2.5f), kind: Kind.DirForward);

sealed class RhinoAttack(BossModule module) : Components.SingleTargetCast(module, (uint)AID.RhinoAttack, "Tankbuster (4 hits)")
{
    private ulong _target;
    private DateTime _next;
    private int _remaining;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.RhinoAttack)
        {
            _remaining = 3;
            _target = spell.MainTargetID;
            _next = WorldState.FutureTime(2.1d);
        }
        else if (spell.Action.ID == (uint)AID.RhinoAttackRepeat && _remaining > 0)
        {
            --_remaining;
            _target = spell.MainTargetID;
            _next = WorldState.FutureTime(1.2d);
        }
    }

    // First repeat observed 2.10-2.23s after the opener. Keep the earliest warning until
    // the effect arrives, with a short timeout in case a packet is missing.
    public override void Update()
    {
        if (_remaining > 0 && WorldState.CurrentTime > _next.AddSeconds(0.25d))
        {
            _remaining = 0;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (_remaining > 0 && Raid.FindSlot(_target) is var target && target >= 0)
        {
            var activation = _next < WorldState.CurrentTime ? WorldState.CurrentTime : _next;
            hints.AddPredictedDamage(new BitMask().WithBit(target), activation, AIHints.PredictedDamageType.Tankbuster);
        }
    }
}

// Only the current ring is dangerous. The helper stays behind when Jack moves during Rhino Wrecker.
sealed class Orogeny(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _inner = new(10f);
    private static readonly AOEShapeDonut _middle = new(10f, 20f);
    private static readonly AOEShapeDonut _outer = new(20f, 30f);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private AID _pending;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => _pending != default && _aoe[0].Activation.AddSeconds(0.5d) >= WorldState.CurrentTime ? _aoe : [];

    private void Predict(AID action, AOEShape shape, WPos origin, DateTime activation)
    {
        _pending = action;
        _aoe[0] = new(shape, origin, default, activation);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = (AID)spell.Action.ID;
        switch (id)
        {
            case AID.Orogeny:
                Predict(AID.OrogenyInner, _inner, spell.LocXZ, Module.CastFinishAt(spell, 4.1d));
                break;
            case AID.OrogenyInner:
            case AID.OrogenyMiddle:
            case AID.OrogenyOuter:
                Predict(id, id == AID.OrogenyInner ? _inner : id == AID.OrogenyMiddle ? _middle : _outer, spell.LocXZ, Module.CastFinishAt(spell));
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)_pending || spell.Action.ID == (uint)AID.Orogeny && !spell.EventHappened)
        {
            _pending = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch ((AID)spell.Action.ID)
        {
            case AID.OrogenyInner:
                Predict(AID.OrogenyMiddle, _middle, caster.Position, WorldState.FutureTime(4.1d));
                break;
            case AID.OrogenyMiddle:
                Predict(AID.OrogenyOuter, _outer, caster.Position, WorldState.FutureTime(4.1d));
                break;
            case AID.OrogenyOuter:
                _pending = default;
                break;
        }
    }
}

sealed class LumberJackStates : DuelStates
{
    public LumberJackStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Subsidence>()
            .ActivateOnEnter<BedrockUplift>()
            .ActivateOnEnter<BedrockUpliftAOE>()
            .ActivateOnEnter<RhinoGuard>()
            .ActivateOnEnter<RhinoWrecker>()
            .ActivateOnEnter<RhinoWreckerKB>()
            .ActivateOnEnter<RhinoAttack>()
            .ActivateOnEnter<Orogeny>()
            .ActivateOnEnter<Mildew>();
        AddSaplingPhase();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1400, SortOrder = 14)]
public sealed class LumberJack(WorldState ws, Actor primary) : PyrosNM(ws, primary);
