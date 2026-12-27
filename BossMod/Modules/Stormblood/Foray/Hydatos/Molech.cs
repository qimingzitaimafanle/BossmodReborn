namespace BossMod.Stormblood.Foray.Hydatos.Molech;

public enum OID : uint
{
    Boss = 0x275D, // R6.0
    Adulator = 0x275E, // R2.8
    HydatosTsanahale = 0x26AA, // R1.2
    ValNullchu = 0x26B2 // R6.0
}

public enum AID : uint
{
    AutoAttack = 15492, // Boss->player, no cast, single-target

    W11TonzeSwipeAdds = 14978, // Adulator->player, no cast, single-target
    W11TonzeSwipe = 14972, // Boss->self, 3.0s cast, range 9 120-degree cone, knockback 10
    W111TonzeSwing = 14973, // Boss->self, 4.0s cast, range 13 circle, knockback 10
    OrderToAssault = 14975, // Boss->Adulators, 3.0s cast, Aggressive Posture
    OrderToStandFast = 14976, // Boss->Adulators, 3.0s cast, Defensive Posture
    W111TonzeSwingAdds = 14979, // Adulator->self, 3.0s cast, range 13 circle, Down for the Count
    W111TonzeSwingBig = 14974, // Boss->self, 4.0s cast, range 20 circle, knockback 10
    ZoomIn = 14980, // Adulator->location, 3.0s cast, width 8 rect charge, Down for the Count
    WingsOfWoe = 15276, // HydatosTsanahale->player, 4.0s interruptible cast, range 6 circle
    Deeproot = 15295, // ValNullchu->player, 3.0s cast, range 6 circle
    OdiousAir = 15296 // ValNullchu->self, 4.0s cast, range 8 120-degree cone
}

class W11TonzeSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.W11TonzeSwipe, Molech.Swipe);
class W111TonzeSwing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.W111TonzeSwing, Molech.Swing);
class W111TonzeSwingBig(BossModule module) : Components.SimpleAOEs(module, (uint)AID.W111TonzeSwingBig, Molech.BigSwing);
sealed class SwipeKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.W11TonzeSwipe, 10f, shape: Molech.Swipe);
sealed class SwingKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.W111TonzeSwing, 10f, shape: Molech.Swing);
sealed class BigSwingKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.W111TonzeSwingBig, 10f, shape: Molech.BigSwing);

sealed class OrderToAssault(BossModule module) : Components.CastHint(module, (uint)AID.OrderToAssault, "Adulators will charge!");
sealed class OrderToStandFast(BossModule module) : Components.CastHint(module, (uint)AID.OrderToStandFast, "Watch for circles around the Adulators!");
class W111TonzeSwingAdds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.W111TonzeSwingAdds, 13f);
// ChargeAOEs quantizes the origin. Allow for grid rounding so targets at the endpoint stay inside.
class ZoomIn(BossModule module) : Components.ChargeAOEs(module, (uint)AID.ZoomIn, 4f, extraLengthFront: 0.05f);

sealed class WingsOfWoe(BossModule module) : Components.BaitAwayCast(module, (uint)AID.WingsOfWoe, 6f);
sealed class WingsOfWoeInterrupt(BossModule module) : Components.CastInterruptHint(module, (uint)AID.WingsOfWoe, showNameInHint: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Interruptible && caster.OID == (uint)OID.HydatosTsanahale && Raid.FindSlot(spell.TargetID) is >= 0 and < PartyState.MaxPartySize)
        {
            base.OnCastStarted(caster, spell);
        }
    }
}

