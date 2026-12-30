namespace BossMod.Shadowbringers.Foray.CriticalEngagement.CE64FeelingTheBurn;

public enum OID : uint
{
    Boss = 0x31A0, // R3.64
    Escort1 = 0x31A1, // R2.8
    Escort2 = 0x32FD, // R2.8
    Helper = 0x233C // R0.500, x26
}

public enum AID : uint
{
    AutoAttackBoss = 24281, // Boss->player, no cast, single-target
    AutoAttackEscort = 24319, // Escort2->player, no cast, single-target

    ReadOrdersCoordinatedAssault = 23604, // Boss->self, 19.0s cast, single-target, visual
    DiveFormation = 23606, // Escort1->self, 5.0s cast, range 60 width 6 rect aoe
    AntiPersonnelMissile1 = 23609, // Boss->self, 10.0s cast, single-target, visual (3 impact pairs)
    AntiPersonnelMissile2 = 23618, // Boss->self, 12.0s cast, single-target, visual (4 impact pairs)
    BallisticImpact = 23610, // Helper->self, no cast, range 24 width 24 rect aoe
    ReadOrdersShotsFired = 23611, // Boss->self, 3.0s cast, single-target, visual
    ChainCannonEscort = 23612, // Escort2->self, 1.0s cast, range 60 width 5 rect visual
    ChainCannonEscortAOE = 23613, // Helper->self, no cast, range 60 width 5 rect 'voidzone'
    ChainCannonBoss = 24658, // Boss->self, 3.0s cast, range 60 width 6 rect, visual
    ChainCannonBossAOE = 24659, // Helper->self, no cast, range 60 width 6 rect
    SurfaceMissile = 23614, // Boss->self, 3.0s cast, single-target, visual
    SurfaceMissileAOE = 23615, // Helper->location, 3.0s cast, range 6 circle puddle
    SuppressiveMagitekRays = 23616, // Boss->self, 5.0s cast, single-target, visual
    SuppressiveMagitekRaysAOE = 23617, // Helper->self, 5.5s cast, ???, raidwide
    Analysis = 23607, // Boss->self, 3.0s cast, single-target, visual
    PreciseStrike = 23619 // Escort1->self, 5.0s cast, range 60 width 6 rect aoe (should orient correctly to avoid vuln)
}

public enum SID : uint
{
    Tracking = 2056, // none->Escort2, extra=0x87
    FrontUnseen = 2644, // Boss->player, extra=0x120
    BackUnseen = 1709 // Boss->player, extra=0xE8
}

public enum IconID : uint
{
    BallisticImpact = 261 // Helper
}

sealed class DiveFormation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiveFormation, new AOEShapeRect(60f, 3f));

sealed class AntiPersonnelMissile(BossModule module) : Components.GenericAOEs(module, (uint)AID.BallisticImpact)
{
    private readonly List<AOEInstance> _aoes = [with(8)];
    private static readonly AOEShapeRect _shape = new(12f, 12f, 12f);
    private DateTime _firstImpact;
    private DateTime _lastIcon;
    private int _wave;

