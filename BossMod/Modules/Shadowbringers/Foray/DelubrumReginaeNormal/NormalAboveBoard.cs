namespace BossMod.Shadowbringers.Foray.DelubrumReginae;

// Only the long fuse resolves after the party lands. Reversal swaps the
// dangerous set from bolts to bursts, including bombs created after its cast.
abstract class NormalAboveBoard(BossModule module, uint bolt, uint burst, double initialDelay, uint bombslinger,
    uint reversal, uint reversalExtra, uint aboveBoard, uint bigLong, uint smallLong) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(6)];
    private static readonly AOEShapeCircle circle = new(10f);
    private bool _reversed;
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id == bombslinger)
        {
            Reset();
        }
        else if (id == reversal || id == reversalExtra)
        {
            _reversed = true;
            _activation = Module.CastFinishAt(spell, 15.1d);
            _aoes.Clear();
            foreach (var bomb in Module.Enemies(burst))
            {
                OnActorCreated(bomb);
            }
        }
        else if (id == aboveBoard)
        {
            _activation = Module.CastFinishAt(spell, 6d);
            foreach (ref var aoe in CollectionsMarshal.AsSpan(_aoes))
            {
                aoe.Activation = _activation;
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (_reversed ? burst : bolt) && !actor.IsDeadOrDestroyed)
        {
            if (_activation == default)
            {
                _activation = WorldState.FutureTime(initialDelay);
            }
            var pos = actor.Position.Quantized();
            _aoes.Add(new(circle, pos, default, _activation, actorID: actor.InstanceID, shapeDistance: circle.Distance(pos, default)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == bigLong || spell.Action.ID == smallLong)
        {
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        if ((actor.OID == bolt || actor.OID == burst) && _aoes.RemoveAll(a => a.ActorID == actor.InstanceID) != 0 && _aoes.Count == 0)
        {
            Reset();
        }
    }

    public override void Update()
    {
        if (_activation != default && WorldState.CurrentTime > _activation.AddSeconds(1d))
        {
            Reset();
        }
    }

    protected void Reset()
    {
        _aoes.Clear();
        _activation = default;
        _reversed = false;
    }
}
