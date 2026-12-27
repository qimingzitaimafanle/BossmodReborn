namespace BossMod.Stormblood.Foray.Pyros.Glaukopis;

public enum OID : uint
{
    Boss = 0x2485, // R3.2
    Daughter = 0x256B, // R1.6
    FabricatedSingha = 0x2504, // R1.7, non-FATE
    ValSkatene = 0x2505 // R1.6, non-FATE
}

public enum AID : uint
{
    BreakIII = 13412, // Boss->self, 4.0s, petrification
    WilderFire = 13413, // Boss->self, 4.0s
    BreakIIIEdict = 13414, // Boss->daughters, 3.0s
    Tornado = 13415, // Boss->location, 4.0s
    Rush = 13416, // Boss->self, 2.5s, 3+R
    LittleBreakIII = 13417, // Daughter->self, 3.0s, no omen
    LittleRush = 13418, // Daughter->player, no cast, single-target
    LittleTornado = 13419, // Daughter->location, 3.0s
    RushEdict = 13436, // Boss->daughters, 3.0s
    TornadoEdict = 13437, // Boss->daughters, 3.0s
    BrokenEarth = 13995, // FabricatedSingha->location, 3.0s
    SkateneTornado = 13999, // ValSkatene->location, 3.0s
    Chirp = 14000 // ValSkatene->self, 3.5s, 8+R, sleep
}

// Edicts apply orders (1684-1686) to daughters. Icon 54 and 13457 identify only
// the executing daughter. Little Rush can resolve during the next order.
sealed class BreakIIIEdict(BossModule module) : Components.CastHint(module, (uint)AID.BreakIIIEdict, "Daughters will petrify nearby players");
sealed class RushEdict(BossModule module) : Components.CastHint(module, (uint)AID.RushEdict, "Daughters will rush players");
sealed class TornadoEdict(BossModule module) : Components.CastHint(module, (uint)AID.TornadoEdict, "Daughters will cast Tornado");
sealed class BreakIII(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BreakIII, (uint)AID.LittleBreakIII], 5f);
sealed class Tornado(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Tornado, (uint)AID.LittleTornado], 6f);
sealed class Rush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rush, new AOEShapeRect(6.2f, 2.5f));
sealed class WilderFire(BossModule module) : Components.RaidwideCast(module, (uint)AID.WilderFire);
sealed class Daughters(BossModule module) : PyrosAdds(module, [(uint)OID.Daughter]);
sealed class BrokenEarth(BossModule module) : TriggerAOE(module, (uint)OID.FabricatedSingha, (uint)AID.BrokenEarth, new AOEShapeCircle(6f));
sealed class SkateneTornado(BossModule module) : TriggerAOE(module, (uint)OID.ValSkatene, (uint)AID.SkateneTornado, new AOEShapeCircle(6f));
sealed class Chirp(BossModule module) : TriggerAOE(module, (uint)OID.ValSkatene, (uint)AID.Chirp, new AOEShapeCircle(9.6f));
sealed class Skatenes(BossModule module) : AvoidPulls(module, (uint)OID.ValSkatene, "Val skatenes");

sealed class GlaukopisStates : StateMachineBuilder
{
    public GlaukopisStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BreakIIIEdict>()
            .ActivateOnEnter<RushEdict>()
            .ActivateOnEnter<TornadoEdict>()
            .ActivateOnEnter<BreakIII>()
            .ActivateOnEnter<Tornado>()
            .ActivateOnEnter<Rush>()
            .ActivateOnEnter<WilderFire>()
            .ActivateOnEnter<Daughters>()
            .ActivateOnEnter<BrokenEarth>()
            .ActivateOnEnter<SkateneTornado>()
            .ActivateOnEnter<Chirp>()
            .ActivateOnEnter<Skatenes>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1401, SortOrder = 15)]
public sealed class Glaukopis(WorldState ws, Actor primary) : PyrosNM(ws, primary);
