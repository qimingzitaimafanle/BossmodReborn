namespace BossMod.Stormblood.Foray.Hydatos.Piasa;

public enum OID : uint
{
    Boss = 0x2762, // R3.360, x1
    PlumeFatale = 0x2763, // R0.500, x1
    PlumePortentious = 0x2764, // R0.500, x0 (spawn during fight)
    VividGastornis = 0x26B3 // R0.900, outside the FATE
}

public enum AID : uint
{
    AutoAttack = 15494, // Boss->player, no cast, single-target

    FeathercutFirst = 15269, // Boss->self, 2.5s cast, range 10 width 4 rect
    FeatherBreeze = 15270, // Boss->self, 4.5s cast, range 40 90-degree cone
    WindUnbound = 15273, // Boss->self, 3.0s cast, range 40+R circle
    Molt = 15334, // Boss->self, 3.0s cast, single-target
    Feathercut = 15335, // Boss->self, 2.5s cast, range 10 width 4 rect
    ThermalTumult = 15274, // PlumePortentious->self, no cast, range 20 circle, sleep
    Wingbeat = 15271, // Boss->self, 3.0s cast, range 12 60-degree cone

    GastornisAutoAttack = 15216, // VividGastornis->player, no cast, single-target
    Peck = 15298 // VividGastornis->player, no cast, single-target
}

public enum SID : uint
{
    Sleep = 1510 // PlumePortentious->player
}

sealed class AvoidGastornisPulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.VividGastornis);
sealed class Molt(BossModule module) : Components.CastHint(module, (uint)AID.Molt, "Watch for exploding plumes!");
sealed class Feathercut(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.FeathercutFirst, (uint)AID.Feathercut], Piasa.Slash);
sealed class FeatherBreeze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FeatherBreeze, new AOEShapeCone(40f, 45f.Degrees()));

sealed class WindUnbound(BossModule module) : Components.RaidwideCast(module, (uint)AID.WindUnbound, "Mitigate Wind Unbound!")
{
    private float Radius => 40f + Module.PrimaryActor.HitboxRadius;
    private WPos _origin;
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor || spell.Action.ID != WatchedAction)
            return;
        base.OnCastStarted(caster, spell);
        _origin = spell.LocXZ;
        // Keep the predicted impact stable when the cast bar reaches zero before the action event.
        _activation = Module.CastFinishAt(spell);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Active && actor.Position.InCircle(_origin, Radius))
            base.AddGlobalHints(actor, hints);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Active)
            return;
        var targets = Raid.WithSlot().MaskInRadius(_origin, Radius);
        if (targets != default)
            hints.AddPredictedDamage(targets, _activation);
    }
}

sealed class Wingbeat(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Wingbeat, new AOEShapeCone(12f, 30f.Degrees()))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var cone in Casters)
        {
            BitMask sleeping = default;
            foreach (var (i, player) in Raid.WithSlot())
                if (cone.Check(player.Position) && player.FindStatus((uint)SID.Sleep)?.ExpireAt >= cone.Activation)
                    sleeping.Set(i);
            if (sleeping != default)
                hints.AddPredictedDamage(sleeping, cone.Activation, AIHints.PredictedDamageType.None);
        }
    }
}

sealed class ThermalTumult(BossModule module) : Components.GenericAOEs(module, (uint)AID.ThermalTumult, "Leave the plume before it puts you to sleep!")
{
    // A plume can burst about a second after Feathercut. Keep the warning through later bursts.
    private const double BurstDelay = 0.95;
    private const double BurstTimeout = 3.85; // measured from Feathercut, independent of the predicted burst time
    private static readonly AOEShapeCircle circle = new(20f);
    private readonly List<AOEInstance> _aoes = [];
    private ulong _candidate;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            var aoe = _aoes[i];
            if (WorldState.Actors.Find(aoe.ActorID) is not { IsDeadOrDestroyed: false } plume ||
                aoe.Activation != default && aoe.Activation.AddSeconds(BurstTimeout - BurstDelay) <= WorldState.CurrentTime)
                _aoes.RemoveAt(i);
            else
                _aoes[i] = aoe with { Origin = plume.Position.Quantized() };
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor)
            return;
        if (spell.Action.ID == (uint)AID.Molt)
        {
            // A surviving plume can burst during the next Molt without a Feathercut hit.
            // Warn only for existing plumes during this cast, with no assumed lifetime or exact countdown.
            foreach (var plume in Module.Enemies((uint)OID.PlumePortentious))
                if (!plume.IsDeadOrDestroyed && !_aoes.Exists(a => a.ActorID == plume.InstanceID))
                    _aoes.Add(new(circle, plume.Position.Quantized(), actorID: plume.InstanceID));
            return;
        }
        if (spell.Action.ID != (uint)AID.Feathercut)
            return;

        // The boss can still be moving towards its cast position when the telegraph appears.
        Actor? target = null;
        var best = float.MaxValue;
        foreach (var plume in Module.Enemies((uint)OID.PlumePortentious))
        {
            if (plume.IsDeadOrDestroyed || !Piasa.Slash.Check(plume.Position, spell.LocXZ, spell.Rotation))
                continue;
            var offset = Math.Abs((plume.Position - spell.LocXZ).Cross(spell.Rotation.ToDirection()));
            if (offset < best)
            {
                best = offset;
                target = plume;
            }
        }
        if (target != null && !_aoes.Exists(a => a.ActorID == target.InstanceID))
        {
            _candidate = target.InstanceID;
            _aoes.Add(new(circle, target.Position.Quantized(), activation: Module.CastFinishAt(spell, BurstDelay), actorID: _candidate));
        }
    }

    private void ClearCandidate()
    {
        if (_candidate != 0)
        {
            _aoes.RemoveAll(a => a.ActorID == _candidate);
            _candidate = 0;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Feathercut)
            ClearCandidate();
        else if (spell.Action.ID == (uint)AID.Molt)
            _aoes.RemoveAll(a => a.Activation == default);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Feathercut)
        {
            // A moving plume can leave the lane before impact. Only the actual targets remain dangerous.
            ClearCandidate();
            foreach (var hit in spell.Targets)
            {
                if (WorldState.Actors.Find(hit.ID) is { OID: (uint)OID.PlumePortentious, IsDeadOrDestroyed: false } plume)
                {
                    _aoes.RemoveAll(a => a.ActorID == plume.InstanceID);
                    _aoes.Add(new(circle, plume.Position.Quantized(), activation: WorldState.FutureTime(BurstDelay), actorID: plume.InstanceID));
                }
            }
        }
        else if (spell.Action.ID == WatchedAction)
            _aoes.RemoveAll(a => a.ActorID == caster.InstanceID);
    }
}

sealed class PiasaStates : StateMachineBuilder
{
    public PiasaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AvoidGastornisPulls>()
            .ActivateOnEnter<Molt>()
            .ActivateOnEnter<WindUnbound>()
            .ActivateOnEnter<Feathercut>()
            .ActivateOnEnter<FeatherBreeze>()
            .ActivateOnEnter<Wingbeat>()
            .ActivateOnEnter<ThermalTumult>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639u, NameID = 1415u, SortOrder = 4)]
public sealed class Piasa(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    internal static readonly AOEShapeRect Slash = new(10f, 2f);

    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
