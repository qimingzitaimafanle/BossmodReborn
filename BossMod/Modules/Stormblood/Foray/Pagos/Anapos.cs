namespace BossMod.Stormblood.Foray.Pagos.Anapos;

public enum OID : uint
{
    Boss = 0x239E, // R3.36
    AnaposElemental = 0x239F
}

public enum AID : uint
{
    HordeLullaby = 11590, // fixed range 30, sleep
    WaterIII = 11592, // player-targeted circle
    MassacreElegy = 11593, // location, slow
    AetherialSpark = 11594,
    Flood = 11595 // AnaposElemental->self, interruptible
}

sealed class HordeLullaby(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HordeLullaby, new AOEShapeCone(30f, 60f.Degrees()));
sealed class WaterIII(BossModule module) : TargetedCircle(module, (uint)AID.WaterIII, 8f, "Water III");
sealed class MassacreElegy(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MassacreElegy, 12f);
sealed class AetherialSpark(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AetherialSpark, new AOEShapeRect(15.36f, 2f));
sealed class Flood(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Flood, 8f);
sealed class InterruptFlood(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Flood, showNameInHint: true);

sealed class AnaposStates : PagosStates
{
    public AnaposStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<HordeLullaby>()
            .ActivateOnEnter<WaterIII>()
            .ActivateOnEnter<MassacreElegy>()
            .ActivateOnEnter<AetherialSpark>()
            .ActivateOnEnter<Flood>()
            .ActivateOnEnter<InterruptFlood>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1355, SortOrder = 5)]
public sealed class Anapos(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.AnaposElemental);
