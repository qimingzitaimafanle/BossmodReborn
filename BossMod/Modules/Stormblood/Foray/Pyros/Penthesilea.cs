namespace BossMod.Stormblood.Foray.Pyros.Penthesilea;

public enum OID : uint
{
    Boss = 0x2486, // R5.2
    CrimsonEmber = 0x2551,
    RainHelper = 0x2555,
    FlareHelper = 0x2556
}

public enum AID : uint
{
    DramaticFlare = 13277, // Boss->player, 5.0s, jumps to target
    CenterOfConvection = 13278, // Boss->self, 3.0s
    BurningLover = 13279, // FlareHelper->location, 4.5s, three simultaneous casts during Dramatic Flare
    RainOfIre = 13280, // Boss->self, 3.0s
    RainOfIreAOE = 13281, // RainHelper->location, 4.0s, three successive casts
    FireFlies = 13282, // Boss->self, 3.0s, summons embers
    RagingInferno = 13283, // 3.0s, sheet only
    Mutation = 13284, // CrimsonEmber->self, 24.0s
    Mutation2 = 13285, // 24.0s, sheet only
    TonguesOfFlame = 13286, // Boss->self, 4.0s
    ArdentCaress = 13287, // Boss->self, 4.0s
    ThrownKiss = 13288 // Boss->player, 5.0s
}

sealed class DramaticFlare(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.DramaticFlare, 8f)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        // The marked player may be outside render range. A donut can follow the jump.
        if (Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.DramaticFlare)
        {
            hints.Add("Spread from the jump target, then watch for the donut");
        }
    }
}
sealed class BurningLover(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BurningLover, 8f);
// The untelegraphed donut follows the jump. Use the new cast origin and stay within the hitbox (inner radius approximate).
sealed class CenterOfConvection(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CenterOfConvection, new AOEShapeDonut(5f, 60f));
sealed class RainOfIre(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RainOfIre, 8f);
sealed class RainOfIreAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RainOfIreAOE, 12f);
sealed class FireFlies(BossModule module) : Components.CastHint(module, (uint)AID.FireFlies, "Embers spawning");
sealed class Mutation(BossModule module) : Components.CastHints(module, [(uint)AID.Mutation, (uint)AID.Mutation2], "Kill the embers before they mutate!", true);
sealed class RagingInferno(BossModule module) : Components.RaidwideCast(module, (uint)AID.RagingInferno);
sealed class TonguesOfFlame(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TonguesOfFlame, new AOEShapeRect(45.2f, 3f));
sealed class ArdentCaress(BossModule module) : Components.RaidwideCast(module, (uint)AID.ArdentCaress);
sealed class ThrownKiss(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ThrownKiss, 5f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        base.AddGlobalHints(actor, hints);
        if (CurrentBaits.Count == 0 && Module.PrimaryActor.CastInfo?.Action.ID == WatchedAction)
        {
            hints.Add("Stay clear of the tank");
        }
    }
}
sealed class Embers(BossModule module) : PyrosAdds(module, [(uint)OID.CrimsonEmber]);

sealed class PenthesileaStates : StateMachineBuilder
{
    public PenthesileaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DramaticFlare>()
            .ActivateOnEnter<BurningLover>()
            .ActivateOnEnter<CenterOfConvection>()
            .ActivateOnEnter<RainOfIre>()
            .ActivateOnEnter<RainOfIreAOE>()
            .ActivateOnEnter<FireFlies>()
            .ActivateOnEnter<Mutation>()
            .ActivateOnEnter<RagingInferno>()
            .ActivateOnEnter<TonguesOfFlame>()
            .ActivateOnEnter<ArdentCaress>()
            .ActivateOnEnter<ThrownKiss>()
            .ActivateOnEnter<Embers>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1404, SortOrder = 18)]
public sealed class Penthesilea(WorldState ws, Actor primary) : PyrosNM(ws, primary);
