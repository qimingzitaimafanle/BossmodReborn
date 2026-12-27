namespace BossMod.Stormblood.Foray.Pagos.Hakutaku;

public enum OID : uint
{
    Boss = 0x23B3, // R3.6
    FireDevil = 0x23B4,
    FireWhirlHelper = 0x23B5,
    LivePyreHelper = 0x23B7
}

public enum AID : uint
{
    InfernalFlames = 11660,
    RedHot = 11661, // FireDevil->self, repeating damage
    Firestorm = 11662, // FireDevil->self, final explosion
    FireWhirlVisual = 11663,
    FireWhirl = 11664, // FireWhirlHelper->location
    LiveCandle = 11665, // marks prey
    LivePyreVisual = 11667,
    LivePyre = 11668, // LivePyreHelper->player, stack marker
    DeathRay = 11669,
    Torch = 11670,
    HexEye = 11671 // gaze, paralysis
}

public enum SID : uint
{
    Prey = 562
}

sealed class InfernalFlamesTorch(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.InfernalFlames, (uint)AID.Torch], 25f);
sealed class RedHot(BossModule module) : Components.Voidzone(module, 5f, static m => AliveActors(m, (uint)OID.FireDevil));
sealed class Firestorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Firestorm, 6f);
sealed class FireWhirl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireWhirl, 8f);

sealed class LiveCandle(BossModule module) : Components.CastHint(module, (uint)AID.LiveCandle, "Prey")
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if ((Active && Casters[0].CastInfo?.TargetID == actor.InstanceID)
            || actor.FindStatus((uint)SID.Prey, Module.PrimaryActor.InstanceID)?.ExpireAt > WorldState.CurrentTime)
        {
            hints.Add("Live Candle on you!");
        }
    }
}

sealed class LivePyre(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.LivePyre, 6f);
sealed class DeathRay(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DeathRay);
sealed class HexEye : Components.CastGaze
{
    public HexEye(BossModule module) : base(module, (uint)AID.HexEye, range: 40f)
    {
        DrawEyeRange = false;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Eyes.Count != 0 && pc.Position.InCircle(Eyes[0].Position, Eyes[0].Range))
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class HakutakuStates : PagosStates
{
    public HakutakuStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<InfernalFlamesTorch>()
            .ActivateOnEnter<RedHot>()
            .ActivateOnEnter<Firestorm>()
            .ActivateOnEnter<FireWhirl>()
            .ActivateOnEnter<LiveCandle>()
            .ActivateOnEnter<LivePyre>()
            .ActivateOnEnter<DeathRay>()
            .ActivateOnEnter<HexEye>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1366, SortOrder = 6)]
public sealed class Hakutaku(WorldState ws, Actor primary) : PagosNM(ws, primary);
