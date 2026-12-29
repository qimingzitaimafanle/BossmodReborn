namespace BossMod.Shadowbringers.Foray.CriticalEngagement.CE53HereComesTheCavalry;

public enum OID : uint
{
    Boss = 0x31C7, // R7.200, x1
    ImperialAssaultCraft = 0x2EE8, // R0.500, x22, also helper?
    Cavalry = 0x31C6, // R4.000, x9, and more spawn during fight
    FireShot = 0x1EB1D3, // R0.500, EventObj type, spawn during fight
    Helper = 0x233C // R0.500, x4
}

public enum AID : uint
{
    AutoAttack = 6497, // Cavalry/Boss->player, no cast, single-target
    KillZone = 24700, // ImperialAssaultCraft->self, no cast, range 25-30 donut deathwall

    StormSlash = 23931, // Cavalry->self, 5.0s cast, range 8 120-degree cone
    MagitekBurst = 23932, // Cavalry->location, 5.0s cast, range 8 circle
    BurnishedJoust = 23936, // Cavalry->location, 3.0s cast, width 6 rect charge

    GustSlash = 23933, // Boss->self, 7.0s cast, range 60 ?-degree cone visual
    GustSlashAOE = 23934, // Helper->self, 8.0s cast, ???, knockback 'forward' 35
    CallFireShot = 23935, // Boss->self, 3.0s cast, single-target, visual
    FireShot = 23937, // ImperialAssaultCraft->location, 3.0s cast, range 6 circle
    Burn = 23938, // ImperialAssaultCraft->self, no cast, range 6 circle
    CallStrategicRaid = 24578, // Boss->self, 3.0s cast, single-target, visual
    AirborneExplosion = 24872, // ImperialAssaultCraft->location, 9.0s cast, range 10 circle
    RideDown = 23939, // Boss->self, 6.0s cast, range 60 width 60 rect visual
    RideDownAOE = 23940, // Helper->self, 6.5s cast, ???, knockback side 12
    CallRaze = 23948, // Boss->self, 3.0s cast, single-target, visual
    Raze = 23949, // ImperialAssaultCraft->location, 3 raidwide hits split between two craft
    RawSteel = 23943, // Boss->player, 5.0s cast, width 4 rect charge cleaving tankbuster
    CloseQuarters = 23944, // Boss->self, 5.0s cast, single-target, visual
    CloseQuartersAOE = 23945, // Helper->self, 5.0s cast, range 15 circle
    FarAfield = 23946, // Boss->self, 5.0s cast, single-target, visual
    FarAfieldAOE = 23947, // Helper->self, 5.0s cast, range 10-30 donut
    CallControlledBurn = 23950, // Boss->self, 5.0s cast, single-target, visual (spread)
    CallControlledBurnAOE = 23951, // ImperialAssaultCraft->players, 5.0s cast, range 6 circle spread
    MagitekBlaster = 23952 // Boss->players, 5.0s cast, range 8 circle stack
}

public enum TetherID : uint
{
    RawSteel = 57 // Boss->player
}

// These casts stay visible during the push. Only their projected landing
// checks should constrain the player's position before it resolves.
abstract class CavalryAOE(BossModule module, AID aid, AOEShape shape) : Components.SimpleAOEs(module, (uint)aid, shape)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var kb = Module.FindComponent<CavalryKnockback>();
        foreach (var aoe in Casters)
            if (kb?.Projects(slot, aoe.Activation) != true)
                hints.AddForbiddenZone(aoe.ShapeDistance!, aoe.Activation);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var kb = Module.FindComponent<CavalryKnockback>();
        foreach (var aoe in Casters)
            if (kb?.Projects(slot, aoe.Activation) != true && aoe.Check(actor.Position))
            {
                hints.Add(WarningText);
                return;
            }
    }
}

sealed class StormSlash(BossModule module) : CavalryAOE(module, AID.StormSlash, new AOEShapeCone(8f, 60f.Degrees()));
sealed class MagitekBurst(BossModule module) : CavalryAOE(module, AID.MagitekBurst, new AOEShapeCircle(8f));
sealed class BurnishedJoust(BossModule module) : Components.ChargeAOEs(module, (uint)AID.BurnishedJoust, 3f);

// The two helpers split the party. Both describe the same movement.
sealed class CavalryKnockback(BossModule module) : Components.GenericKnockback(module, maxCasts: 1)
{
    private static readonly AOEShapeCone Half = new(30f, 90f.Degrees());
    private readonly HashSet<ulong> _helpers = [];
    private Knockback[] _sources = [];

    private Knockback[] _pendingGust = [];
    private ulong _recipient;
    private DateTime _pendingUntil;
    private DateTime _lastTime;
    private WPos _lastPosition;

