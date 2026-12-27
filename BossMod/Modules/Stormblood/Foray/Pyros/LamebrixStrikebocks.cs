namespace BossMod.Stormblood.Foray.Pyros.LamebrixStrikebocks;

public enum OID : uint
{
    Boss = 0x248C, // R1.75
    Helper = 0x2586,
    Vangob = 0x2587, // R2.1
    IlluminatiEscapee = 0x24FC // R3.7, non-FATE
}

public enum AID : uint
{
    DonutSignal = 6840, // Helper->self, no cast
    CircleSignal = 6841, // Helper->self, no cast
    GobswipeConklops = 13534, // Boss->self, no cast, out to 50y
    GobspinWhooshdrops = 13535, // Boss->self, no cast, 8y
    GobswayRumblerocks = 13537, // 4.0s, sheet only
    Discharge = 13538, // Boss->self, no cast, spawns three Iron Kiss helpers
    IronKiss = 13539, // Helper->location, 5.0s
    GobfireShootypops = 13540, // Boss->self, 4.0s
    Plannyplot = 13541, // Boss->self, 4.0s
    DrillCannons = 13544, // Vangob->self, 3.0s
    BombSpread = 13545, // Vangob->location, 3.0s
    NeedleBurst = 13546, // Vangob->self, 3.0s
    ThunderIII = 13923 // IlluminatiEscapee->location, 3.0s or 3.6s
}

sealed class GobswayRumblerocks(BossModule module) : Components.RaidwideCast(module, (uint)AID.GobswayRumblerocks);
sealed class GobfireShootypops(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GobfireShootypops, new AOEShapeRect(51.75f, 3f));
sealed class DrillCannons(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DrillCannons, new AOEShapeRect(32.1f, 2.5f));
sealed class BombSpread(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BombSpread, 6f);
sealed class NeedleBurst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.NeedleBurst, 8.1f);
sealed class Vangob(BossModule module) : PyrosAdds(module, [(uint)OID.Vangob]);

// Discharge creates three stationary helpers slightly before or after the effect packet.
// Preview the landings until the real casts start. Plannyplot also uses this helper OID.
sealed class IronKiss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronKiss, 7f)
{
    private readonly List<Actor> _helpers = new(3);
    private readonly AOEInstance[] _preview = new AOEInstance[3];
    private DateTime _discharge;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Helper && actor.FateID == Module.PrimaryActor.FateID
            && (_discharge == default || WorldState.CurrentTime <= _discharge.AddSeconds(0.5d)))
        {
            _helpers.Add(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (caster == Module.PrimaryActor && spell.Action.ID == (uint)AID.Discharge)
        {
            _discharge = WorldState.CurrentTime;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _discharge = default;
        }
        base.OnCastStarted(caster, spell);
    }

    public override void Update()
    {
        // Keep spawns from the same frame as Discharge, including those delivered first.
        if (_discharge == default || WorldState.CurrentTime > _discharge.AddSeconds(8.5d))
        {
            _helpers.Clear();
            _discharge = default;
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (Casters.Count != 0 || _discharge == default || _helpers.Count != _preview.Length)
        {
            return base.ActiveAOEs(slot, actor);
        }
        for (var i = 0; i < _preview.Length; ++i)
        {
            var helper = _helpers[i];
            if (helper.IsDeadOrDestroyed)
            {
                return [];
            }
            _preview[i] = new(Shape, helper.Position, activation: _discharge.AddSeconds(13d), risky: false, actorID: helper.InstanceID);
        }
        return _preview;
    }
}

// A helper selects the attack ~1s into Plannyplot. The same signals also occur outside this cast.
sealed class Plannyplot(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _out = new(8f);
    private static readonly AOEShapeDonut _in = new(5f, 50f); // inner edge estimated from A10N
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => _aoe.Length != 0 && _aoe[0].Activation.AddSeconds(0.5d) >= WorldState.CurrentTime ? _aoe : [];

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.Plannyplot && ActiveAOEs(0, actor).IsEmpty)
        {
            hints.Add("Watch for the circle or donut");
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.GobswipeConklops or (uint)AID.GobspinWhooshdrops)
        {
            _aoe = [];
        }
        else if (caster.OID == (uint)OID.Helper && (spell.Action.ID is (uint)AID.DonutSignal or (uint)AID.CircleSignal)
            && Module.PrimaryActor.CastInfo is { Action.ID: (uint)AID.Plannyplot } cast)
        {
            _aoe = [new(spell.Action.ID == (uint)AID.DonutSignal ? _in : _out, cast.LocXZ, default, Module.CastFinishAt(cast, 1.16d))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Plannyplot && !spell.EventHappened)
        {
            _aoe = [];
        }
    }
}

sealed class PlannyplotKB(BossModule module) : Components.GenericKnockback(module)
{
    private readonly Plannyplot _plot = module.FindComponent<Plannyplot>()!;
    private readonly Knockback[] _kb = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        var aoes = _plot.ActiveAOEs(slot, actor);
        if (aoes.IsEmpty)
        {
            return [];
        }
        ref readonly var aoe = ref aoes[0];
        _kb[0] = new(aoe.Origin, 10f, aoe.Activation, aoe.Shape);
        return _kb;
    }
}

sealed class ThunderIII(BossModule module) : TriggerAOE(module, (uint)OID.IlluminatiEscapee, (uint)AID.ThunderIII, new AOEShapeCircle(5f));
sealed class Escapees(BossModule module) : AvoidPulls(module, (uint)OID.IlluminatiEscapee, "Illuminati escapees");

sealed class LamebrixStrikebocksStates : PyrosAddStates
{
    public LamebrixStrikebocksStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GobswayRumblerocks>()
            .ActivateOnEnter<IronKiss>()
            .ActivateOnEnter<GobfireShootypops>()
            .ActivateOnEnter<DrillCannons>()
            .ActivateOnEnter<BombSpread>()
            .ActivateOnEnter<NeedleBurst>()
            .ActivateOnEnter<Vangob>()
            .ActivateOnEnter<Plannyplot>()
            .ActivateOnEnter<PlannyplotKB>()
            .ActivateOnEnter<ThunderIII>()
            .ActivateOnEnter<Escapees>();

        LingeringCasts(3.6f)
            .ActivateOnEnter<DrillCannons>()
            .ActivateOnEnter<BombSpread>()
            .ActivateOnEnter<NeedleBurst>()
            .ActivateOnEnter<ThunderIII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1398, SortOrder = 11)]
public sealed class LamebrixStrikebocks(WorldState ws, Actor primary) : PyrosNM(ws, primary);
