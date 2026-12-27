namespace BossMod.Stormblood.Foray.Pagos.AshDragon;

public enum OID : uint
{
    Boss = 0x2397, // R6.5
    UnquietDead = 0x2398
}

public enum AID : uint
{
    LithicBreath = 11576, // range 25+R, petrification
    TailDrive = 11578, // cast rotation points backwards already
    Rocksplitter = 11579 // UnquietDead->self
}

// No fan omen. Use a conservative half-angle for the gap between hits and unaffected players.
sealed class LithicBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LithicBreath, new AOEShapeCone(31.5f, 60f.Degrees()));
sealed class TailDrive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailDrive, new AOEShapeCone(36.5f, 45f.Degrees()));
sealed class Rocksplitter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rocksplitter, 10f);

sealed class AshDragonStates : PagosStates
{
    public AshDragonStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<LithicBreath>()
            .ActivateOnEnter<TailDrive>()
            .ActivateOnEnter<Rocksplitter>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1353, SortOrder = 4)]
public sealed class AshDragon(WorldState ws, Actor primary) : PagosNM(ws, primary);
