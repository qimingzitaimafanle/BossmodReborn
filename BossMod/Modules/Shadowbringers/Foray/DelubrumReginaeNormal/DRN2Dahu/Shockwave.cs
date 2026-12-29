namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN2Dahu;

sealed class Shockwave(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(2)];
    private static readonly AOEShapeCone cone = new(20f, 90f.Degrees());

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var first = spell.Action.ID is (uint)AID.LeftSidedShockwaveFirst or (uint)AID.RightSidedShockwaveFirst;
        if (!first && spell.Action.ID is not ((uint)AID.LeftSidedShockwaveSecond or (uint)AID.RightSidedShockwaveSecond))
        {
            return;
        }

        // The short second cast can arrive without the first on a late join.
        _aoes.Clear();
        var pos = spell.LocXZ;
        var rot = spell.Rotation;
        var activation = Module.CastFinishAt(spell);
        _aoes.Add(new(cone, pos, rot, activation, first ? Colors.Danger : default, shapeDistance: cone.Distance(pos, rot)));
        if (first)
        {
            rot += 180f.Degrees();
            _aoes.Add(new(cone, pos, rot, activation.AddSeconds(2.6d), risky: false, shapeDistance: cone.Distance(pos, rot)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.LeftSidedShockwaveSecond or (uint)AID.RightSidedShockwaveSecond)
        {
            _aoes.Clear();
        }
        else if (spell.Action.ID is (uint)AID.LeftSidedShockwaveFirst or (uint)AID.RightSidedShockwaveFirst && _aoes.Count == 2)
        {
            if (!spell.EventHappened && WorldState.FutureTime(0.3d) < _aoes[0].Activation)
            {
                _aoes.Clear();
                return;
            }
            _aoes.RemoveAt(0);
            _aoes.Ref(0).Risky = true;
        }
    }

    public override void Update()
    {
        if (_aoes.Count != 0 && WorldState.CurrentTime > _aoes[^1].Activation.AddSeconds(0.5d))
        {
            _aoes.Clear();
        }
    }
}
