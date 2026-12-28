namespace BossMod.Stormblood.Foray.Hydatos.ProvenanceWatcher;

public enum OID : uint
{
    Boss = 0x2686, // R12.000, x1
    Helper1 = 0x2687, // R0.500, x1
    Charybdis = 0x2768, // R1.000, x0 (spawn during fight)
    Helper3 = 0x277B, // R0.500, x0 (spawn during fight)
    Helper4 = 0x277E, // R12.000, x0 (spawn during fight)
    Icicle = 0x2769, // R2.500, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 14983, // Boss->player, no cast, single-target
    TheScarletPrice = 15001, // Boss->player, 5.0s cast, range 3 circle
    TheScarletWhisper = 15000, // Boss->self, 4.0s cast, range 10+R 120-degree cone
    Reforge = 14987, // Boss->self, 5.0s cast, single-target
    TakeFlight = 14990, // Boss->self, no cast, visual
    SwatVisual = 14991, // Helper4->self, no cast, model change
    Invincibility = 16168, // Boss->self, no cast, grants Invincibility
    EuhedralSwat = 14992, // Helper4->self, 6.0s cast, range 100 width 26 rect
    Touchdown = 14993, // Boss->self, no cast, range 50 circle
    PillarImpact = 15346, // Icicle->self, 2.5s cast, range 4+R circle
    PillarPierce = 15344, // Icicle->self, 4.0s cast, range 50+R width 10 rect
    Thunderstorm = 15005, // Helper3->location, 3.0s cast, range 5 circle
    IceAndLevin = 14997, // Boss->self, 5.0s cast, single-target
    Chillstorm = 15006, // Helper3->self, no cast, range 10-40 donut
    IceAndWind = 14996, // Boss->self, 5.0s cast, single-target
    Charybdis = 15002, // Charybdis->location, no cast, range 6 circle
    HotTailFirst = 14999, // Boss->self, 5.0s cast, range 65+R width 16 rect
    HotTailSecond = 15007, // Boss->self, no cast, range 65+R width 16 rect
    AkhMornFirst = 14994, // Boss->players, 5.0s cast, range 6 circle
    AkhMornRest = 14995, // Boss->players, no cast, range 6 circle
    DiffractiveBreak = 14998 // Boss->self, 4.0s cast, range 40 circle
}

public enum SID : uint
{
    Invincibility = 1829 // Boss->self, airborne
}

class Reforge(BossModule module) : Components.CastHint(module, (uint)AID.Reforge, "Elemental aspect changing!");

class DiffractiveBreak(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiffractiveBreak, "Mitigate Diffractive Break or stay beyond 40y!")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var caster in Casters)
        {
            if (caster.CastInfo is { } spell)
            {
                var targets = Raid.WithSlot().MaskInRadius(spell.LocXZ, 40f);
                if (targets != default)
                    hints.AddPredictedDamage(targets, Module.CastFinishAt(spell));
            }
        }
    }
}

class TheScarletPrice(BossModule module) : Components.BaitAwayCast(module, (uint)AID.TheScarletPrice, 3f, true);
class TheScarletWhisper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheScarletWhisper, new AOEShapeCone(22f, 60f.Degrees()));
class EuhedralSwat(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EuhedralSwat, new AOEShapeRect(100f, 13f));
class Touchdown(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Touchdown, 3.1d, "Mitigate Touchdown near the FATE center!")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Activation == default)
            return;
        // The untargetable boss is still at the takeoff point until just before landing.
        var targets = Raid.WithSlot().MaskInRadius(new WPos(WorldState.Client.ActiveFate.Center), 50f);
        if (targets != default)
            hints.AddPredictedDamage(targets, Activation);
    }

    public override void Update()
    {
        if (Activation != default && Activation.AddSeconds(1) < WorldState.CurrentTime)
            Activation = default;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);

        if (Activation == default && spell.Action.ID == (uint)AID.EuhedralSwat)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}
class PillarImpact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PillarImpact, 6.5f);
class PillarPierce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PillarPierce, new AOEShapeRect(52.5f, 5));
class Thunderstorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderstorm, 5f);

class IceAndLevin(BossModule module) : Components.GenericAOEs(module, (uint)AID.Chillstorm)
{
    private AOEInstance[] _aoe = [];
    // Hits just past 10y rule out the old 11y safe center.
    private static readonly AOEShapeDonut donut = new(10f, 40f);

