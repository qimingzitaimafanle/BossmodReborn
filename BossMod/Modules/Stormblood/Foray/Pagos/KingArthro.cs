namespace BossMod.Stormblood.Foray.Pagos.KingArthro;

public enum OID : uint
{
    Boss = 0x23A3, // R4.2
    KnightCrab = 0x23A4,
    Bubble = 0x23A5
}

public enum AID : uint
{
    BubbleShower = 11618,
    Riptide = 11619, // Bubble->self, pulls into Watery Grave
    WateryGrave = 11620, // Bubble->self, instant
    PoisongaII = 11622, // visual only
    Water = 11627, // KnightCrab->player
    HundredFists = 11629
}

public enum SID : uint
{
    HundredFists = 1594
}

sealed class BubbleShower(BossModule module) : Components.CastHint(module, (uint)AID.BubbleShower, "Avoid the bubbles!");
sealed class PoisongaII(BossModule module) : Components.CastHint(module, (uint)AID.PoisongaII, "Poisonga II", true);
sealed class Water(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Water, "", AIHints.PredictedDamageType.None);

sealed class HundredFists(BossModule module) : Components.CastHint(module, (uint)AID.HundredFists, "Hundred Fists", true)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        base.AddGlobalHints(actor, hints);
        if (!Active && Module.PrimaryActor.FindStatus(SID.HundredFists) is { } buff && buff.ExpireAt > WorldState.CurrentTime)
        {
            hints.Add($"Faster attacks ({(buff.ExpireAt - WorldState.CurrentTime).TotalSeconds:f1}s)");
        }
    }
}

// Attract 18 has a 30y cap, but only players inside the 5y circle are pulled.
sealed class RiptidePull(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Riptide, 30f, shape: new AOEShapeCircle(5f), kind: Kind.TowardsOrigin);

sealed class Riptide(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Riptide, 5f)
{
    // Bubbles remain alive for several seconds after resolving Watery Grave.
    private readonly HashSet<ulong> _spent = [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID is (uint)AID.Riptide or (uint)AID.WateryGrave)
        {
            _spent.Add(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor) => _spent.Remove(actor.InstanceID);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        // Bubbles move before starting their short cast. Only the cast locks the impact point.
        foreach (var bubble in Module.Enemies((uint)OID.Bubble))
        {
            if (!bubble.IsDead && bubble.CastInfo == null && !_spent.Contains(bubble.InstanceID))
            {
                Arena.Actor(bubble, Colors.Object, true);
                Arena.ZoneCircleOutline(bubble.Position, 5f, Colors.Object);
            }
        }
    }
}

sealed class WateryGrave(BossModule module) : Components.GenericAOEs(module, (uint)AID.WateryGrave)
{
    private static readonly AOEShapeCircle _shape = new(2f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Riptide)
        {
            _aoes.Add(new(_shape, caster.CastInfo?.LocXZ ?? caster.Position, activation: WorldState.FutureTime(1.1d), actorID: caster.InstanceID));
        }
        else if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoes.RemoveAll(a => a.ActorID == caster.InstanceID);
        }
    }

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].Activation.AddSeconds(0.5d) < WorldState.CurrentTime || WorldState.Actors.Find(_aoes[i].ActorID) is not { IsDead: false })
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class KingArthroStates : PagosStates
{
    public KingArthroStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<BubbleShower>()
            .ActivateOnEnter<PoisongaII>()
            .ActivateOnEnter<Water>()
            .ActivateOnEnter<HundredFists>()
            .ActivateOnEnter<Riptide>()
            .ActivateOnEnter<RiptidePull>()
            .ActivateOnEnter<WateryGrave>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1360, SortOrder = 10)]
public sealed class KingArthro(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.KnightCrab);
