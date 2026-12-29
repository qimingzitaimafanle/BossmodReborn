namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN5TrinityAvowed;

sealed class ShimmeringShot(BossModule module) : Components.GenericAOEs(module)
{
    private readonly PlayerTemperatures _temps = module.FindComponent<PlayerTemperatures>()!;
    private readonly Dictionary<ulong, (Temperature Required, int Row, DateTime At)> _arrows = [];
    private readonly AOEInstance[][] _tiles = new AOEInstance[5][];
    private static readonly AOEShapeRect tile = new(5f, 5f, 5f, invertForbiddenZone: true);
    private byte _layout;
    private bool _inverted;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _tiles[(int)_temps[slot]];

    public override void OnActorCreated(Actor actor)
    {
        var temp = actor.OID switch
        {
            (uint)OID.GlacierArrow => Temperature.Hot2,
            (uint)OID.SparkArrow => Temperature.Cold1,
            (uint)OID.FrostArrow => Temperature.Hot1,
            (uint)OID.FlameArrow => Temperature.Cold2,
            _ => Temperature.None
        };
        if (temp != Temperature.None)
        {
            var row = (int)MathF.Round((actor.Position.Z + 82f) / 10f) + 2;
            if (row is >= 0 and < 5)
            {
                _arrows[actor.InstanceID] = (temp, row, WorldState.FutureTime(11.15d));
                Rebuild();
            }
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is not (0x14 or 0x15))
        {
            return;
        }
        if (state is 0x00200010u or 0x00020001u)
        {
            _layout = index;
            _inverted = state == 0x00020001u;
            Rebuild();
        }
        else if (index == _layout && state is 0x00080004u or 0x00040004u)
        {
            Reset();
        }
    }

    private void Rebuild()
    {
        Array.Clear(_tiles);
        if (_layout == 0)
        {
            return;
        }
        // Rows are numbered north to south at BOTH ends. Traversing a path in
        // reverse uses the inverse permutation. Mirroring swaps the two tables.
        var eastToWest = _layout == 0x14;
        ReadOnlySpan<int> rows = eastToWest != _inverted ? [2, 0, 4, 1, 3] : [1, 3, 0, 4, 2];
        foreach (var (id, arrow) in _arrows)
        {
            var pos = new WPos(eastToWest ? -292f : -252f, -102f + 10f * rows[arrow.Row]);
            _tiles[(int)arrow.Required] = [new(tile, pos, default, arrow.At, Colors.SafeFromAOE, actorID: id, shapeDistance: tile.Distance(pos, default))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ChillArrow or (uint)AID.FreezingArrow or (uint)AID.HeatedArrow or (uint)AID.SearingArrow)
        {
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        if (_arrows.Remove(actor.InstanceID))
        {
            if (_arrows.Count == 0)
            {
                Reset();
            }
            else
            {
                Rebuild();
            }
        }
    }

    private void Reset()
    {
        _arrows.Clear();
        Array.Clear(_tiles);
        _layout = 0;
    }

    public override void Update()
    {
        foreach (var arrow in _arrows.Values)
        {
            if (WorldState.CurrentTime > arrow.At.AddSeconds(1d))
            {
                Reset();
                break;
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var aoes = ActiveAOEs(slot, actor);
        if (aoes.Length > 0)
        {
            hints.Add("Stand in correct tile!", !aoes[0].Check(actor.Position));
        }
    }
}
