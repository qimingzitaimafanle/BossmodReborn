namespace BossMod.Stormblood.Foray.Pagos.Horus;

public enum OID : uint
{
    Boss = 0x23B0 // R4.32
}

public enum AID : uint
{
    Superflare = 11652, // visual only
    LiquidHell = 11657 // location, 3s cast
}

sealed class Superflare(BossModule module) : Components.CastHint(module, (uint)AID.Superflare, "Superflare", true);
sealed class LiquidHell(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LiquidHell, 6f);

sealed class HorusStates : PagosStates
{
    public HorusStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Superflare>()
            .ActivateOnEnter<LiquidHell>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1359, SortOrder = 14)]
public sealed class Horus(WorldState ws, Actor primary) : PagosNM(ws, primary);
