namespace BossMod.Stormblood.Foray.Anemos;

// A FATE marker can land outside the party, including when the local player is solo.
abstract class AnemosSpread(BossModule module, uint aid, float radius) : Components.SpreadFromCastTargets(module, aid, radius)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        foreach (var spread in Spreads)
        {
            if (spread.Target != actor || actor.IsDeadOrDestroyed)
                continue;
            foreach (var other in WorldState.Actors)
            {
                if (other != actor && other.Type == ActorType.Player && other.InCombat && !other.IsDead && other.Position.InCircle(actor.Position, spread.Radius))
                {
                    hints.Add("Spread!");
                    return;
                }
            }
        }
        base.AddHints(slot, actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var spread in Spreads)
        {
            if (spread.Target.IsDeadOrDestroyed)
                continue;
            var avoid = spread.Radius + ExtraAISpreadThreshold;
            if (spread.Target == actor)
            {
                foreach (var other in WorldState.Actors)
                    if (other.Type == ActorType.Player && other.InCombat && !other.IsDead && Raid.FindSlot(other.InstanceID) < 0 && Arena.InBounds(other.Position))
                        hints.AddForbiddenZone(new SDCircle(other.Position.Quantized(), avoid), spread.Activation);
            }
            else if (Raid.WithSlot().Length < 2) // GenericStackSpread skips movement zones in this case.
                hints.AddForbiddenZone(new SDCircle(spread.Target.Position.Quantized(), avoid), spread.Activation);
        }
    }
}

// These instant attacks can hit along the boss's facing even when its current target is behind it.
abstract class FacingCleave(BossModule module, uint aid, AOEShape shape) : Components.Cleave(module, aid, shape, activeWhileCasting: false)
{
    public override List<(Actor origin, Actor target, Angle angle)> OriginsAndTargets()
    {
        var boss = Module.PrimaryActor;
        if (boss.IsDeadOrDestroyed || !boss.InCombat || !boss.IsTargetable || boss.CastInfo != null || boss.TargetID is 0 or 0xE0000000)
            return [];
        // If the aggro target isn't loaded, keep the facing preview without exempting any visible player.
        return [(boss, WorldState.Actors.Find(boss.TargetID) ?? boss, boss.Rotation)];
    }
}

// Single hits follow aggro. A multi-hit sequence repeats on the original cast target.
abstract class FollowUpHits(BossModule module, uint trigger, uint aid, double delay, int repeats = 1, double interval = 0d,
    AIHints.PredictedDamageType damageType = AIHints.PredictedDamageType.None) : Components.CastCounter(module, aid)
{
    private ulong _lockedTarget;
    private int _remaining;
    private DateTime _next;
    private ulong Target => _lockedTarget != 0 ? _lockedTarget : Module.PrimaryActor.TargetID;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
            return;
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == trigger)
        {
            _lockedTarget = repeats > 1 ? spell.MainTargetID : 0;
            _remaining = repeats;
            _next = WorldState.FutureTime(delay);
        }
        else if (spell.Action.ID == WatchedAction && _remaining > 0)
        {
            --_remaining;
            _next = WorldState.FutureTime(interval);
        }
    }

    public override void Update()
    {
        if (_remaining > 0 && (_next < WorldState.FutureTime(-0.5d) || Module.PrimaryActor.IsDeadOrDestroyed ||
            _lockedTarget != 0 && WorldState.Actors.Find(_lockedTarget) is not { IsDead: false }))
            _remaining = 0;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_remaining > 0 && Target == actor.InstanceID)
            hints.Add("Follow-up hit on you!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_remaining == 0)
            return;
        var targetSlot = Raid.FindSlot(Target);
        if (targetSlot >= 0)
            hints.AddPredictedDamage(new BitMask().WithBit(targetSlot), _next, damageType);
    }
}

// A cast followed by an instant point-blank attack. Resync on the first hit, even if we missed the cast start.
abstract class FollowUpCircle(BossModule module, uint trigger, uint aid, float radius, double delay) : Components.GenericAOEs(module, aid)
{
    private readonly AOEShapeCircle _circle = new(radius);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == trigger)
            _aoe = [new(_circle, spell.LocXZ, activation: Module.CastFinishAt(spell, delay))];
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && spell.Action.ID == trigger && !spell.EventHappened)
            _aoe = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
            return;
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == trigger)
            _aoe = [new(_circle, caster.Position.Quantized(), activation: WorldState.FutureTime(delay))];
        else if (spell.Action.ID == WatchedAction)
            _aoe = [];
    }

    public override void Update()
    {
        if (_aoe.Length != 0 && (Module.PrimaryActor.IsDeadOrDestroyed || _aoe[0].Activation < WorldState.FutureTime(-0.5d)))
            _aoe = [];
    }
}
