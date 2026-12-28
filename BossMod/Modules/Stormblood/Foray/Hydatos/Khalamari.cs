namespace BossMod.Stormblood.Foray.Hydatos.Khalamari;
public enum OID : uint
{
    Boss = 0x2688, // R4.000
    Paralarva = 0x26F0, // R2.000
    FlawlessBubble = 0x26F1, // R1.000
    Xzomit = 0x26AB // R2.000, outside the FATE
}
public enum AID : uint
{
    AutoAttack = 14858, // Boss->player, no cast, single-target
    MantleDrill = 14860, // Boss->player, 3.0s cast, width 3 rect
    WatergaIII = 14861, // Boss->location, 3.0s cast, range 8 circle
    ParalarvaAutoAttack = 14862, // Paralarva->player, no cast, single-target
    ParalarvaMantleDrill = 14863, // Paralarva->player, 3.0s cast, width 3 rect
    Burst = 14864, // FlawlessBubble->self, no cast, visual
    Riptide = 14865, // FlawlessBubble->self, 1.0s cast, range 5 circle, pull and stun
    WateryGrave = 14866, // FlawlessBubble->self, no cast, range 2 circle, traps players
    XzomitAutoAttack = 15208, // Xzomit->player, no cast, single-target
    MantlePierce = 15278 // Xzomit->player, 3.0s cast, width 3 rect, knockback 10
}
public enum SID : uint
{
    Stun = 149, // FlawlessBubble->player
    WateryGrave = 1768 // FlawlessBubble->player
}
// Allow for position rounding when multiple players share a lane's endpoint.
abstract class MantleLane(BossModule module, AID aid) : Components.BaitAwayChargeCast(module, (uint)aid, 1.5f)
{
    public override void Update()
    {
        foreach (ref var bait in CollectionsMarshal.AsSpan(CurrentBaits))
        {
            var length = bait.Source.DistanceToPoint(bait.Target.Position) + 0.05f;
            if (bait.Shape is AOEShapeRect rect && rect.LengthFront != length)
                bait.Shape = new AOEShapeRect(length, rect.HalfWidth);
        }
    }
}
sealed class MantleDrill(BossModule module) : MantleLane(module, AID.MantleDrill);

sealed class ParalarvaMantleDrill : MantleLane
{
    // Several larvae can aim at different players trapped in one bubble. Keep each cast's own damage time.
    public ParalarvaMantleDrill(BossModule module) : base(module, AID.ParalarvaMantleDrill) => DamageType = AIHints.PredictedDamageType.None;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var bait in ActiveBaits)
        {
            var targetSlot = Raid.FindSlot(bait.Target.InstanceID);
            if (targetSlot is >= 0 and < PartyState.MaxPartySize)
                hints.AddPredictedDamage(new BitMask().WithBit(targetSlot), bait.Activation, AIHints.PredictedDamageType.Tankbuster);
        }
    }
}

sealed class MantlePierce(BossModule module) : MantleLane(module, AID.MantlePierce);
sealed class MantlePierceKnockback(BossModule module) : Components.GenericKnockback(module)
{
    private readonly MantlePierce _pierce = module.FindComponent<MantlePierce>()!;
    private readonly List<Knockback> _sources = [];
    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _sources.Clear();
        foreach (var bait in _pierce.CurrentBaits)
            if (!bait.Source.IsDeadOrDestroyed)
                _sources.Add(new(bait.Source.Position, 10f, bait.Activation, actor == bait.Target ? null : bait.Shape,
                    bait.Rotation, actorID: bait.Source.InstanceID));
        if (_sources.Count > 1)
            SortHelpers.SortKnockbacksByActivation(_sources);
        return CollectionsMarshal.AsSpan(_sources);
    }
}
sealed class WatergaIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WatergaIII, 8f);
sealed class Riptide(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Riptide, Khalamari.Suction);
sealed class RiptidePull(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Riptide, 30f,
    shape: Khalamari.Suction, kind: Kind.TowardsOrigin);
