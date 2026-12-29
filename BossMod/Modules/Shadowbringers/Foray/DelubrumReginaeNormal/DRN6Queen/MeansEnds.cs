namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN6Queen;

sealed class MeansEnds(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCross cross = new(60f, 5f);
    private readonly List<AOEInstance> _crosses = [with(2)];
    private AOEInstance[]? _locked;
    private bool _edict;

    public int Revision { get; private set; }
    public ReadOnlySpan<AOEInstance> Crosses => CollectionsMarshal.AsSpan(_crosses);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (!_edict || _crosses.Count == 0 || Module.FindComponent<Chess>()?.Locked(slot) != true)
        {
            return Crosses;
        }
        // A player's lock must not alter previews queried for other alliance slots.
        if (_locked == null)
        {
            _locked = _crosses.ToArray();
            foreach (ref var aoe in _locked.AsSpan())
            {
                aoe.Risky = true;
            }
        }
        return _locked;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID != (uint)SID.MovementIndicator || status.Extra is < 0xE2 or > 0xE4
            || actor.OID is not ((uint)OID.QueensKnight or (uint)OID.QueensWarrior or (uint)OID.QueensGunner or (uint)OID.QueensSoldier))
        {
            return;
        }
        // The counter decreases while the guard is moving. Its first value
        // describes the destination, even when later updates use a partial step.
        if (!_crosses.Exists(a => a.ActorID == actor.InstanceID))
        {
            var destination = actor.Position + (status.Extra - 0xE1) * 10f * actor.Rotation.ToDirection();
            Add(actor, destination.Quantized(), actor.Rotation, WorldState.FutureTime(_edict ? 22d : 11.7d), !_edict);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = (AID)spell.Action.ID;
        if (id is AID.QueensWill or AID.QueensEdict)
        {
            _edict = id == AID.QueensEdict;
            _crosses.Clear();
            Changed();
        }
        else if (IsCross(id))
        {
            _crosses.RemoveAll(a => a.ActorID == caster.InstanceID);
            Add(caster, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), true);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (IsCross((AID)spell.Action.ID))
        {
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    public override void Update()
    {
        for (var i = _crosses.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _crosses[i].Activation.AddSeconds(1d))
            {
                _crosses.RemoveAt(i);
                Changed();
            }
        }
    }

    private static bool IsCross(AID id) => id is AID.EndsKnight or AID.EndsSoldier or AID.MeansGunner or AID.MeansWarrior;

    private void Add(Actor actor, WPos pos, Angle rot, DateTime at, bool risky)
    {
        _crosses.Add(new(cross, pos, rot, at, risky: risky, actorID: actor.InstanceID, shapeDistance: cross.Distance(pos, rot)));
        Changed();
    }

    private void Remove(Actor actor)
    {
        if (_crosses.Count > 0 && _crosses.RemoveAll(a => a.ActorID == actor.InstanceID) != 0)
        {
            Changed();
        }
    }

    private void Changed()
    {
        ++Revision;
        _locked = null;
    }
}
