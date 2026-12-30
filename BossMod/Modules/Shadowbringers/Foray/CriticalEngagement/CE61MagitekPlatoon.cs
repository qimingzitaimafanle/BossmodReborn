namespace BossMod.Shadowbringers.Foray.CriticalEngagement.CE61MagitekPlatoon;

public enum OID : uint
{
    Boss = 0x1EB178, // center event object remains across all five waves
    Infantry = 0x31B9,
    TerminusEst = 0x31BA,
    SkyArmor = 0x31BB,
    Predator = 0x31BC,
    Satellite = 0x31BD,
    DeathMachine = 0x31BE,
    Kampe = 0x31BF,
    Helper = 0x233C
}

public enum AID : uint
{
    TerminusEst = 23797,
    TerminusEstLong = 23798,
    CubicRay = 23799,
    Napalm = 23800,
    MagitekBarrage = 22828,
    MagitekBarrageAlt = 23802,
    MagitekBarrageRepeat = 23803,
    HighPowerLaser = 23804,
    ElectromagneticField = 23806,
    ElectromagneticFieldAOE = 24222,
    SalvoFront = 23808,
    SalvoFrontRepeat = 23809,
    SalvoRear = 23810,
    SalvoRearRepeat = 23811,
    SatelliteLaser = 23813,
    SatelliteLaserRepeat = 23814
}

sealed class TerminusEst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TerminusEst, new AOEShapeRect(50f, 4f));
sealed class TerminusEstLong(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TerminusEstLong, new AOEShapeRect(50f, 4f));
// The spell origins are 10y behind the satellites, not at their actor positions.
sealed class CubicRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CubicRay, new AOEShapeRect(20f, 10f));
sealed class Napalm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Napalm, 8f);
sealed class HighPowerLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HighPowerLaser, new AOEShapeRect(60f, 3f));

// Find Target (23812) is only the visual. Each edge helper owns one cast.
sealed class SatelliteLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SatelliteLaser, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster is { OID: (uint)OID.Helper, IsAlly: false } && !spell.EventHappened
            && spell.LocXZ.InSquare(Module.Center, 20.1f))
            base.OnCastStarted(caster, spell);
    }

    public override void Update()
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (WorldState.CurrentTime > Casters[i].Activation.AddSeconds(0.6d)
                || WorldState.Actors.Find(Casters[i].ActorID) is not
                    { IsDeadOrDestroyed: false, CastInfo: { Action.ID: (uint)AID.SatelliteLaser, EventHappened: false } })
                Casters.RemoveAt(i);
    }
}

// Each edge helper continues through the arena after its first cast lands.
// Both waves can be visible at once; only advance the helper that actually hit.
sealed class SatelliteLaserSweep(BossModule module) : Components.GenericAOEs(module)
{
    private const double Interval = 1.08d;
    private static readonly AOEShapeCircle _circle = new(6f);
    private sealed class Sweep(ulong id, WPos next, WDir advance, DateTime activation)
    {
        public readonly ulong ID = id;
        public WPos Next = next;
        public readonly WDir Advance = advance;
        public DateTime Activation = activation;
        public int Remaining = 5;
    }

    private readonly List<Sweep> _sweeps = [with(5)];
    private readonly List<AOEInstance> _visible = [with(10)];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (caster is not { OID: (uint)OID.Helper, IsAlly: false })
            return;
        var id = caster.InstanceID;
        if (spell.Action.ID == (uint)AID.SatelliteLaser && caster.CastInfo is { Action.ID: (uint)AID.SatelliteLaser } cast
            && cast.LocXZ.InSquare(Module.Center, 20.1f))
        {
            var step = cast.Rotation.ToDirection() * 8f;
            Remove(id);
            _sweeps.Add(new(id, cast.LocXZ + step, step, WorldState.FutureTime(Interval)));
        }
        else if (spell.Action.ID == (uint)AID.SatelliteLaserRepeat)
        {
            for (var i = _sweeps.Count - 1; i >= 0; --i)
            {
                var sweep = _sweeps[i];
                if (sweep.ID != id || !sweep.Next.AlmostEqual(spell.TargetXZ, 0.25f))
                    continue;
                if (--sweep.Remaining == 0)
                    _sweeps.RemoveAt(i);
                else
                {
                    sweep.Next = spell.TargetXZ + sweep.Advance;
                    sweep.Activation = WorldState.FutureTime(Interval);
                }
                return;
            }
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor.InstanceID);

    private void Remove(ulong id)
    {
        for (var i = _sweeps.Count - 1; i >= 0; --i)
            if (_sweeps[i].ID == id)
                _sweeps.RemoveAt(i);
    }