    // Arm's Length stopped Ride Down but not its damage. Gust Slash still
    // displaced a warrior with Inner Strength in the recorded engagement.
    private bool SideImmune(int slot) => _sources.Length == 2 && (uint)slot < PlayerImmunes.Length && PlayerImmunes[slot].RoleBuffExpire > _sources[0].Activation;

    public bool Projects(int slot, DateTime time) => _sources.Length != 0 && !SideImmune(slot) && (time - _sources[0].Activation).TotalSeconds is >= 0d and <= 2.8d;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_sources.Length != 0)
            return SideImmune(slot) ? [] : _sources;
        return actor.InstanceID == _recipient ? _pendingGust : [];
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if ((AID)spell.Action.ID is not (AID.GustSlashAOE or AID.RideDownAOE))
            return;
        if (!_helpers.Add(caster.InstanceID) || _helpers.Count != 1)
            return;

        _pendingGust = [];
        var at = Module.CastFinishAt(spell);
        if (spell.Action.ID == (uint)AID.GustSlashAOE)
        {
            _sources = [new(spell.LocXZ, 35f, at, direction: spell.Rotation, kind: Kind.DirForward, ignoreImmunes: true)];
        }
        else
        {
            var normal = spell.Rotation + 90f.Degrees();
            _sources = [
                new(Arena.Center, 12f, at, Half, normal, Kind.DirForward, ignoreImmunes: true),
                new(Arena.Center, 12f, at, Half, normal + 180f.Degrees(), Kind.DirForward, ignoreImmunes: true)
            ];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.GustSlashAOE || _sources.Length != 1 || !_helpers.Contains(caster.InstanceID) || Raid.Player() is not { } pc)
            return;

        foreach (var target in spell.Targets)
        {
            if (target.ID != pc.InstanceID)
                continue;
            foreach (ref readonly var effect in target.Effects.AsSpan())
            {
                if (effect.Type != ActionEffectType.Knockback)
                    continue;

                // The effect was acknowledged well before movement in one
                // recording. Keep the wall check while the player can walk.
                _pendingGust = _sources;
                _recipient = pc.InstanceID;
                _lastPosition = pc.Position;
                _lastTime = WorldState.CurrentTime;
                _pendingUntil = WorldState.FutureTime(6.25d);
                return;
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if ((AID)spell.Action.ID is AID.GustSlashAOE or AID.RideDownAOE && _helpers.Remove(caster.InstanceID) && _helpers.Count == 0)
            _sources = [];
    }

    public override void Update()
    {
        if (_sources.Length != 0 && WorldState.CurrentTime > _sources[0].Activation.AddSeconds(0.6d))
        {
            _helpers.Clear();
            _sources = [];
        }

        if (_pendingGust.Length == 0)
            return;
        if (WorldState.CurrentTime >= _pendingUntil || Raid.Player() is not { IsDeadOrDestroyed: false } pc || pc.InstanceID != _recipient)
        {
            _pendingGust = [];
            return;
        }

        // Gust Slash moves at 70y/s. Drop the projection on the first
        // fast step in its direction, so we don't predict a second push.
        var forward = (pc.Position - _lastPosition).Dot(_pendingGust[0].Direction.ToDirection());
        var elapsed = (float)(WorldState.CurrentTime - _lastTime).TotalSeconds;
        if (forward > Math.Clamp(18f * elapsed, 0.5f, 10f))
            _pendingGust = [];
        _lastPosition = pc.Position;
        _lastTime = WorldState.CurrentTime;
    }

    // Keep persistent fire dangerous both before and after the push. Delayed
    // attacks resolve at the landing point, not the starting position.
    private List<Components.GenericAOEs.AOEInstance> LandingHazards(int slot, Actor actor)
    {
        List<Components.GenericAOEs.AOEInstance> hazards = [];
        foreach (var component in Module.Components)
        {
            if (component is CavalryAOE attack)
            {
                foreach (var aoe in attack.Casters)
                    if (Projects(slot, aoe.Activation))
                        hazards.Add(aoe);
            }
            else if (component is FireShot fire)
            {
                foreach (ref readonly var aoe in fire.ActiveAOEs(slot, actor))
                    if (aoe.Activation <= _sources[0].Activation.AddSeconds(1d))
                        hazards.Add(aoe);
            }
        }
        return hazards;
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos) =>
        !pos.InCircle(Arena.Center, Arena.Bounds.Radius - 0.5f) || _sources.Length != 0 && LandingHazards(slot, actor).Exists(aoe => aoe.Check(pos));

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var sources = ActiveKnockbacks(slot, actor);
        if (!sources.IsEmpty)
        {
            ref readonly var push = ref sources[0];
            hints.AddForbiddenZone(new KnockbackLanding(Arena.Center, Arena.Bounds.Radius - 0.5f, push.Direction.ToDirection() * push.Distance,
                sources.Length == 2, _sources.Length == 0 ? [] : LandingHazards(slot, actor)), push.Activation);
        }

        if (_sources.Length == 0)
            return;
        BitMask affected = default;
        foreach (var (i, _) in Raid.WithSlot())
            affected.Set(i);
        hints.AddPredictedDamage(affected, _sources[0].Activation);
    }

    private sealed class KnockbackLanding(WPos center, float radius, WDir displacement, bool sideways, List<Components.GenericAOEs.AOEInstance> hazards) : ShapeDistance
    {
        public override bool Contains(in WPos p)
        {
            var landing = sideways && (p - center).Dot(displacement) < 0f ? p - displacement : p + displacement;
            if (!landing.InCircle(center, radius))
                return true;
            foreach (var hazard in hazards)
                if (hazard.Check(landing))
                    return true;
            return false;
        }

        public override float Distance(in WPos p) => Contains(p) ? 0f : 1f;
    }
}