    private static bool IsVisual(uint aid) => aid is (uint)AID.AntiPersonnelMissile1 or (uint)AID.AntiPersonnelMissile2;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        return aoes.Length > 1 && aoes[0].Activation == aoes[1].Activation ? aoes[..2] : aoes[..Math.Min(1, aoes.Length)];
    }

    // Markers arrive in pairs about three seconds apart. The helpers can be
    // reused at different positions. Impacts are 2.1, 4.7 and 7.3s after the
    // visual. Use the same cadence for the longer four-pair visual.
    private void SetFirstImpact(DateTime first)
    {
        var shift = first - _firstImpact;
        foreach (ref var aoe in CollectionsMarshal.AsSpan(_aoes))
            aoe.Activation += shift;
        _firstImpact = first;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (!IsVisual(spell.Action.ID))
            return;
        // The first pair of icons often precedes the visual by one packet.
        if (WorldState.CurrentTime > _lastIcon.AddSeconds(1))
        {
            _aoes.Clear();
            _wave = 0;
        }
        SetFirstImpact(Module.CastFinishAt(spell, 2.1d));
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID != (uint)IconID.BallisticImpact || actor.OID != (uint)OID.Helper)
            return;
        var now = WorldState.CurrentTime;
        if (_aoes.Count == 0)
        {
            _wave = 0;
            if (_firstImpact <= now)
                _firstImpact = WorldState.FutureTime(12.2d);
        }
        else if (now > _lastIcon.AddSeconds(1))
            ++_wave;
        _lastIcon = now;
        var activation = _firstImpact.AddSeconds(2.6d * _wave);
        for (var i = _aoes.Count - 1; i >= 0 && _aoes[i].Activation == activation; --i)
            if (_aoes[i].Origin.AlmostEqual(actor.Position, 0.5f))
                return;
        _aoes.Add(new(_shape, actor.Position, default, activation));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (IsVisual(spell.Action.ID))
            SetFirstImpact(WorldState.FutureTime(2.1d));
        else if (spell.Action.ID == WatchedAction && _aoes.Count != 0)
        {
            var when = _aoes[0].Activation;
            if (when > WorldState.FutureTime(0.8d))
                return; // a duplicate or delayed hit must not consume the next pair
            for (var i = 0; i < _aoes.Count && _aoes[i].Activation == when; ++i)
                if (_aoes[i].Origin.AlmostEqual(caster.Position, 0.5f))
                {
                    _aoes.RemoveAt(i);
                    break;
                }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (IsVisual(spell.Action.ID) && !spell.EventHappened)
        {
            _aoes.Clear();
            _firstImpact = default;
        }
    }

    public override void Update()
    {
        while (_aoes.Count != 0 && WorldState.CurrentTime > _aoes[0].Activation.AddSeconds(0.6d))
            _aoes.RemoveAt(0);
    }
}

sealed class ChainCannonEscort(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<Actor> _tracking = [with(6)];
    private static readonly AOEShapeRect _rect = new(60f, 2.5f);
    private readonly List<AOEInstance> _aoes = [with(6)];
    private readonly Dictionary<ulong, int> _hits = [];
    private DateTime _lockAt;
    private DateTime _fireAt;
    private bool _locked;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var caster in _tracking)
            if (!_locked && caster.TargetID == pc.InstanceID)
                _rect.Outline(Arena, caster);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        base.DrawArenaBackground(pcSlot, pc);
        foreach (var caster in _tracking)
            if (_locked || caster.TargetID != pc.InstanceID)
                _rect.Draw(Arena, caster);
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID != (uint)SID.Tracking || actor.OID != (uint)OID.Escort2 || _tracking.Contains(actor))
            return;
        if (_tracking.Count == 0)
        {
            // The tracking status has no usable duration. Directions stop
            // following players at Surface Missile, well before the first hit.
            _lockAt = WorldState.FutureTime(6.1d);
            _fireAt = WorldState.FutureTime(11d);
            _locked = false;
        }
        _tracking.Add(actor);
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Tracking)
            _tracking.Remove(actor);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChainCannonEscort && !spell.EventHappened)
        {
            _tracking.Remove(caster);
            Remove(caster.InstanceID);
            _aoes.Add(new(_rect, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 0.95d), actorID: caster.InstanceID));
            _hits[caster.InstanceID] = 0;
        }
        else if (spell.Action.ID == (uint)AID.SurfaceMissile)
        {
            _locked = true;
            _fireAt = Module.CastFinishAt(spell, 1.95d);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChainCannonEscort && !spell.EventHappened)
            Remove(caster.InstanceID);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.ChainCannonEscortAOE)
            return;
        // The damage comes from helpers at the original muzzles. Keep the
        // entire line dangerous between the first and sixth hits.
        for (var i = 0; i < _aoes.Count; ++i)
        {
            var aoe = _aoes[i];
            if (!aoe.Origin.AlmostEqual(caster.Position, 0.15f))
                continue;
            if (++_hits[aoe.ActorID] >= 6)
                Remove(aoe.ActorID);
            return;
        }
    }

    private void Remove(ulong id)
    {
        if (_hits.Remove(id))
            for (var i = _aoes.Count - 1; i >= 0; --i)
                if (_aoes[i].ActorID == id)
                    _aoes.RemoveAt(i);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        _tracking.Remove(actor);
        Remove(actor.InstanceID);
    }

    public override void Update()
    {
        if (_tracking.Count != 0 && WorldState.CurrentTime > _fireAt.AddSeconds(0.6d))
            _tracking.Clear();
        for (var i = _aoes.Count - 1; i >= 0; --i)
            if (WorldState.CurrentTime > _aoes[i].Activation.AddSeconds(6d))
                Remove(_aoes[i].ActorID);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var caster in _tracking)
        {
            if (_locked || caster.TargetID != actor.InstanceID)
            {
                hints.AddForbiddenZone(_rect.Distance(caster.Position, caster.Rotation), _fireAt);
                continue;
            }
            foreach (var player in WorldState.Actors.Actors.Values)
            {
                if (player == actor || player.Type != ActorType.Player || player.IsDeadOrDestroyed || !player.Position.InSquare(Arena.Center, 24f))
                    continue;
                var distance = (player.Position - caster.Position).Length();
                if (distance > _rect.HalfWidth)
                    hints.AddForbiddenZone(new SDCone(caster.Position, 60f, caster.AngleTo(player), Angle.Asin(_rect.HalfWidth / distance)), _lockAt);
            }
        }
    }
}

