namespace BossMod.Shadowbringers.Foray.Skirmish.OfSteelAndFlame;

public enum OID : uint
{
    Boss = 0x2FAE,
    Helper = 0x233C,
    SartauvoirTheInferno = 0x2FAD,
    SartHelper = 0x2EA1
}

public enum AID : uint
{
    Exhaust = 21556, // Boss->self, 4.0s cast, range 40 width 10 rect
    MagitekRay = 21558, // Boss->location, 3.5s cast, range 6 circle
    ThermalShock = 21022, // SartHelper->self, 7.0s cast, range 30 circle
    GrandSword = 21553, // Boss->self, 9.0s cast, range 27 120-degree cone
    GrandSwordInstant = 21555, // Boss->self, 0.5s cast, range 27 120-degree cone
    TridirectionalFlame = 20927, // SartHelper->self, 3.0s cast, range 60 width 8 rect
    PyreticEruption = 20929, // SartHelper->location, 3.0s cast, range 8 circle
    Pyroscatter = 20930, // SartHelper->location, 3.0s cast, range 8 circle
    Pyroburst = 20931, // SartHelper->self, 4.0s cast, range 10 circle
    GrandCrossflame1 = 20928, // SartHelper->self, 4.5s cast, range 40 width 18 cross
    AtomicRay = 21559 // Boss->self, 8.0s cast, range 40 circle
}

// These helpers also cast the same spells in Pyromancer Supreme (1616).
abstract class FlameAOE(BossModule module, AID aid, AOEShape shape) : Components.SimpleAOEs(module, (uint)aid, shape)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.SartHelper && caster.FateID == 1626)
            base.OnCastStarted(caster, spell);
    }
}

sealed class TridirectionalFlame(BossModule module) : FlameAOE(module, AID.TridirectionalFlame, new AOEShapeRect(60f, 4f));
sealed class Exhaust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Exhaust, new AOEShapeRect(40f, 5f));
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, 6f);

// 10y is the lethal core; anyone within 30y still takes damage
sealed class ThermalShock(BossModule module) : FlameAOE(module, AID.ThermalShock, new AOEShapeCircle(10f))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Casters.Count != 0)
        {
            var c = Casters[0];
            hints.AddPredictedDamage(Raid.WithSlot().MaskInRadius(c.Origin, 30f), c.Activation);
        }
    }
}

sealed class PyreticEruption(BossModule module) : FlameAOE(module, AID.PyreticEruption, new AOEShapeCircle(8f));
sealed class Pyroscatter(BossModule module) : FlameAOE(module, AID.Pyroscatter, new AOEShapeCircle(8f));
sealed class Pyroburst(BossModule module) : FlameAOE(module, AID.Pyroburst, new AOEShapeCircle(10f));
sealed class GrandCrossflame(BossModule module) : FlameAOE(module, AID.GrandCrossflame1, new AOEShapeCross(40f, 9f));
sealed class AtomicRay(BossModule module) : Components.RaidwideCast(module, (uint)AID.AtomicRay);

