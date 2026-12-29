namespace BossMod.Shadowbringers.Foray.DelubrumReginae;

// A helper fires into one turret, then each relay fires along its own facing.
// Build each chain independently: the other helper or one of the turrets can be missing.
abstract class NormalTurretsTour(BossModule module, uint turretOID, uint first, uint relay, uint last)
    : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(6)];
    private readonly Dictionary<ulong, ulong> _sources = [];
    private static readonly AOEShapeRect finalShot = new(50f, 3f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != first)
        {
            return;
        }
        var delta = spell.LocXZ - caster.Position;
        var at = Module.CastFinishAt(spell);
        Add(caster, new(delta.Length(), 3f), Angle.FromDirection(delta), at, caster.InstanceID);
        Predict(spell.LocXZ, at, caster.InstanceID);
    }

    private void Predict(WPos target, DateTime at, ulong source)
    {
        var turrets = Module.Enemies(turretOID);
        var turret = turrets.Find(t => t.Position.AlmostEqual(target, 1f));
        while (turret != null && !_sources.ContainsKey(turret.InstanceID))
        {
            Actor? next = null;
            var distance = 50f;
            var pos = turret.Position;
            var dir = turret.Rotation;
            foreach (var other in turrets)
            {
                // Only an aligned turret can deflect the shot, not every turret hit by its width.
                if (other != turret && other.Position.InRect(pos, dir, distance, 0f, 0.5f))
                {
                    next = other;
                    distance = (other.Position - pos).Length();
                }
            }
            at = at.AddSeconds(0.6d);
            Add(turret, next == null ? finalShot : new(distance, 3f), dir, at, source);
            turret = next;
        }
    }

    private void Add(Actor actor, AOEShapeRect shape, Angle rotation, DateTime activation, ulong source)
    {
        var pos = actor.Position;
        _sources[actor.InstanceID] = source;
        _aoes.Add(new(shape, pos, rotation, activation, actorID: actor.InstanceID, shapeDistance: shape.Distance(pos, rotation)));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id == first || id == relay || id == last)
        {
            var key = caster.InstanceID;
            _sources.Remove(key, out var source);
            _aoes.RemoveAll(a => a.ActorID == key);
            if (id != last)
            {
                Predict(spell.TargetXZ, WorldState.CurrentTime, source != 0 ? source : key);
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == first && !spell.EventHappened && _aoes.Exists(a => a.ActorID == caster.InstanceID && a.Activation > WorldState.FutureTime(0.25d)))
        {
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                var id = _aoes[i].ActorID;
                if (_sources[id] == caster.InstanceID)
                {
                    _sources.Remove(id);
                    _aoes.RemoveAt(i);
                }
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (_sources.Remove(actor.InstanceID))
        {
            _aoes.RemoveAll(a => a.ActorID == actor.InstanceID);
        }
    }

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _aoes[i].Activation.AddSeconds(0.8d))
            {
                _sources.Remove(_aoes[i].ActorID);
                _aoes.RemoveAt(i);
            }
        }
    }

    protected void Reset()
    {
        _aoes.Clear();
        _sources.Clear();
    }
}