sealed class FireShot(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.FireShot, GetVoidzones, default)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.FireShot);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class AirborneExplosion(BossModule module) : CavalryAOE(module, AID.AirborneExplosion, new AOEShapeCircle(10f));
sealed class RideDownAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RideDown, new AOEShapeRect(60f, 5f));

// Raze hits three times, about 2.1s after the request and 2.04s apart.
// Two assault craft divide the targets of each wave.
sealed class CallRaze(BossModule module) : Components.RaidwideCast(module, (uint)AID.CallRaze, "Multi raidwide")
{
    private DateTime _next;
    private int _remaining;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _remaining = 3;
            _next = Module.CastFinishAt(spell, 2.1d);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        base.OnCastFinished(caster, spell);
        if (spell.Action.ID == WatchedAction && !spell.EventHappened)
            _remaining = 0;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _remaining = 3;
            _next = WorldState.FutureTime(2.1d);
        }
        else if (spell.Action.ID == (uint)AID.Raze && _remaining > 0 && WorldState.FutureTime(0.6d) >= _next)
        {
            --_remaining;
            _next = WorldState.FutureTime(2.04d);
        }
    }

    public override void Update()
    {
        if (_remaining > 0 && WorldState.CurrentTime > _next.AddSeconds(0.6d))
            _remaining = 0;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_remaining > 0)
            hints.Add(Hint);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_remaining > 0)
            hints.AddPredictedDamage(AffectedPlayers(), _next);
    }
}

// TODO: find out optimal distance, test results so far:
// - distance ~6.4 (inside hitbox) and 1 vuln stack: 79194 damage
// - distance ~22.2 and 4 vuln stacks: 21083 damage
// since hitbox is 7.2 it is probably starting to be optimal around distance 15
sealed class RawSteel(BossModule module) : Components.BaitAwayChargeTether(module, 2f, 5f, (uint)AID.RawSteel, (uint)AID.RawSteel, minimumDistance: 15f);
sealed class CloseQuarters(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CloseQuartersAOE, 15f);
sealed class FarAfield(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FarAfieldAOE, new AOEShapeDonut(10f, 30f));
sealed class CallControlledBurn(BossModule module) : ZadnorSpread(module, (uint)AID.CallControlledBurnAOE, 6f);
sealed class MagitekBlaster(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.MagitekBlaster, 8f);

sealed class CE53HereComesTheCavalryStates : StateMachineBuilder
{
    public CE53HereComesTheCavalryStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<StormSlash>()
            .ActivateOnEnter<MagitekBurst>()
            .ActivateOnEnter<BurnishedJoust>()
            .ActivateOnEnter<CavalryKnockback>()
            .ActivateOnEnter<FireShot>()
            .ActivateOnEnter<AirborneExplosion>()
            .ActivateOnEnter<RideDownAOE>()
            .ActivateOnEnter<CallRaze>()
            .ActivateOnEnter<RawSteel>()
            .ActivateOnEnter<CloseQuarters>()
            .ActivateOnEnter<FarAfield>()
            .ActivateOnEnter<CallControlledBurn>()
            .ActivateOnEnter<MagitekBlaster>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CriticalEngagement, GroupID = 778, NameID = 22)] // bnpcname=9929
public sealed class CE53HereComesTheCavalry(WorldState ws, Actor primary) : BossModule(ws, primary, new(-750f, 790f), new ArenaBoundsCircle(25f))
{
    protected override bool CheckPull() => PrimaryActor.InCombat && Raid.Player() is Actor player && player.Position.InCircle(Arena.Center, 25f); // not targetable at start

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(Enemies((uint)OID.Cavalry));
    }
}
