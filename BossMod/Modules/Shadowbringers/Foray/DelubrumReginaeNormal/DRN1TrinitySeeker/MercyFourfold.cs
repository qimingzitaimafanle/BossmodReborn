namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN1TrinitySeeker;

sealed class MercyFourfold(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(4)];
    private static readonly AOEShapeCone cone = new(50f, 90f.Degrees());
    private const double Interval = 1.9d;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => CollectionsMarshal.AsSpan(_aoes)[..Math.Min(2, _aoes.Count)];

    private void Refresh(DateTime first)
    {
        // The four telegraphs are ~3.2s apart, but the actual cuts are only ~1.9s apart.
        // Keep a single clock for the sequence, then resync to each helper cast.
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        for (var i = 0; i < aoes.Length; ++i)
        {
            ref var aoe = ref aoes[i];
            aoe.Activation = first.AddSeconds(i * Interval);
            aoe.Color = i == 0 && aoes.Length > 1 ? Colors.Danger : default;
            aoe.Risky = i == 0 || !aoes[0].Rotation.AlmostEqual(aoe.Rotation + 180f.Degrees(), Angle.DegToRad);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (actor != Module.PrimaryActor || status.ID != (uint)SID.Mercy || _aoes.Count >= 4)
        {
            return;
        }

        var offset = status.Extra switch
        {
            0xF7 => -45f.Degrees(),
            0xF8 => -135f.Degrees(),
            0xF9 => 45f.Degrees(),
            0xFA => 135f.Degrees(),
            _ => default
        };
        if (offset == default)
        {
            return;
        }
        var pos = actor.Position.Quantized();
        var rot = (actor.CastInfo?.Rotation ?? actor.Rotation) + offset;
        if (_aoes.Count > 0 && _aoes[^1].Rotation.AlmostEqual(rot, Angle.DegToRad))
        {
            return;
        }
        var first = _aoes.Count == 0 ? WorldState.FutureTime(15d) : _aoes[0].Activation;
        _aoes.Add(new(cone, pos, rot, shapeDistance: cone.Distance(pos, rot)));
        Refresh(first);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MercyFourfold)
        {
            Refresh(Module.CastFinishAt(spell, 0.2d));
        }
        else if (spell.Action.ID == (uint)AID.MercyFourfoldAOE)
        {
            var rot = spell.Rotation;
            var pos = spell.LocXZ;
            // The cast is authoritative even on a late join or a missing direction status.
            var next = _aoes.FindIndex(a => a.Rotation.AlmostEqual(rot, 0.1f));
            if (next >= 0)
            {
                _aoes.RemoveRange(0, next + 1);
            }
            _aoes.Insert(0, new(cone, pos, rot, actorID: caster.InstanceID, shapeDistance: cone.Distance(pos, rot)));
            Refresh(Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MercyFourfoldAOE && _aoes.Count > 0)
        {
            _aoes.RemoveAt(0);
            Refresh(WorldState.FutureTime(Interval));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && spell.Action.ID == (uint)AID.MercyFourfoldAOE && _aoes.Count > 0
            && _aoes[0].ActorID == caster.InstanceID && _aoes[0].Activation > WorldState.FutureTime(0.25d))
        {
            _aoes.RemoveAt(0);
            Refresh(WorldState.FutureTime(Interval));
        }
    }

    public override void Update()
    {
        if (_aoes.Count > 0 && WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(0.6d))
        {
            _aoes.RemoveAt(0);
            if (_aoes.Count > 0)
            {
                Refresh(_aoes[0].Activation);
            }
        }
    }
}
