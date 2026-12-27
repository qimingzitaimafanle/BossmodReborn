namespace BossMod.Stormblood.Foray.Anemos.Serket;

public enum OID : uint
{
    Boss = 0x2124,
    TremblorHelper = 0x2169,
    Helper = 0x216C
}

public enum AID : uint
{
    AutoAttack = 10840, // attack, single-target
    VenomStorm = 10694, // 30y circle, poison and 5y knockback
    TremblorOuter = 10696, // 20-30y donut
    TremblorMiddle = 10697, // 10-20y donut
    TremblorInner = 10698, // 10y circle
    VenomShotVisual = 10699, // 5.0s cast, applies Prey
    VenomShot = 10700 // spread on cast targets
}

sealed class VenomStorm(BossModule module) : Components.RaidwideCast(module, (uint)AID.VenomStorm, "Raidwide + poison + knockback");
sealed class VenomStormKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.VenomStorm, 5f, shape: new AOEShapeCircle(30f));

// Use each helper's own cast and omen. A storm alone does not guarantee any particular ring.
sealed class TremblorOuter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TremblorOuter, new AOEShapeDonut(20f, 30f));
sealed class TremblorMiddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TremblorMiddle, new AOEShapeDonut(10f, 20f));
sealed class TremblorInner(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TremblorInner, 10f);

sealed class VenomShotVisual(BossModule module) : Components.CastHint(module, (uint)AID.VenomShotVisual, "Venom Shot marks a player for Prey")
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active && Casters[0].CastInfo?.TargetID == actor.InstanceID)
            hints.Add("Prey on you!");
    }
}

sealed class VenomShot(BossModule module) : AnemosSpread(module, (uint)AID.VenomShot, 5f);

sealed class SerketStates : StateMachineBuilder
{
    public SerketStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VenomStorm>()
            .ActivateOnEnter<VenomStormKnockback>()
            .ActivateOnEnter<TremblorOuter>()
            .ActivateOnEnter<TremblorMiddle>()
            .ActivateOnEnter<TremblorInner>()
            .ActivateOnEnter<VenomShotVisual>()
            .ActivateOnEnter<VenomShot>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 283, NameID = 1339, SortOrder = 11)]
public sealed class Serket(WorldState ws, Actor primary) : AnemosNM(ws, primary);
