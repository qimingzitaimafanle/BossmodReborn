namespace BossMod.Stormblood.Foray.Anemos.LordOfAnemos;

public enum OID : uint
{
    Boss = 0x2127
}

public enum AID : uint
{
    AutoAttack = 872, // attack, single-target

    CrossAttack = 10972, // single-target cast
    CrossAttackRepeat = 10973, // Cross Attack, single-target
    Inhale = 10974, // Inhale, 4.0s base cast, 30y circle
    Flood = 10975, // Flood, 8y circle
    WaterIII = 10976, // 8y circle
    Benight = 10977 // Benight, 3.0s base cast, single-target
}

sealed class CrossAttack(BossModule module) : Components.SingleTargetCast(module, (uint)AID.CrossAttack);
sealed class CrossAttackRepeat(BossModule module) : FollowUpHits(module, (uint)AID.CrossAttack, (uint)AID.CrossAttackRepeat, 1.1d, 3, 3.08d, AIHints.PredictedDamageType.Tankbuster);
sealed class Inhale(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Inhale, 30f, shape: new AOEShapeCircle(30f), kind: Kind.TowardsOrigin, minDistanceBetweenHitboxes: true);
sealed class Flood(BossModule module) : FollowUpCircle(module, (uint)AID.Inhale, (uint)AID.Flood, 8f, 3.1d);
sealed class WaterIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WaterIII, 8f);
sealed class Benight(BossModule module) : Components.CastHint(module, (uint)AID.Benight, "Single-target Blind")
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active && Casters[0].CastInfo?.TargetID == actor.InstanceID)
            hints.Add("Blind on you!");
    }
}

sealed class LordOfAnemosStates : StateMachineBuilder
{
    public LordOfAnemosStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<CrossAttack>()
            .ActivateOnEnter<CrossAttackRepeat>()
            .ActivateOnEnter<Inhale>()
            .ActivateOnEnter<Flood>()
            .ActivateOnEnter<WaterIII>()
            .ActivateOnEnter<Benight>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1348, SortOrder = 2)]
public sealed class LordOfAnemos(WorldState ws, Actor primary) : AnemosNM(ws, primary);