sealed class Deeproot(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Deeproot, 6f, endsOnCastEvent: true)
{
    // Damage can arrive over three seconds after the cast bar disappears. Follow the target until impact.
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster.OID == (uint)OID.ValNullchu)
        {
            CurrentBaits.RemoveAll(b => b.Source == caster);
            base.OnCastStarted(caster, spell);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && spell.NPCRemainingTime > ActorCastInfo.NPCFinishDelay)
            CurrentBaits.RemoveAll(b => b.Source == caster);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var bait in ActiveBaits)
        {
            if (bait.Target == actor)
            {
                // Spread from allies at this cast's activation, even if another Nullchu marks one of them.
                foreach (var ally in Raid.WithoutSlot())
                    if (ally != actor && ally.Type != ActorType.Pet)
                        hints.AddForbiddenZone(bait.Shape, ally.Position, activation: bait.Activation);
            }
            else
            {
                // Leave a yard for movement between path updates. The visible damage radius stays at six.
                hints.AddForbiddenZone(new SDCircle(bait.Target.Position, 7f), bait.Activation);
            }
            var targetSlot = Raid.FindSlot(bait.Target.InstanceID);
            if (targetSlot is >= 0 and < PartyState.MaxPartySize)
                hints.AddPredictedDamage(new BitMask().WithBit(targetSlot), bait.Activation, DamageType);
        }
    }

    public override void Update()
    {
        for (var i = CurrentBaits.Count - 1; i >= 0; --i)
        {
            var bait = CurrentBaits[i];
            if (bait.Source.IsDeadOrDestroyed || bait.Target.IsDeadOrDestroyed || bait.Activation.AddSeconds(3.5) < WorldState.CurrentTime)
                CurrentBaits.RemoveAt(i);
        }
    }
}

sealed class OdiousAir(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OdiousAir, new AOEShapeCone(8f, 60f.Degrees()));
sealed class AvoidValNullchuPulls(BossModule module) : AvoidSplashPulls(module, (uint)OID.ValNullchu);

class MolechStates : StateMachineBuilder
{
    public MolechStates(Molech module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<W11TonzeSwipe>()
            .ActivateOnEnter<W111TonzeSwing>()
            .ActivateOnEnter<W111TonzeSwingAdds>()
            .ActivateOnEnter<W111TonzeSwingBig>()
            .ActivateOnEnter<SwipeKnockback>()
            .ActivateOnEnter<SwingKnockback>()
            .ActivateOnEnter<BigSwingKnockback>()
            .ActivateOnEnter<OrderToAssault>()
            .ActivateOnEnter<OrderToStandFast>()
            .ActivateOnEnter<ZoomIn>()
            .ActivateOnEnter<WingsOfWoe>()
            .ActivateOnEnter<WingsOfWoeInterrupt>()
            .ActivateOnEnter<Deeproot>()
            .ActivateOnEnter<OdiousAir>()
            .ActivateOnEnter<AvoidValNullchuPulls>()
            .Raw.Update = () => module.BossDead && !module.AdulatorsCasting;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1414, SortOrder = 3)]
public class Molech(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    internal static readonly AOEShapeCone Swipe = new(9f, 60f.Degrees());
    internal static readonly AOEShapeCircle Swing = new(13f);
    internal static readonly AOEShapeCircle BigSwing = new(20f);

    internal bool BossDead => PrimaryActor.IsDeadOrDestroyed || PrimaryActor.HPMP.CurHP == 0;
    internal bool AdulatorsCasting => Pending(FindComponent<W111TonzeSwingAdds>()) || Pending(FindComponent<ZoomIn>());

    // A final swing can resolve after Molech dies. Never wait for idle adds or a missing cast end.
    private bool Pending(Components.SimpleAOEs? component)
    {
        if (component != null)
        {
            foreach (var aoe in component.Casters)
            {
                if (aoe.Activation.AddSeconds(0.5) >= WorldState.CurrentTime && WorldState.Actors.Find(aoe.ActorID) is
                    { OID: (uint)OID.Adulator, IsDeadOrDestroyed: false, CastInfo.EventHappened: false } add && add.FateID == PrimaryActor.FateID)
                {
                    return true;
                }
            }
        }
        return false;
    }

    protected override bool CheckPull() => base.CheckPull() && !BossDead && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => WorldState.Client.ActiveFate.ID != Info?.NameID || base.CheckReset() && !(BossDead && AdulatorsCasting);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Adulator));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Priority is >= 0 or AIHints.Enemy.PriorityUndesirable)
            {
                if (e.Actor == PrimaryActor && !BossDead)
                    e.Priority = 1;
                else if (e.Actor.OID == (uint)OID.Adulator)
                    e.Priority = AIHints.Enemy.PriorityPointless;
            }
        }
    }
}
