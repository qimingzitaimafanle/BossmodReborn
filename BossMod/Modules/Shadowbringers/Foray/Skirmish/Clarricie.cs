namespace BossMod.Shadowbringers.Foray.Skirmish.Clarricie;

public enum OID : uint
{
    Boss = 0x339A,
    Lyuba = 0x33CA
}

public enum AID : uint
{
    TrunkTawse = 24660, // Lyuba->self, 4.0s cast, range 27 120-degree cone
    AncientStone = 25012, // Lyuba->location, 3.0s cast, range 5 circle
    BloodCyclone = 25052, // Boss->self, 3.0s cast, range 5 circle
    SoulVacuum = 24834, // Lyuba->self, 6.0s cast, 60-degree cone, pulls targets in
    Stomp = 24855, // Lyuba->self, 4.0s cast, range 20 circle
    TuskCharge = 25027, // Lyuba->location, 4.0s cast, width 20
    LastEffort = 25029 // Boss->Lyuba, 4.0s cast, interruptible
}

abstract class ClarricieAOE(BossModule module, AID aid, OID source, AOEShape shape) : SkirmishAOE(module, (uint)aid, shape)
{
    protected override bool Accept(Actor caster, ActorCastInfo spell) => caster.OID == (uint)source && base.Accept(caster, spell);
}

sealed class TrunkTawse(BossModule module) : ClarricieAOE(module, AID.TrunkTawse, OID.Lyuba, new AOEShapeCone(27f, 60f.Degrees()));
sealed class AncientStone(BossModule module) : ClarricieAOE(module, AID.AncientStone, OID.Lyuba, new AOEShapeCircle(5f));
sealed class BloodCyclone(BossModule module) : ClarricieAOE(module, AID.BloodCyclone, OID.Boss, new AOEShapeCircle(5f));

sealed class SoulVacuum(BossModule module) : ClarricieAOE(module, AID.SoulVacuum, OID.Lyuba, new AOEShapeCone(60f, 30f.Degrees()));
sealed class Stomp(BossModule module) : ClarricieAOE(module, AID.Stomp, OID.Lyuba, new AOEShapeCircle(20f));

sealed class TuskCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.TuskCharge, 10f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster is { OID: (uint)OID.Lyuba, FateID: 1734, IsAlly: false } && !spell.EventHappened)
            base.OnCastStarted(caster, spell);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
            Remove(caster.InstanceID);
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor.InstanceID);

    private void Remove(ulong id)
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (Casters[i].ActorID == id)
                Casters.RemoveAt(i);
    }

    public override void Update()
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
            if (WorldState.CurrentTime > Casters[i].Activation.AddSeconds(0.6))
                Casters.RemoveAt(i);
    }
}

sealed class LastEffort(BossModule module) : Components.CastInterruptHint(module, (uint)AID.LastEffort, showNameInHint: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster is { OID: (uint)OID.Boss, FateID: 1734, IsAlly: false } && spell.Interruptible)
            base.OnCastStarted(caster, spell);
    }
}

sealed class ClarricieStates : BozjaSkirmishStates
{
    public ClarricieStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<TrunkTawse>()
            .ActivateOnEnter<AncientStone>()
            .ActivateOnEnter<BloodCyclone>()
            .ActivateOnEnter<SoulVacuum>()
            .ActivateOnEnter<Stomp>()
            .ActivateOnEnter<TuskCharge>()
            .ActivateOnEnter<LastEffort>();
    }
}

// Clarricie can be friendly or already gone on late entry. Prefer Lyuba so
// the same module also handles her withdrawal during an ongoing fight.
public abstract class ClarricieSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1734, new(-345.09f, -552.77f), [(uint)OID.Lyuba, (uint)OID.Boss]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1734u)]
public sealed class Clarricie(WorldState ws, Actor primary) : ClarricieSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1734u,
    PrimaryActorOID = (uint)OID.Lyuba, StatesType = typeof(ClarricieStates))]
public sealed class Lyuba(WorldState ws, Actor primary) : ClarricieSkirmish(ws, primary);