    public override void Update()
    {
        _visible.Clear();
        for (var i = _sweeps.Count - 1; i >= 0; --i)
        {
            var sweep = _sweeps[i];
            if (WorldState.CurrentTime > sweep.Activation.AddSeconds(0.45d)
                || WorldState.Actors.Find(sweep.ID) is not { IsDeadOrDestroyed: false })
            {
                _sweeps.RemoveAt(i);
                continue;
            }
            if (sweep.Remaining > 1)
                _visible.Add(new(_circle, sweep.Next + sweep.Advance, default, sweep.Activation.AddSeconds(Interval), Colors.AOE, actorID: sweep.ID));
            _visible.Add(new(_circle, sweep.Next, default, sweep.Activation, Colors.Danger, actorID: sweep.ID));
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_visible);
}

sealed class ElectromagneticField(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.ElectromagneticField, (uint)AID.ElectromagneticFieldAOE, 1.3d)
{
    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == ActionVisual && !spell.EventHappened)
            Activation = default;
    }

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(0.5d))
            Activation = default;
    }
}

// Independent sources fire simultaneously. Each death machine fires ten times;
// Kampe's front and rear helpers instead repeat the *same* two rectangles. The
// rear helper reports the boss facing on damage, so retain its original cast angle.
sealed class Barrage(BossModule module) : Components.GenericAOEs(module)
{
    private sealed class Volley(AOEInstance first, uint action, uint repeat, int remaining, double interval)
    {
        public Func<WPos, float>? Goal;
        public AOEInstance Next = first;
        public uint Action = action;
        public readonly uint Repeat = repeat;
        public int Remaining = remaining;
        public readonly double Interval = interval;
    }

    private readonly Dictionary<ulong, Angle> _steps = [];
    private readonly List<Volley> _volleys = [];
    private readonly List<AOEInstance> _visible = [];
    private static readonly AOEShapeRect _laser = new(60f, 4f);
    private static readonly AOEShapeRect _front = new(21f, 5f);
    private static readonly AOEShapeRect _rear = new(22f, 5f);

