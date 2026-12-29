namespace BossMod.Shadowbringers.Foray.DelubrumReginae;

// The tether identifies the real avatars before they finish moving. Preview their
// positions, but only commit the AI to dodging when the actual Pawn Off casts lock.
abstract class NormalPawnOff(BossModule module, uint avatar, uint soldier, uint reveal, uint real, uint fake)
    : Components.SimpleAOEs(module, real, 20f)
{
    private readonly List<AOEInstance> _preview = [with(2)];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (source.OID == avatar && tether.ID == 30 && WorldState.Actors.Find(tether.Target)?.OID == soldier)
        {
            Preview(source, 16.3d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (caster.OID == avatar && spell.Action.ID == reveal)
        {
            Preview(caster, 11.2d);
        }
    }

    private void Preview(Actor actor, double delay)
    {
        _preview.RemoveAll(a => a.ActorID == actor.InstanceID);
        _preview.Add(new(Shape, actor.Position, activation: WorldState.FutureTime(delay), risky: false, actorID: actor.InstanceID));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction || spell.Action.ID == fake)
        {
            _preview.RemoveAll(a => a.ActorID == caster.InstanceID);
        }
        base.OnCastStarted(caster, spell);
    }

    public override void Update()
    {
        for (var i = _preview.Count - 1; i >= 0; --i)
        {
            ref var aoe = ref _preview.Ref(i);
            if (WorldState.Actors.Find(aoe.ActorID) is not { IsDeadOrDestroyed: false } actor || WorldState.CurrentTime >= aoe.Activation)
            {
                _preview.RemoveAt(i);
            }
            else
            {
                aoe.Origin = actor.Position;
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => Casters.Count != 0 ? base.ActiveAOEs(slot, actor) : CollectionsMarshal.AsSpan(_preview);
}
