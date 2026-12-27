namespace BossMod.Stormblood.Foray.Pagos.Hadhayosh;

public enum OID : uint
{
    Boss = 0x23BB // R11.6
}

public enum AID : uint
{
    WildBolt = 11690, // visual only
    EclipticMeteor = 11692 // 9s cast, range 50. Interrupted before resolution, no confirmed safe area.
}

sealed class WildBolt(BossModule module) : Components.CastHint(module, (uint)AID.WildBolt, "Wild Bolt", true);
sealed class EclipticMeteor(BossModule module) : PagosRaidwide(module, 50f, [(uint)AID.EclipticMeteor], "Ecliptic Meteor");

sealed class HadhayoshStates : PagosStates
{
    public HadhayoshStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<WildBolt>()
            .ActivateOnEnter<EclipticMeteor>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1362, SortOrder = 13)]
public sealed class Hadhayosh(WorldState ws, Actor primary) : PagosNM(ws, primary);
