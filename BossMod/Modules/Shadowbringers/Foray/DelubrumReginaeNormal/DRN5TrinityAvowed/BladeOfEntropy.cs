namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRN5TrinityAvowed;

sealed class BladeOfEntropy(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone cone = new(40f, 90f.Degrees());
    private static readonly AOEShapeCone inside = new(40f, 90f.Degrees(), invertForbiddenZone: true);
    private readonly PlayerTemperatures _temps = module.FindComponent<PlayerTemperatures>()!;
    private Temperature _required;
    private AOEInstance[] _safe = [], _danger = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => (uint)slot >= PartyState.MaxAllianceSize ? [] : _temps[slot] == _required ? _safe : _danger;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var required = spell.Action.ID switch
        {
            (uint)AID.BladeOfEntropyCold11 or (uint)AID.BladeOfEntropyCold12 => Temperature.Hot1,
            (uint)AID.BladeOfEntropyHot11 or (uint)AID.BladeOfEntropyHot12 => Temperature.Cold1,
            (uint)AID.BladeOfEntropyCold21 or (uint)AID.BladeOfEntropyCold22 => Temperature.Hot2,
            (uint)AID.BladeOfEntropyHot21 or (uint)AID.BladeOfEntropyHot22 => Temperature.Cold2,
            _ => Temperature.None
        };
        if (required != Temperature.None)
        {
            _required = required;
            var pos = spell.LocXZ;
            var rot = spell.Rotation;
            var at = Module.CastFinishAt(spell);
            _danger = [new(cone, pos, rot, at, actorID: caster.InstanceID, shapeDistance: cone.Distance(pos, rot))];
            _safe = [new(inside, pos, rot, at, Colors.SafeFromAOE, shapeDistance: inside.Distance(pos, rot))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (_danger.Length != 0 && caster.InstanceID == _danger[0].ActorID)
        {
            _danger = _safe = [];
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var aoes = ActiveAOEs(slot, actor);
        if (aoes.Length == 0)
        {
            return;
        }
        if (aoes[0].Color == Colors.SafeFromAOE)
        {
            hints.Add("Get hit by AOE!", !aoes[0].Check(actor.Position));
        }
        else if (aoes[0].Check(actor.Position))
        {
            hints.Add(WarningText);
        }
    }
}