    // Start on the side the beam rotates away from. This is only a preference
    // while the opener is casting, so a late arrival can still use the near side.
    private static Func<WPos, float> OpeningGoal(WPos origin, Angle rotation, Angle step)
    {
        var dir = rotation.ToDirection();
        var side = step.Rad > 0f ? dir.OrthoR() : dir.OrthoL();
        return p => (p - origin).Dot(side) >= 4.75f ? 0.6f : 0f;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var volley in _volleys)
            if (volley.Action is (uint)AID.MagitekBarrage or (uint)AID.MagitekBarrageAlt
                && _steps.TryGetValue(volley.Next.ActorID, out var step))
                hints.GoalZones.Add(volley.Goal ??= OpeningGoal(volley.Next.Origin, volley.Next.Rotation, step));
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (actor.OID == (uint)OID.DeathMachine && iconID is 156 or 157)
            _steps[actor.InstanceID] = (iconID == 157 ? 10f : -10f).Degrees();
    }

    private static AOEInstance Make(AOEShape shape, WPos origin, Angle rotation, DateTime activation, ulong id)
        => new(shape, origin, rotation, activation, Colors.Danger, actorID: id, shapeDistance: shape.Distance(origin, rotation));

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.EventHappened)
            return;
        var id = caster.InstanceID;
        var activation = Module.CastFinishAt(spell);
        switch ((AID)spell.Action.ID)
        {
            case AID.MagitekBarrage:
            case AID.MagitekBarrageAlt:
                Remove(id);
                _volleys.Add(new(Make(_laser, spell.LocXZ, spell.Rotation, activation, id), spell.Action.ID, (uint)AID.MagitekBarrageRepeat, 10, 1.43d));
                break;
            case AID.MagitekBarrageRepeat:
                // The short readout corrects both the prediction and the timer.
                var observed = Make(_laser, spell.LocXZ, spell.Rotation, activation, id);
                foreach (var volley in _volleys)
                    if (volley.Next.ActorID == id)
                    {
                        volley.Next = observed;
                        volley.Action = spell.Action.ID;
                        return;
                    }
                // Entering mid-rotation without an icon: only draw confirmed casts.
                _volleys.Add(new(observed, spell.Action.ID, spell.Action.ID, 1, 1.43d));
                break;
            case AID.SalvoFront:
            case AID.SalvoRear:
                Remove(id);
                var front = spell.Action.ID == (uint)AID.SalvoFront;
                _volleys.Add(new(Make(front ? _front : _rear, spell.LocXZ, spell.Rotation, activation, id), spell.Action.ID,
                    front ? (uint)AID.SalvoFrontRepeat : (uint)AID.SalvoRearRepeat, 7, 1.065d));
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        for (var i = _volleys.Count - 1; i >= 0; --i)
        {
            var volley = _volleys[i];
            ref var next = ref volley.Next;
            if (next.ActorID != caster.InstanceID || volley.Action != spell.Action.ID || next.Activation > WorldState.FutureTime(0.45d))
                continue;
            var rotating = volley.Repeat == (uint)AID.MagitekBarrageRepeat;
            var step = _steps.GetValueOrDefault(next.ActorID);
            if (--volley.Remaining <= 0 || rotating && step == default)
            {
                _steps.Remove(next.ActorID);
                _volleys.RemoveAt(i);
            }
            else
            {
                volley.Action = volley.Repeat;
                next = Make(next.Shape, next.Origin, next.Rotation + step, WorldState.FutureTime(volley.Interval), next.ActorID);
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (!spell.EventHappened && (AID)spell.Action.ID is AID.MagitekBarrage or AID.MagitekBarrageAlt or AID.MagitekBarrageRepeat or AID.SalvoFront or AID.SalvoRear)
            Clear(caster.InstanceID);
    }

    private void Remove(ulong id)
    {
        for (var i = _volleys.Count - 1; i >= 0; --i)
            if (_volleys[i].Next.ActorID == id)
                _volleys.RemoveAt(i);
    }

    public override void OnActorDestroyed(Actor actor) => Clear(actor.InstanceID);

    private void Clear(ulong id)
    {
        _steps.Remove(id);
        Remove(id);
    }

    public override void Update()
    {
        _visible.Clear();
        for (var i = _volleys.Count - 1; i >= 0; --i)
        {
            var volley = _volleys[i];
            ref readonly var next = ref volley.Next;
            if (WorldState.CurrentTime > next.Activation.AddSeconds(0.5d) || WorldState.Actors.Find(next.ActorID) is not { IsDeadOrDestroyed: false }
                || volley.Repeat != (uint)AID.MagitekBarrageRepeat && !Module.Enemies((uint)OID.Kampe).Exists(static a => !a.IsDeadOrDestroyed))
            {
                _steps.Remove(next.ActorID);
                _volleys.RemoveAt(i);
                continue;
            }
            if (volley.Remaining > 1 && _steps.TryGetValue(next.ActorID, out var step))
                _visible.Add(new(next.Shape, next.Origin, next.Rotation + step, next.Activation.AddSeconds(volley.Interval), Colors.AOE, false, next.ActorID));
            _visible.Add(next);
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_visible);
}

sealed class CE61MagitekPlatoonStates : StateMachineBuilder
{
    public CE61MagitekPlatoonStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TerminusEst>()
            .ActivateOnEnter<TerminusEstLong>()
            .ActivateOnEnter<CubicRay>()
            .ActivateOnEnter<Napalm>()
            .ActivateOnEnter<Barrage>()
            .ActivateOnEnter<HighPowerLaser>()
            .ActivateOnEnter<SatelliteLaser>()
            .ActivateOnEnter<SatelliteLaserSweep>()
            .ActivateOnEnter<ElectromagneticField>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.CriticalEngagement, GroupID = 778, NameID = 27, PrimaryActorOID = (uint)OID.Boss)]
public sealed class CE61MagitekPlatoon(WorldState ws, Actor primary) : BossModule(ws, primary, new(-310f, -422f), new ArenaBoundsSquare(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.Infantry, (uint)OID.SkyArmor, (uint)OID.Predator, (uint)OID.Satellite, (uint)OID.DeathMachine, (uint)OID.Kampe];

    public override bool ShouldLoad(WPos playerPos) => WorldState.CurrentCFCID == 778 && PrimaryActor.Position.InCircle(Center, 1f) && playerPos.InSquare(Center, 35f);
    protected override bool CheckPull() => Raid.Player() is { } pc && ShouldLoad(pc.Position) && pc.Position.InSquare(Center, 22f) && IsAnyActorInCombat(_enemies);
    public override bool CheckReset() => Raid.Player() is not { } pc || !ShouldLoad(pc.Position);
    protected override void DrawEnemies(int pcSlot, Actor pc) => Arena.Actors(this, _enemies);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var enemy in hints.PotentialTargets)
        {
            var target = enemy.Actor;
            if ((enemy.Priority is 0 or AIHints.Enemy.PriorityUndesirable) && target.InCombat && target.IsTargetable && !target.IsAlly
                && !target.IsDeadOrDestroyed && target.Position.InSquare(Center, 24f) && Array.IndexOf(_enemies, target.OID) >= 0)
                enemy.Priority = target.OID == (uint)OID.Kampe ? 2 : 1;
        }
    }
}
