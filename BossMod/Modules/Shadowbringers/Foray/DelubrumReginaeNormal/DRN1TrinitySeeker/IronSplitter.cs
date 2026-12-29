namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN1TrinitySeeker;

sealed class IronSplitter(BossModule module) : Components.GenericAOEs(module, (uint)AID.IronSplitter)
{
    private readonly List<AOEInstance> _aoes = [with(3)];
    private static readonly AOEShape[] rings = [new AOEShapeCircle(4f), new AOEShapeDonut(8f, 12f), new AOEShapeDonut(16f, 20f),
        new AOEShapeDonut(4f, 8f), new AOEShapeDonut(12f, 16f), new AOEShapeDonut(20f, 25f)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        // Use the locked cast position, even when the actor is still moving
        // after a teleport. The three matching rings detonate together.
        var pos = Arena.Center.Quantized();
        var distance = (spell.LocXZ - pos).Length();
        var first = distance is < 4f or >= 8f and < 12f or >= 16f and < 20f ? 0 : 3;
        var at = Module.CastFinishAt(spell, 0.1d);
        _aoes.Clear();
        for (var i = first; i < first + 3; ++i)
        {
            var shape = rings[i];
            _aoes.Add(new(shape, pos, default, at, shapeDistance: shape.Distance(pos, default)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && !spell.EventHappened && _aoes.Count > 0 && WorldState.FutureTime(0.4d) < _aoes[0].Activation)
        {
            _aoes.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID is >= (uint)AID.IronSplitterTile1 and <= (uint)AID.IronSplitterSand3)
        {
            _aoes.Clear();
        }
    }

    public override void Update()
    {
        if (_aoes.Count != 0 && WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(0.5d))
        {
            _aoes.Clear();
        }
    }
}
