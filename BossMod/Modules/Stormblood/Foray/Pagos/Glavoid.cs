namespace BossMod.Stormblood.Foray.Pagos.Glavoid;

public enum OID : uint
{
    Boss = 0x239A, // R6.6
    Iceworm = 0x239B,
    IcewormHelper = 0x239C
}

public enum AID : uint
{
    Earthquake = 11582, // range 10+R
    SandBreath = 11584, // range 6+R
    SandPillar = 11588 // IcewormHelper->location
}

sealed class Earthquake(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Earthquake, 16.6f);
sealed class SandBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SandBreath, new AOEShapeCone(12.6f, 60f.Degrees()));
sealed class SandPillar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SandPillar, 6f);

sealed class GlavoidStates : PagosStates
{
    public GlavoidStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Earthquake>()
            .ActivateOnEnter<SandBreath>()
            .ActivateOnEnter<SandPillar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1354, SortOrder = 3)]
public sealed class Glavoid(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Iceworm);
