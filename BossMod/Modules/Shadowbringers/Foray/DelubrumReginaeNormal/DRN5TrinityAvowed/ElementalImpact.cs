namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN5TrinityAvowed;

sealed class ElementalImpact(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(4)];
    private static readonly AOEShapeCircle circle = new(20f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.ElementalImpactVisual1 or (uint)AID.ElementalImpactVisual2)
        {
            var pos = spell.LocXZ;
            _aoes.Add(new(circle, pos, default, Module.CastFinishAt(spell, 0.3d), actorID: caster.InstanceID, shapeDistance: circle.Distance(pos, default)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && spell.Action.ID is (uint)AID.ElementalImpactVisual1 or (uint)AID.ElementalImpactVisual2)
        {
            _aoes.RemoveAll(a => a.ActorID == caster.InstanceID && a.Activation > WorldState.FutureTime(0.6d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ElementalImpact1 or (uint)AID.ElementalImpact2 or (uint)AID.ElementalImpact3 or (uint)AID.ElementalImpact4)
        {
            // A separate helper, at the same location, resolves each proximity hit.
            _aoes.RemoveAll(a => a.Origin.AlmostEqual(caster.Position, 1f));
        }
    }

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _aoes[i].Activation.AddSeconds(0.8d))
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class ElementalImpactTemperature(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(22f);
    private readonly PlayerTemperatures _temps = module.FindComponent<PlayerTemperatures>()!;
    private readonly Dictionary<ulong, (Temperature Required, WPos Position, DateTime At)> _orbs = [];
    private readonly AOEInstance[]?[] _cache = new AOEInstance[]?[5];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_orbs.Count == 0 || (uint)slot >= PartyState.MaxAllianceSize)
        {
            return [];
        }
        var temp = _temps[slot];
        return _cache[(int)temp] ??= Build(temp);
    }

    private AOEInstance[] Build(Temperature temp)
    {
        var matching = new List<Polygon>(2);
        var other = new List<Polygon>(4);
        var at = DateTime.MaxValue;
        foreach (var orb in _orbs.Values)
        {
            (orb.Required == temp ? matching : other).Add(new(orb.Position, 22f, 64));
            if (orb.At < at)
            {
                at = orb.At;
            }
        }

        // Require exactly one matching blast, excluding overlap with every other
        // element. Never invert an empty polygon or force several disjoint circles.
        if (_orbs.Count == 4 && matching.Count is 1 or 2)
        {
            var center = Arena.Center;
            var shape = new AOEShapeCustom(center, [matching[0]], other, matching.Count == 2 ? [matching[1]] : null,
                OperandType.Xor, invertForbiddenZone: true);
            if (shape.Polygon.Parts.Count > 0)
            {
                return [new(shape, center, default, at, Colors.SafeFromAOE, shapeDistance: shape.Distance(center, default))];
            }
        }

        var aoes = new AOEInstance[_orbs.Count];
        var i = 0;
        foreach (var (id, orb) in _orbs)
        {
            var match = orb.Required == temp;
            aoes[i++] = new(circle, orb.Position, default, orb.At, match ? Colors.SafeFromAOE : default, !match, id, circle.Distance(orb.Position, default));
        }
        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var required = spell.Action.ID switch
        {
            (uint)AID.ChillBlast => Temperature.Hot1,
            (uint)AID.HeatedBlast => Temperature.Cold1,
            (uint)AID.FreezingBlast => Temperature.Hot2,
            (uint)AID.SearingBlast => Temperature.Cold2,
            _ => Temperature.None
        };
        if (required != Temperature.None)
        {
            _orbs[caster.InstanceID] = (required, spell.LocXZ, Module.CastFinishAt(spell));
            Array.Clear(_cache);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (_orbs.Remove(caster.InstanceID))
        {
            Array.Clear(_cache);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        foreach (ref readonly var aoe in ActiveAOEs(slot, actor))
        {
            if (!aoe.Risky)
            {
                continue;
            }
            if (aoe.Color == Colors.SafeFromAOE)
            {
                hints.Add("Get hit by correct AOE!", !aoe.Check(actor.Position));
            }
            else if (aoe.Check(actor.Position))
            {
                hints.Add(WarningText);
                return;
            }
        }
    }
}
