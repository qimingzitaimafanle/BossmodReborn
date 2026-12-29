namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN1TrinitySeeker;

sealed class MercifulMoon(BossModule module) : Components.GenericGaze(module)
{
    private Eye[] _eye = [];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor) => _eye;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.AetherialOrb)
        {
            SetEye(actor, WorldState.FutureTime(5.8d));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MercifulMoon)
        {
            SetEye(caster, Module.CastFinishAt(spell));
        }
    }

    private void SetEye(Actor actor, DateTime activation)
    {
        var loc = actor.Position.Quantized();
        _eye = [new(loc, activation, range: 50f, actorID: actor.InstanceID, eyeCenter: loc)];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MercifulMoon)
        {
            _eye = [];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MercifulMoon)
        {
            _eye = [];
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (_eye.Length != 0 && _eye[0].ActorID == actor.InstanceID)
        {
            _eye = [];
        }
    }

    public override void Update()
    {
        if (_eye.Length != 0 && WorldState.CurrentTime > _eye[0].Activation.AddSeconds(1d))
        {
            _eye = [];
        }
    }
}
