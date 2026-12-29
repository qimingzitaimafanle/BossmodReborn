namespace BossMod.Shadowbringers.Foray.CriticalEngagement.CE43OnSerpentsWings;

public enum OID : uint
{
    Boss = 0x1EB170, // Event object at the center, present across all waves
    Stormborne = 0x323B,
    Waveborne = 0x323C,
    Flameborne = 0x323D,
    Explosive = 0x323E,
    Deathwind = 0x323F,
    Deathfire = 0x3240,
    Deathwater = 0x3241,
    Archer = 0x3245
}

public enum AID : uint
{
    Turbine = 24148,
    TurbineKnockback = 24149,
    WaterShot = 24150,
    Firestorm = 24151,
    Explosion = 24152,
    Deathwind = 24153,
    Deathwater = 24154,
    Deathfire = 24155
}

// The spiral resolves in steps. For the later waves the fire hits about 2.2s after
// Turbine; avoid those circles at the landing point, not at the launch point.
sealed class Fire(BossModule module) : Components.SimpleAOEGroupsByTimewindow(module, [(uint)AID.Firestorm, (uint)AID.Explosion], 10f, 1.15d, 1, 7d)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var turbine = Module.FindComponent<Turbine>();
        foreach (ref readonly var aoe in ActiveAOEs(slot, actor))
        {
            if (aoe.Risky && turbine?.Projected(slot, aoe.Activation) != true)
                hints.AddForbiddenZone(aoe.ShapeDistance!, aoe.Activation);
        }
    }
}

sealed class Turbine(BossModule module) : Components.GenericKnockback(module)
{
    private Knockback[] _source = [];
    private ulong _firstHelper;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _source;
    public bool Pending => _source.Length != 0;
    public bool Projected(int slot, DateTime activation) => Pending && !IsImmune(slot, _source[0].Activation) && LandsIn(activation);
    private bool LandsIn(DateTime activation) => (activation - _source[0].Activation).TotalSeconds is >= -0.1d and <= 2.8d;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Turbine)
        {
            _firstHelper = default;
            _source = [new(spell.LocXZ, 16f, Module.CastFinishAt(spell, 0.9d), actorID: caster.InstanceID)];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Turbine && !spell.EventHappened && Pending && _source[0].ActorID == caster.InstanceID && _source[0].Activation > WorldState.FutureTime(1.1d))
            _source = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.TurbineKnockback || !Pending)
            return;

        // The two helpers hit different players, sometimes a few frames apart.
        // Keep projecting the landing until our packet or the second group.
        if ((_firstHelper == default || _firstHelper == caster.InstanceID) && Raid.Player() is { IsDeadOrDestroyed: false } player)
        {
            _firstHelper = caster.InstanceID;
            var hit = spell.MainTargetID == player.InstanceID;
            foreach (var target in spell.Targets)
                if (target.ID == player.InstanceID)
                {
                    hit = true;
                    break;
                }
            if (!hit)
                return;
        }
        _source = [];
        ++NumCasts;
    }

    public override void Update()
    {
        if (Pending && WorldState.CurrentTime > _source[0].Activation.AddSeconds(0.6d))
            _source = [];
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (!Arena.InBounds(pos))
            return true;
        if (Pending && Module.FindComponent<Fire>() is { } fire)
            foreach (var aoe in fire.Casters)
                if (LandsIn(aoe.Activation) && aoe.Check(pos))
                    return true;
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Pending || IsImmune(slot, _source[0].Activation))
            return;
        ref readonly var kb = ref _source[0];
        var fire = Module.FindComponent<Fire>();
        var positions = fire?.Casters.Count > 0 ? new WPos[fire.Casters.Count] : [];
        var count = 0;
        if (fire != null)
            foreach (var aoe in fire.Casters)
                if (LandsIn(aoe.Activation))
                    positions[count++] = aoe.Origin;
        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOriginPlusAOECircles(Arena.Center, kb.Origin, kb.Distance, Arena.Bounds.Radius - 0.5f, positions, 10f, count), kb.Activation);
    }
}

// Water Shot follows its marked player through Turbine. The ground position
// recorded when the cast starts is stale by the time the ring resolves.
sealed class WaterShot(BossModule module) : Components.GenericAOEs(module, (uint)AID.WaterShot)
{
    private static readonly AOEShapeDonut _shape = new(3f, 8f);
    private readonly List<(ulong Caster, ulong Target, DateTime Activation)> _casts = [];
    private readonly List<AOEInstance> _rings = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _rings.Clear();
        var pending = Module.FindComponent<Turbine>()?.Pending == true;
        foreach (var cast in _casts)
            if (WorldState.Actors.Find(cast.Target) is { IsDeadOrDestroyed: false } target)
                _rings.Add(new(_shape, target.Position, activation: cast.Activation, risky: !pending && actor.InstanceID != cast.Target,
                    actorID: cast.Caster, shapeDistance: _shape.Distance(target.Position, default)));
        return CollectionsMarshal.AsSpan(_rings);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
            _casts.Add((caster.InstanceID, spell.TargetID, Module.CastFinishAt(spell)));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
            _casts.RemoveAll(c => c.Caster == caster.InstanceID);
    }
}

sealed class FinalCasts(BossModule module) : Components.CastHints(module, [(uint)AID.Deathwind, (uint)AID.Deathwater, (uint)AID.Deathfire], "Defeat the remaining casters!", true)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor.IsTargetable && !enemy.Actor.IsDeadOrDestroyed && Casters.Contains(enemy.Actor))
                enemy.Priority = 1;
    }
}

sealed class CE43OnSerpentsWingsStates : StateMachineBuilder
{
    public CE43OnSerpentsWingsStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Fire>()
            .ActivateOnEnter<Turbine>()
            .ActivateOnEnter<WaterShot>()
            .ActivateOnEnter<FinalCasts>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.CriticalEngagement, GroupID = 778, NameID = 17, PrimaryActorOID = (uint)OID.Boss)]
// 24165 is a lethal outer ring. A 16y Turbine landing at radius 23.2y hit it;
// a second victim was already at its inner edge (~20y) in the same replay.
public sealed class CE43OnSerpentsWings(WorldState ws, Actor primary) : BossModule(ws, primary, new(500f, 800f), new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.Stormborne, (uint)OID.Waveborne, (uint)OID.Flameborne, (uint)OID.Explosive, (uint)OID.Deathwind, (uint)OID.Deathwater, (uint)OID.Deathfire, (uint)OID.Archer];

    public override bool ShouldLoad(WPos playerPos) => WorldState.CurrentCFCID == 778 && PrimaryActor.Position.InCircle(Arena.Center, 1f) && playerPos.InCircle(Arena.Center, 40f);
    protected override bool CheckPull() => Raid.Player() is { } player && ShouldLoad(player.Position) && player.Position.InCircle(Arena.Center, 25f) && IsAnyActorInCombat(_enemies);
    public override bool CheckReset() => Raid.Player() is { } player && !ShouldLoad(player.Position);
    protected override void DrawEnemies(int pcSlot, Actor pc) => Arena.Actors(this, _enemies);
}
