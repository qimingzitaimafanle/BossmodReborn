namespace BossMod.Stormblood.Foray.Pyros.GrandDukeBatym;

public enum OID : uint
{
    Boss = 0x248B, // R2.5
    DemonsElemental = 0x2564 // R1.6
}

public enum AID : uint
{
    VoidCall = 13317, // Boss->location, 2.5s, summons elementals
    DemonicFlame = 13352, // Boss->self, 4.0s
    DarkOrb = 13353, // 4.0s, sheet only
    HundredfoldGale = 13354, // Boss->player, 8.0s
    DarkDome = 13355, // Boss->location, 3.0s
    Condemnation = 13356, // Boss->self, 2.5s
    DarkII = 13357 // DemonsElemental->self, 5.0s
}

sealed class VoidCall(BossModule module) : Components.CastHint(module, (uint)AID.VoidCall, "Watch the elementals' cones");
sealed class DemonicFlame(BossModule module) : Components.RaidwideCast(module, (uint)AID.DemonicFlame);
sealed class DarkOrb(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DarkOrb);
sealed class HundredfoldGale(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.HundredfoldGale, 6f);
sealed class DarkDome(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkDome, 6f);
sealed class Condemnation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Condemnation, new AOEShapeCone(8.5f, 45f.Degrees()));
sealed class DarkII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkII, new AOEShapeCone(51.6f, 30f.Degrees()));

sealed class GrandDukeBatymStates : StateMachineBuilder
{
    public GrandDukeBatymStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<VoidCall>()
            .ActivateOnEnter<DemonicFlame>()
            .ActivateOnEnter<DarkOrb>()
            .ActivateOnEnter<HundredfoldGale>()
            .ActivateOnEnter<DarkDome>()
            .ActivateOnEnter<Condemnation>()
            .ActivateOnEnter<DarkII>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1393, SortOrder = 6)]
public sealed class GrandDukeBatym(WorldState ws, Actor primary) : PyrosNM(ws, primary);