// The cast locks its position and direction before the actor stops moving. Short
// casts confirm each successive 120-degree turn. Only the next slice is unsafe.
sealed class GrandSword(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(27f, 60f.Degrees());
    private static readonly Angle _turn = -120f.Degrees();
    private readonly AOEInstance[] _next = new AOEInstance[1];
    private int _remaining;
    private bool _doubleSweep;
    private Func<WPos, float>? _crossGoal;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _remaining > 0 ? _next : [];

    private void Predict(WPos origin, Angle rotation, DateTime activation)
    {
        _next[0] = new(_shape, origin, rotation, activation, Colors.Danger, actorID: Module.PrimaryActor.InstanceID, shapeDistance: _shape.Distance(origin, rotation));
        _crossGoal = null;
    }

    private static Func<WPos, float> PreferCorner(WPos origin, WDir following)
        => p => p.InCircle(origin, _shape.Radius) && !p.InCone(origin, following, _shape.HalfAngle) ? 0.05f : 0f;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        // A cross resolving after this swing can trap us in the following slice.
        // Break ties between safe corners without forbidding a second sector.
        if (_remaining > 1 && Module.FindComponent<GrandCrossflame>() is { Casters: [var cross, ..] }
            && cross.Activation > _next[0].Activation && actor.Position.InCircle(_next[0].Origin, _shape.Radius))
            hints.GoalZones.Add(_crossGoal ??= PreferCorner(_next[0].Origin, (_next[0].Rotation + _turn).ToDirection()));
    }

    // Cacus can repeat the three-hit pattern before the phase change. The
    // animation resets on the second six-hit sequence, so latch the transition.
    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor == Module.PrimaryActor && animState1 == 1)
            _doubleSweep = true;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor)
            return;
        switch ((AID)spell.Action.ID)
        {
            case AID.GrandSword:
                _doubleSweep |= caster.ModelState.AnimState1 == 1;
                _remaining = _doubleSweep ? 6 : 3;
                break;
            case AID.GrandSwordInstant:
                // Joining mid-combo without the opener only confirms this strike.
                if (_remaining == 0)
                    _remaining = 1;
                break;
            default:
                _remaining = 0;
                return;
        }
        Predict(spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster != Module.PrimaryActor || _remaining == 0 || (AID)spell.Action.ID is not (AID.GrandSword or AID.GrandSwordInstant))
            return;
        // A duplicate effect must not advance the next prediction by another turn.
        if (WorldState.FutureTime(1) < _next[0].Activation)
            return;

        ++NumCasts;
        if (--_remaining > 0)
            Predict(_next[0].Origin, spell.Rotation + _turn, WorldState.FutureTime(2.76d));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (caster == Module.PrimaryActor && !spell.EventHappened && (AID)spell.Action.ID is (AID.GrandSword or AID.GrandSwordInstant))
            _remaining = 0;
    }

    public override void Update()
    {
        if (_remaining != 0 && WorldState.CurrentTime > _next[0].Activation.AddSeconds(0.6d))
            _remaining = 0;
    }
}

sealed class CacusStates : StateMachineBuilder
{
    public CacusStates(BossModule module) : base(module)
    {
        var phase = TrivialPhase().WithSouthernPatrols()
            .ActivateOnEnter<ThermalShock>()
            .ActivateOnEnter<TridirectionalFlame>()
            .ActivateOnEnter<PyreticEruption>()
            .ActivateOnEnter<Pyroscatter>()
            .ActivateOnEnter<Pyroburst>()
            .ActivateOnEnter<GrandCrossflame>();

        if (module is Cacus)
            phase.ActivateOnEnter<Exhaust>()
                .ActivateOnEnter<MagitekRay>()
                .ActivateOnEnter<GrandSword>()
                .ActivateOnEnter<AtomicRay>();
    }
}

public abstract class OfSteelAndFlameModule(WorldState ws, Actor primary) : BossModule(ws, primary, new(-234.1f, 260.1f), new ArenaBoundsCircle(50f))
{
    protected static bool Engaged(Actor actor) => actor.FateID == 1626 && actor.InCombat && actor.IsTargetable && !actor.IsAlly && !actor.IsDeadOrDestroyed;

    protected virtual bool InEncounter => Engaged(PrimaryActor) && WorldState.CurrentCFCID == 735 && WorldState.Client.ActiveFate.ID is 0 or 1626;
    protected override bool CheckPull() => InEncounter && Raid.Player()?.Position.InCircle(Center, 50f) == true;
    public override bool CheckReset() => !InEncounter || Raid.Player()?.Position.InCircle(Center, 60f) != true;
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS), local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1626u)]
public sealed class Cacus(WorldState ws, Actor primary) : OfSteelAndFlameModule(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.SartauvoirTheInferno));
    }
}

// Players can enter or resume recording after Cacus has disappeared. Activate
// the fire spells independently then, replaying any casts already in progress.
[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1626u,
    PrimaryActorOID = (uint)OID.SartauvoirTheInferno, StatesType = typeof(CacusStates))]
public sealed class Sartauvoir(WorldState ws, Actor primary) : OfSteelAndFlameModule(ws, primary)
{
    protected override bool InEncounter => base.InEncounter && !Enemies((uint)OID.Boss).Exists(Engaged);
}
