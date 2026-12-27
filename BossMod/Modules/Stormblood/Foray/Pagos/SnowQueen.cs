namespace BossMod.Stormblood.Foray.Pagos.SnowQueen;

public enum OID : uint
{
    Boss = 0x2367, // R3.0
    ServileSnowflake = 0x2368,
    SnowBee = 0x2369 // R0.48
}

public enum AID : uint
{
    Flurry = 11563, // Boss->player, spread marker
    FlurrySnowflake = 11564, // ServileSnowflake->location
    SnowSquall = 11565,
    HypothermalCombustion = 11566 // SnowBee->self, range 8+R
}

sealed class Flurry(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Flurry, 6f);
sealed class FlurrySnowflake(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlurrySnowflake, 6f);
sealed class SnowSquall(BossModule module) : PagosRaidwide(module, 40f, [(uint)AID.SnowSquall]);
sealed class HypothermalCombustion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HypothermalCombustion, 8.48f);

sealed class SnowQueenStates : PagosStates
{
    public SnowQueenStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<Flurry>()
            .ActivateOnEnter<FlurrySnowflake>()
            .ActivateOnEnter<SnowSquall>()
            .ActivateOnEnter<HypothermalCombustion>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1351, SortOrder = 1)]
public sealed class SnowQueen(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.ServileSnowflake);
