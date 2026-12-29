namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN5TrinityAvowed;

sealed class AllegiantArsenal(BossModule module) : Components.GenericAOEs(module)
{
    private AOEInstance[] _aoe = [];
    private static readonly AOEShapeCone cone = new(70f, 135f.Degrees());
    private static readonly AOEShapeCircle circle = new(10f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = (AID)spell.Action.ID;
        AOEShape? shape = id switch
        {
            AID.AllegiantArsenalBow or AID.AllegiantArsenalSword or AID.InfernalSlash or AID.Flashvane => cone,
            AID.AllegiantArsenalStaff or AID.FuryOfBozja => circle,
            _ => null
        };
        if (shape != null)
        {
            var pos = spell.LocXZ;
            var rot = spell.Rotation + (id == AID.AllegiantArsenalSword ? 180f.Degrees() : default);
            var at = Module.CastFinishAt(spell, IsSwitch(id) ? 8.1d : 0d);
            _aoe = [new(shape, pos, rot, at, shapeDistance: shape.Distance(pos, rot))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        var id = (AID)spell.Action.ID;
        if (id is AID.InfernalSlash or AID.Flashvane or AID.FuryOfBozja || IsSwitch(id) && !spell.EventHappened && _aoe.Length != 0 && _aoe[0].Activation > WorldState.FutureTime(8.4d))
        {
            _aoe = [];
        }
    }

    public override void Update()
    {
        if (_aoe.Length != 0 && WorldState.CurrentTime > _aoe[0].Activation.AddSeconds(1d))
        {
            _aoe = [];
        }
    }

    private static bool IsSwitch(AID id) => id is AID.AllegiantArsenalBow or AID.AllegiantArsenalSword or AID.AllegiantArsenalStaff;
}