sealed class ChainCannonBoss(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _rect = new(60f, 3f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChainCannonBoss)
        {
            NumCasts = 0;
            _aoe = [new(_rect, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 1d))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChainCannonBoss && !spell.EventHappened)
            _aoe = [];
    }

    public override void Update()
    {
        if (_aoe.Length != 0 && WorldState.CurrentTime > _aoe[0].Activation.AddSeconds(0.8d))
            _aoe = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (_aoe.Length != 0 && spell.Action.ID == (uint)AID.ChainCannonBossAOE)
        {
            if (++NumCasts >= 4)
            {
                _aoe = [];
                NumCasts = 0;
            }
            else
            {
                _aoe = [new(_rect, caster.Position.Quantized(), caster.Rotation, WorldState.FutureTime(1d))];
            }
        }
    }
}

sealed class SurfaceMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SurfaceMissileAOE, 6f);
sealed class SuppressiveMagitekRays(BossModule module) : Components.RaidwideCast(module, (uint)AID.SuppressiveMagitekRaysAOE)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // Two helpers share a single hit about 0.55s after the boss visual.
        if (Casters.Count != 0)
            hints.AddPredictedDamage(AffectedPlayers(), Module.CastFinishAt(Casters[0].CastInfo));
    }
}
sealed class Analysis(BossModule module) : Components.CastHint(module, (uint)AID.Analysis, "Face open weakpoint to charging adds");
sealed class PreciseStrike(BossModule module) : Components.CastWeakpoint(module, (uint)AID.PreciseStrike, new AOEShapeRect(60f, 3f), (uint)SID.FrontUnseen, (uint)SID.BackUnseen, default, default);

sealed class CE64FeelingTheBurnStates : StateMachineBuilder
{
    public CE64FeelingTheBurnStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DiveFormation>()
            .ActivateOnEnter<AntiPersonnelMissile>()
            .ActivateOnEnter<ChainCannonEscort>()
            .ActivateOnEnter<ChainCannonBoss>()
            .ActivateOnEnter<SurfaceMissile>()
            .ActivateOnEnter<SuppressiveMagitekRays>()
            .ActivateOnEnter<Analysis>()
            .ActivateOnEnter<PreciseStrike>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CriticalEngagement, GroupID = 778, NameID = 18)] // bnpcname=9945
public sealed class CE64FeelingTheBurn(WorldState ws, Actor primary) : BossModule(ws, primary, new(-240f, -230f), new ArenaBoundsSquare(24f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(Enemies((uint)OID.Escort2));
    }

    protected override bool CheckPull() => base.CheckPull() && Raid.Player() is Actor player && player.Position.InSquare(Arena.Center, 24f);
}
