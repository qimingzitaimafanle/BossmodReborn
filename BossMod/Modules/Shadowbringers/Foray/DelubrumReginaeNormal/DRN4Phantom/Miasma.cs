namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN4Phantom;

// Each edge object telegraphs a lane before the helpers begin casting. A later
// wave can have several lanes and another mechanic between Weave and Manipulate.
sealed class MiasmaMarkers(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _markers = [with(4)];
    private static readonly AOEShapeDonut donut = new(5f, 19f);
    private static readonly AOEShapeRect rect = new(50f, 6f);
    private DateTime _timeout;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_markers);

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is not ((uint)OID.MiasmaDonut or (uint)OID.MiasmaRect))
        {
            return;
        }
        if (state == 0x00010002u)
        {
            var ring = actor.OID == (uint)OID.MiasmaDonut;
            var origin = actor.Position + (ring ? 10f : 5f) * actor.Rotation.ToDirection();
            _markers.RemoveAll(m => m.ActorID == actor.InstanceID);
            _markers.Add(new(ring ? donut : rect, origin, actor.Rotation, risky: false, actorID: actor.InstanceID));
            _timeout = WorldState.FutureTime(35d);
        }
        else if (state is 0x00040020u or 0x00040004u)
        {
            _markers.RemoveAll(m => m.ActorID == actor.InstanceID);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.SwirlingMiasmaFirst or (uint)AID.CreepingMiasma)
        {
            _markers.RemoveAll(m => m.Origin.AlmostEqual(spell.LocXZ, 1f));
        }
        else if (spell.Action.ID == (uint)AID.WeaveMiasma)
        {
            _markers.Clear();
        }
    }

    public override void OnActorDestroyed(Actor actor) => _markers.RemoveAll(m => m.ActorID == actor.InstanceID);

    public override void Update()
    {
        if (_markers.Count > 0 && WorldState.CurrentTime > _timeout)
        {
            _markers.Clear();
        }
    }
}

sealed class SwirlingMiasma(BossModule module) : Components.SimpleExaflare(module, new AOEShapeDonut(5f, 19f), (uint)AID.SwirlingMiasmaFirst, (uint)AID.SwirlingMiasmaRest, 6f, 1.6d, 8, 2, locationBased: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.SwirlingMiasmaRest)
        {
            base.OnCastStarted(caster, spell);
            return;
        }
        var pos = spell.LocXZ;
        var at = Module.CastFinishAt(spell);
        var line = Lines.Find(l => l.Next.AlmostEqual(pos, 1f));
        if (line != null)
        {
            line.Next = pos;
            line.NextExplosion = at;
        }
        else
        {
            // A late join or missed initial cast still gives us this individual hit.
            Lines.Add(new(pos, default, at, 1.6d, 1, 1));
        }
        ++currentVersion;
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.SwirlingMiasmaFirst or (uint)AID.SwirlingMiasmaRest && !spell.EventHappened
            && Lines.RemoveAll(l => l.Next.AlmostEqual(spell.LocXZ, 1f) && l.NextExplosion > WorldState.FutureTime(0.25d)) != 0)
        {
            return;
        }
        base.OnCastFinished(caster, spell);
    }

    public override void Update()
    {
        for (var i = Lines.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > Lines[i].NextExplosion.AddSeconds(0.8d))
            {
                Lines.RemoveAt(i);
            }
        }
        base.Update();
    }
}
