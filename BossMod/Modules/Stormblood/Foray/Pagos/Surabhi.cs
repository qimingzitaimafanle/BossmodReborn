namespace BossMod.Stormblood.Foray.Pagos.Surabhi;

public enum OID : uint
{
    Boss = 0x236A, // R4.8
    Icefall = 0x236B, // R0.9
    Helper = 0x236C
}

public enum AID : uint
{
    DisorientingGroan = 11568, // instant, range 15+R
    HypothermalCombustion = 11569, // Icefall->self, range 6+R
    CrumblingCrustVisual = 11570,
    CrumblingCrust = 11571, // Helper->location, five separate casts
    Heave = 11572,
    Earthquake = 11573, // range 50+R, knockback 10
    Khoomii = 11574 // instant, range 16+R, pull
}

sealed class GroanCombo(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _groan = new(19.8f), _khoomii = new(20.8f);
    private AOEInstance[] _aoes = [];
    private DateTime _afterEarthquake;
    private DateTime _pullAt;
    private int _icefalls;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoes;
    public bool PullActive => _aoes.Length != 0 && _aoes[0].Shape == _khoomii;

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        // The same animation also introduces Crumbling Crust after Earthquake.
        if (actor == Module.PrimaryActor && id == 1222 && WorldState.CurrentTime > _afterEarthquake)
        {
            _aoes = [new(_groan, actor.Position, activation: WorldState.FutureTime(1.07d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }
        switch (spell.Action.ID)
        {
            case (uint)AID.DisorientingGroan:
                _aoes = [];
                _icefalls = 0;
                _pullAt = WorldState.FutureTime(2.1d);
                break;
            case (uint)AID.Khoomii:
                _aoes = [];
                _pullAt = default;
                break;
            case (uint)AID.Earthquake:
                _afterEarthquake = WorldState.FutureTime(15d);
                break;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        // Four icefalls only explode. The fifth identifies the wave with a pull.
        if (actor.OID == (uint)OID.Icefall && actor.FateID == Module.PrimaryActor.FateID && WorldState.CurrentTime < _pullAt && ++_icefalls == 5)
        {
            _aoes = [new(_khoomii, Module.PrimaryActor.Position, activation: _pullAt)];
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor)
        {
            _aoes = [];
            _pullAt = default;
        }
    }

    public override void Update()
    {
        if (_aoes.Length != 0)
        {
            _aoes[0].Origin = Module.PrimaryActor.Position;
            if (WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(0.3d))
            {
                _aoes = [];
            }
        }
    }
}

sealed class KhoomiiPull(BossModule module) : Components.GenericKnockback(module)
{
    private readonly GroanCombo _combo = module.FindComponent<GroanCombo>()!;
    private readonly Knockback[] _pull = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (!_combo.PullActive)
        {
            return [];
        }
        ref readonly var aoe = ref _combo.ActiveAOEs(slot, actor)[0];
        _pull[0] = new(aoe.Origin, 30f, aoe.Activation, aoe.Shape, kind: Kind.TowardsOrigin);
        return _pull;
    }
}

sealed class HypothermalCombustion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HypothermalCombustion, HypothermalCombustion.Radius)
{
    public const float Radius = 6.9f;
}

sealed class CrumblingCrust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrumblingCrust, 3f);
sealed class Heave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heave, new AOEShapeCone(13.8f, 60f.Degrees()));
sealed class Earthquake(BossModule module) : PagosRaidwide(module, 54.8f, [(uint)AID.Earthquake], "Raidwide + knockback");

// Icefalls in this wave explode about 2.8s after the knockback. Use only their
// actual casts, since the positions and number of surviving icefalls can vary.
sealed class EarthquakeKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Earthquake, 10f, shape: new AOEShapeCircle(54.8f))
{
    private readonly HypothermalCombustion _icefalls = module.FindComponent<HypothermalCombustion>()!;

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        foreach (ref readonly var ice in _icefalls.ActiveCasters)
        {
            if (Casters.Count != 0 && ice.Activation >= Casters[0].Activation && ice.Check(pos))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var icefalls = _icefalls.ActiveCasters;
        if (Casters.Count == 0 || icefalls.IsEmpty || IsImmune(slot, Casters[0].Activation))
        {
            return;
        }
        var kb = Casters[0];
        var origins = new WPos[icefalls.Length];
        var count = 0;
        foreach (ref readonly var ice in icefalls)
        {
            if (ice.Activation >= kb.Activation)
            {
                origins[count++] = ice.Origin;
            }
        }
        if (count > 0)
        {
            var fate = WorldState.Client.ActiveFate;
            hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOriginPlusAOECircles(new(fate.Center.XZ()), kb.Origin, kb.Distance, fate.Radius, origins, HypothermalCombustion.Radius, count), kb.Activation);
        }
    }
}

sealed class SurabhiStates : PagosStates
{
    public SurabhiStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<HypothermalCombustion>()
            .ActivateOnEnter<CrumblingCrust>()
            .ActivateOnEnter<Heave>()
            .ActivateOnEnter<Earthquake>()
            .ActivateOnEnter<EarthquakeKnockback>()
            .ActivateOnEnter<GroanCombo>()
            .ActivateOnEnter<KhoomiiPull>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1352, SortOrder = 9)]
public sealed class Surabhi(WorldState ws, Actor primary) : PagosNM(ws, primary);
