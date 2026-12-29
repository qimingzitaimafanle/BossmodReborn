namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN6Queen;

sealed class Chess(BossModule module) : Components.GenericAOEs(module)
{
    private sealed class Edict(ulong actorID, uint status, bool locked, int distance, DateTime activation, (int X, int Z) origin)
    {
        public readonly ulong ActorID = actorID;
        public readonly uint Status = status;
        public readonly bool Locked = locked;
        public readonly int Distance = distance;
        public readonly DateTime Activation = activation;
        public (int X, int Z) Origin = origin;
        public int Revision = -1;
        public readonly List<AOEInstance> Tiles = [];
        public ShapeDistance? Forbidden;
    }

    private readonly MeansEnds _guards = module.FindComponent<MeansEnds>()!;
    private readonly Edict?[] _edicts = new Edict?[PartyState.MaxAllianceSize];
    private static readonly AOEShapeRect tile = new(5f, 5f, 5f, invertForbiddenZone: true);

    public bool Locked(int slot) => (uint)slot < _edicts.Length && _edicts[slot] is { Locked: true };

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if ((uint)slot >= _edicts.Length || _edicts[slot] is not { } edict || edict.ActorID != actor.InstanceID)
        {
            return [];
        }
        var origin = edict.Locked ? edict.Origin : Cell(actor.Position);
        if (edict.Origin != origin || edict.Revision != _guards.Revision)
        {
            edict.Origin = origin;
            edict.Revision = _guards.Revision;
            edict.Tiles.Clear();
            edict.Forbidden = null;
            for (var x = -2; x <= 2; ++x)
            {
                for (var z = -2; z <= 2; ++z)
                {
                    if (Math.Abs(x - origin.X) + Math.Abs(z - origin.Z) != edict.Distance)
                    {
                        continue;
                    }
                    var pos = Arena.Center + new WDir(x * 10f, z * 10f);
                    if (!InCross(pos))
                    {
                        edict.Tiles.Add(new(tile, pos, default, edict.Activation, Colors.SafeFromAOE, edict.Locked));
                    }
                }
            }
            if (edict.Locked && edict.Tiles.Count > 0)
            {
                var outside = new ShapeDistance[edict.Tiles.Count];
                for (var i = 0; i < outside.Length; ++i)
                {
                    outside[i] = tile.Distance(edict.Tiles[i].Origin, default);
                }
                edict.Forbidden = new SDIntersection(outside);
            }
        }
        return CollectionsMarshal.AsSpan(edict.Tiles);
    }

    private bool InCross(WPos pos)
    {
        foreach (ref readonly var cross in _guards.Crosses)
        {
            if (cross.Check(pos))
            {
                return true;
            }
        }
        return false;
    }

    private (int X, int Z) Cell(WPos pos)
    {
        var offset = pos - Arena.Center;
        return ((int)MathF.Round(offset.X / 10f), (int)MathF.Round(offset.Z / 10f));
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var id = status.ID;
        var locked = id is >= (uint)SID.YourMove2Squares and <= (uint)SID.YourMove4Squares;
        if (!locked && id is not (>= (uint)SID.MovementEdict2 and <= (uint)SID.MovementEdict4))
        {
            return;
        }
        var slot = Raid.FindSlot(actor.InstanceID);
        if ((uint)slot >= _edicts.Length)
        {
            return;
        }
        var prior = _edicts[slot];
        if (prior?.ActorID == actor.InstanceID && prior.Locked && !locked)
        {
            return;
        }
        var distance = 2 + (int)(id - (locked ? (uint)SID.YourMove2Squares : (uint)SID.MovementEdict2));
        // A refresh of Your Move doesn't establish a new starting square.
        var origin = prior?.ActorID == actor.InstanceID && prior.Locked ? prior.Origin : Cell(actor.Position);
        var at = status.ExpireAt == DateTime.MaxValue || status.ExpireAt <= WorldState.CurrentTime
            ? WorldState.FutureTime(locked ? 10d : 22d)
            : locked ? status.ExpireAt : status.ExpireAt.AddSeconds(10d);
        _edicts[slot] = new(actor.InstanceID, id, locked, distance, at, origin);
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if ((uint)slot < _edicts.Length && _edicts[slot] is { } edict && edict.ActorID == actor.InstanceID && edict.Status == status.ID)
        {
            _edicts[slot] = null;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.QueensEdict or (uint)AID.QueensWill)
        {
            Array.Clear(_edicts);
        }
    }

    public override void Update()
    {
        for (var i = 0; i < _edicts.Length; ++i)
        {
            if (_edicts[i] is { } edict && WorldState.CurrentTime >= edict.Activation)
            {
                _edicts[i] = null;
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var tiles = ActiveAOEs(slot, actor);
        if (tiles.Length == 0)
        {
            return;
        }
        if (!Locked(slot))
        {
            hints.Add("Prepare for movement!", false);
            return;
        }
        foreach (ref readonly var square in tiles)
        {
            if (square.Check(actor.Position))
            {
                hints.Add("Move to a safe tile!", false);
                return;
            }
        }
        hints.Add("Move to a safe tile!");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Locked(slot) && ActiveAOEs(slot, actor).Length != 0 && _edicts[slot] is { Forbidden: { } zone } edict)
        {
            hints.AddForbiddenZone(zone, edict.Activation);
        }
    }
}
