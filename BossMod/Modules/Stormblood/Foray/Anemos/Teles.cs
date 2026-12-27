namespace BossMod.Stormblood.Foray.Anemos.Teles;

public enum OID : uint
{
    Boss = 0x2164
}

public enum AID : uint
{
    AutoAttack = 10737, // attack, 7y cone + hitbox

    HystericVoice = 10738, // raidwide cast
    EightfoldSuffering = 10739, // Eightfold Suffering, 1.5s base cast, single-target
    FourfoldSuffering = 10740, // 5–50y donut
    Tornado = 10741 // spread on cast targets
}

sealed class AutoAttack(BossModule module) : FacingCleave(module, (uint)AID.AutoAttack, new AOEShapeCone(9.4f, 45f.Degrees()));
sealed class HystericVoice(BossModule module) : Components.RaidwideCast(module, (uint)AID.HystericVoice, "Raidwide + Reduced Immunity");
sealed class EightfoldSuffering(BossModule module) : Components.SingleTargetCast(module, (uint)AID.EightfoldSuffering, "Single-target bleed", AIHints.PredictedDamageType.None)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active && Casters[0].CastInfo?.TargetID == actor.InstanceID)
            hints.Add("Bleed on you!");
    }
}

sealed class FourfoldSuffering(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FourfoldSuffering, new AOEShapeDonut(5f, 50f));
sealed class Tornado(BossModule module) : AnemosSpread(module, (uint)AID.Tornado, 6f);

sealed class TelesStates : StateMachineBuilder
{
    public TelesStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AutoAttack>()
            .ActivateOnEnter<HystericVoice>()
            .ActivateOnEnter<EightfoldSuffering>()
            .ActivateOnEnter<FourfoldSuffering>()
            .ActivateOnEnter<Tornado>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1333, SortOrder = 3)]
public sealed class Teles(WorldState ws, Actor primary) : AnemosNM(ws, primary);