sealed class FlawlessBubbles(BossModule module) : Components.GenericAOEs(module, (uint)AID.WateryGrave, "Stay clear of the bubbles!")
{
    private static readonly AOEShapeCircle grave = new(2f);
    private readonly Dictionary<ulong, DateTime> _moving = [];
    private readonly Dictionary<ulong, AOEInstance> _graves = [];
    private readonly List<AOEInstance> _aoes = [];
    private bool Active(Actor bubble) => bubble.InCombat && !bubble.IsDeadOrDestroyed && bubble.FateID == Module.PrimaryActor.FateID;
    public override void Update()
    {
        // Waiting for the one-second cast can leave too little time to get out. Only warn while the bubble is moving.
        foreach (var bubble in Module.Enemies((uint)OID.FlawlessBubble))
        {
            var id = bubble.InstanceID;
            if (!Active(bubble))
            {
                Clear(id);
                continue;
            }
            if (_graves.TryGetValue(id, out var aoe) && aoe.Activation.AddSeconds(0.5d) < WorldState.CurrentTime)
                _graves.Remove(id);
            if (bubble.CastInfo == null && bubble.LastFrameMovement != default && !_graves.ContainsKey(id))
                _moving[id] = WorldState.FutureTime(0.5d);
        }
    }
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        foreach (var bubble in Module.Enemies((uint)OID.FlawlessBubble))
        {
            if (!Active(bubble))
                continue;
            var id = bubble.InstanceID;
            if (_graves.TryGetValue(id, out var aoe))
                _aoes.Add(aoe);
            else if (bubble.CastInfo == null && _moving.GetValueOrDefault(id) >= WorldState.CurrentTime && bubble.Position.InCircle(actor.Position, 20f))
                _aoes.Add(new(Khalamari.Suction, bubble.Position, actorID: id));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Riptide)
            Clear(caster.InstanceID); // switch to the actual cast location, which can be ahead of the moving bubble
    }
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Riptide)
            _graves[caster.InstanceID] = new(grave, caster.Position, activation: WorldState.FutureTime(1.1d), actorID: caster.InstanceID);
        else if (spell.Action.ID is (uint)AID.WateryGrave or (uint)AID.Burst)
            Clear(caster.InstanceID);
    }
    public override void OnActorDestroyed(Actor actor) => Clear(actor.InstanceID);
    private void Clear(ulong id)
    {
        _moving.Remove(id);
        _graves.Remove(id);
    }
}
sealed class AvoidXzomitPulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.Xzomit)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // The module can outlive Khalamari to handle the remaining bubbles.
        if (Module is Khalamari { BossDead: false })
            base.AddAIHints(slot, actor, assignment, hints);
    }
}

sealed class KhalamariStates : StateMachineBuilder
{
    public KhalamariStates(Khalamari module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AvoidXzomitPulls>()
            .ActivateOnEnter<MantleDrill>()
            .ActivateOnEnter<ParalarvaMantleDrill>()
            .ActivateOnEnter<WatergaIII>()
            .ActivateOnEnter<FlawlessBubbles>()
            .ActivateOnEnter<Riptide>()
            .ActivateOnEnter<RiptidePull>()
            .ActivateOnEnter<MantlePierce>()
            .ActivateOnEnter<MantlePierceKnockback>()
            .Raw.Update = () => module.BossDead && !module.BubblesPending;
    }
}
[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1412, SortOrder = 1)]
public sealed class Khalamari(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    internal static readonly AOEShapeCircle Suction = new(5f);
    internal bool BossDead => PrimaryActor.IsDeadOrDestroyed || PrimaryActor.HPMP.CurHP == 0;
    // A chasing bubble can start Riptide after Khalamari dies. Bound the wait even if combat or despawn events are missing.
    private DateTime _waitUntil;
    internal bool BubblesPending
    {
        get
        {
            if (WorldState.CurrentTime < _waitUntil)
                foreach (var bubble in Enemies((uint)OID.FlawlessBubble))
                    if (bubble.InCombat && !bubble.IsDeadOrDestroyed && bubble.FateID == PrimaryActor.FateID)
                        return true;
            return false;
        }
    }
    protected override void UpdateModule()
    {
        base.UpdateModule();
        if (!BossDead)
            _waitUntil = WorldState.FutureTime(4d);
    }
    protected override bool CheckPull() => base.CheckPull() && !BossDead && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => WorldState.Client.ActiveFate.ID != Info?.NameID || base.CheckReset() && !(BossDead && BubblesPending);
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Paralarva));
    }
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (!BossDead && hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
