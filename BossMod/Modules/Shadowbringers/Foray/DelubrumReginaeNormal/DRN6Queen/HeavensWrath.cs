namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN6Queen;

sealed class HeavensWrathAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeavensWrathKnockback, new AOEShapeRect(60f, 5f));

sealed class HeavensWrathKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private static readonly AOEShapeRect side = new(60f, 50f, -5f);
    private Knockback[] _sources = [];
    private ShapeDistance? _forbidden;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _sources;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.HeavensWrathKnockback)
        {
            return;
        }

        // LocXZ marks the start of the 60y line, not the center of the arena.
        var origin = spell.LocXZ + 30f * spell.Rotation.ToDirection();
        var at = Module.CastFinishAt(spell);
        var left = spell.Rotation + 90f.Degrees();
        var right = spell.Rotation - 90f.Degrees();
        _sources = [new(origin, 20f, at, side, left, Kind.DirForward), new(origin, 20f, at, side, right, Kind.DirForward)];
        _forbidden = new SDIntersection2(UnsafeSide(left), UnsafeSide(right));

        ShapeDistance UnsafeSide(Angle dir)
        {
            // On this side of the line, a legal start must land inside the current arena.
            var shiftedCenter = Arena.Center - 20f * dir.ToDirection();
            var outside = new SDInvertedPolygonWithHoles(new(shiftedCenter, Arena.Bounds.Shape));
            return new SDUnion([side.InvertedDistance(origin, dir), outside]);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HeavensWrathKnockback)
        {
            _sources = [];
            _forbidden = null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_forbidden != null && (uint)slot < PlayerImmunes.Length && !IsImmune(slot, _sources[0].Activation))
        {
            hints.AddForbiddenZone(_forbidden, _sources[0].Activation);
        }
    }
}