    private bool Pending => _aoe.Length > 0 && _aoe[0].Activation.AddSeconds(1) >= WorldState.CurrentTime;
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Pending ? _aoe : [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.IceAndLevin)
        {
            _aoe = [new(donut, spell.LocXZ, default, Module.CastFinishAt(spell, 1d))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.IceAndLevin && !spell.EventHappened)
            _aoe = [];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.IceAndLevin)
        {
            // A delayed confirmation can arrive less than a second before the helper hits.
            var activation = WorldState.FutureTime(1d);
            if (Pending)
                activation = _aoe[0].Activation.Clamp(WorldState.CurrentTime, activation);
            _aoe = [new(donut, caster.Position, default, activation)];
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}
class Charybdis(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(6f);

    private readonly List<AOEInstance> _fields = [];
    private readonly Dictionary<ulong, int> _pulses = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_fields);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID != (uint)OID.Charybdis || actor.IsDeadOrDestroyed || !_pulses.TryAdd(actor.InstanceID, 0))
            return;
        // The first pulse follows Ice and Wind by about a second. Existing fields can already be active on entry.
        var activation = Module.PrimaryActor.CastInfo is { Action.ID: (uint)AID.IceAndWind } cast
            ? Module.CastFinishAt(cast, 1d) : WorldState.CurrentTime;
        _fields.Add(new(circle, actor.Position.Quantized(), activation: activation, actorID: actor.InstanceID));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Charybdis && _pulses.TryGetValue(caster.InstanceID, out var count))
        {
            if (count == 18)
                Remove(caster);
            else
                _pulses[caster.InstanceID] = count + 1;
        }
    }

    public override void OnActorDeath(Actor actor) => Remove(actor);
    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        if (_pulses.Remove(actor.InstanceID))
            _fields.RemoveAll(field => field.ActorID == actor.InstanceID);
    }
}

class HotTail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HotTailFirst, new AOEShapeRect(77f, 8f));

class HotTailSecond(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect rect = new(77f, 8f, 77f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) =>
        _aoe.Length > 0 && _aoe[0].Activation.AddSeconds(1) >= WorldState.CurrentTime ? _aoe : [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HotTailFirst)
        {
            _aoe = [new(rect, caster.Position, spell.Rotation, WorldState.FutureTime(3.1d))];
        }
        else if (spell.Action.ID == (uint)AID.HotTailSecond)
        {
            _aoe = [];
        }
    }
}

class AkhMorn(BossModule module) : Components.GenericStackSpread(module)
{
    private int _hits;

    private void Mark(ulong id, DateTime activation)
    {
        Stacks.Clear();
        if (WorldState.Actors.Find(id) is { IsDeadOrDestroyed: false } target)
            Stacks.Add(new(target, 6f, activation: activation));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AkhMornFirst)
        {
            _hits = 0;
            Mark(spell.TargetID, Module.CastFinishAt(spell));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        // Cast end can precede the first damage event. Clear immediately only on an early cancellation.
        if (spell.Action.ID == (uint)AID.AkhMornFirst && _hits == 0 && Stacks.Count > 0 && Stacks[0].Activation > WorldState.FutureTime(0.3))
            Stacks.Clear();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AkhMornFirst)
            _hits = 1;
        else if (spell.Action.ID == (uint)AID.AkhMornRest && _hits != 0)
            ++_hits;
        else
            return;

        if (_hits == 4)
        {
            _hits = 0;
            Stacks.Clear();
        }
        else
            Mark(spell.MainTargetID, WorldState.FutureTime(_hits == 1 ? 2.1 : 1.1));
    }

    public override void Update()
    {
        if (Stacks.Count > 0 && (Stacks[0].Target.IsDeadOrDestroyed || Stacks[0].Activation.AddSeconds(0.7) < WorldState.CurrentTime))
            Stacks.Clear();
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Stacks.Count == 0)
            return;
        var stack = Stacks[0];
        if (stack.Target.IsDeadOrDestroyed)
            return;
        // GenericStackSpread skips positioning for solo players, but a FATE can mark someone outside the party.
        if (actor != stack.Target && Raid.WithSlot().Length == 1)
        {
            var remaining = Math.Max(0f, (float)(stack.Activation - WorldState.CurrentTime).TotalSeconds);
            if (!actor.Position.InCircle(stack.Target.Position, stack.Radius + 6f * remaining))
                return;
            hints.AddForbiddenZone(new SDInvertedCircle(stack.Target.Position.Quantized(), stack.Radius), stack.Activation);
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }
}

class ProvenanceWatcherStates : StateMachineBuilder
{
    public ProvenanceWatcherStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TheScarletPrice>()
            .ActivateOnEnter<TheScarletWhisper>()
            .ActivateOnEnter<Reforge>()
            .ActivateOnEnter<DiffractiveBreak>()
            .ActivateOnEnter<EuhedralSwat>()
            .ActivateOnEnter<Touchdown>()
            .ActivateOnEnter<PillarImpact>()
            .ActivateOnEnter<PillarPierce>()
            .ActivateOnEnter<Thunderstorm>()
            .ActivateOnEnter<IceAndLevin>()
            .ActivateOnEnter<Charybdis>()
            .ActivateOnEnter<HotTail>()
            .ActivateOnEnter<HotTailSecond>()
            .ActivateOnEnter<AkhMorn>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1423, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", SortOrder = 10)]
public class ProvenanceWatcher(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    // Players joining during flight still need the helpers' casts before the boss becomes targetable.
    protected override bool CheckPull() => WorldState.Client.ActiveFate.ID == Info?.NameID && PrimaryActor.InCombat &&
        !PrimaryActor.IsDeadOrDestroyed && (PrimaryActor.IsTargetable || PrimaryActor.FindStatus((uint)SID.Invincibility) != null);
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;
}
