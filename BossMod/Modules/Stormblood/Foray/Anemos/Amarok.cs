namespace BossMod.Stormblood.Foray.Anemos.Amarok;

public enum OID : uint
{
    Boss = 0x216A,
    VoidSpark = 0x216B
}

public enum AID : uint
{
    AutoAttack = 10792,
    HoundOutOfHell = 10703, // Boss->location, 3.0s cast, width 14 charge
    TailBlow = 10704, // Boss->self, 2.0s cast, range 12+R 90-degree rear cone, 5y knockback
    LightningBolt = 10705, // Boss->location, no cast, range 8 circle
    Shock = 10706, // VoidSpark->self, 1.5s cast, range 6 circle
    InfernalTrinity = 10708, // Boss->self, 6.0s interruptible cast
    PredatorClaws = 10710 // Boss->self, no cast, range 9+R 90-degree cone
}

sealed class HoundOutOfHell(BossModule module) : Components.ChargeAOEs(module, (uint)AID.HoundOutOfHell, 7f);
// The cast rotation already points backwards, unlike Amarok's facing at impact.
sealed class TailBlow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailBlow, Cone)
{
    public static readonly AOEShapeCone Cone = new(18f, 45f.Degrees());
}

sealed class TailBlowKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.TailBlow, 5f, shape: TailBlow.Cone);
sealed class Shock(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shock, 6f);
sealed class InfernalTrinity(BossModule module) : Components.CastInterruptHint(module, (uint)AID.InfernalTrinity);
sealed class PredatorClaws(BossModule module) : FacingCleave(module, (uint)AID.PredatorClaws, new AOEShapeCone(15f, 45f.Degrees()));

sealed class AmarokStates : StateMachineBuilder
{
    public AmarokStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HoundOutOfHell>()
            .ActivateOnEnter<TailBlow>()
            .ActivateOnEnter<TailBlowKnockback>()
            .ActivateOnEnter<Shock>()
            .ActivateOnEnter<InfernalTrinity>()
            .ActivateOnEnter<PredatorClaws>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1340, SortOrder = 18)]
public sealed class Amarok(WorldState ws, Actor primary) : AnemosNM(ws, primary);
