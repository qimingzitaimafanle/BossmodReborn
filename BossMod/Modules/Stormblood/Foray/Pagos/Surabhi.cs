namespace BossMod.Stormblood.Foray.Pagos.Surabhi;

public enum OID : uint
{
    Boss = 0x236A, // R4.8
    Icefall = 0x236B, // R0.9
    Helper = 0x236C
}

public enum AID : uint
{
    HypothermalCombustion = 11569, // Icefall->self, range 6+R
    CrumblingCrustVisual = 11570,
    CrumblingCrust = 11571, // Helper->location, five separate casts
    Heave = 11572,
    Earthquake = 11573 // range 50+R, knockback 10
}

sealed class HypothermalCombustion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HypothermalCombustion, HypothermalCombustion.Radius)
{
    public const float Radius = 6.9f;
}

sealed class CrumblingCrust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrumblingCrust, 3f);
sealed class Heave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heave, new AOEShapeCone(13.8f, 60f.Degrees()));
sealed class Earthquake(BossModule module) : PagosRaidwide(module, 54.8f, [(uint)AID.Earthquake], "Raidwide + knockback");

// Icefalls in this wave explode about 2.8s after the knockback. Use only their
// actual casts, since the positions and number of surviving icefalls can vary.
sealed class EarthquakeKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Earthquake, 10f, shape: new AOEShapeCircle(54.8f))
{
    private readonly HypothermalCombustion _icefalls = module.FindComponent<HypothermalCombustion>()!;

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        foreach (ref readonly var ice in _icefalls.ActiveCasters)
        {
            if (Casters.Count != 0 && ice.Activation >= Casters[0].Activation && ice.Check(pos))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var icefalls = _icefalls.ActiveCasters;
        if (Casters.Count == 0 || icefalls.IsEmpty || IsImmune(slot, Casters[0].Activation))
        {
            return;
        }
        var kb = Casters[0];
        var origins = new WPos[icefalls.Length];
        var count = 0;
        foreach (ref readonly var ice in icefalls)
        {
            if (ice.Activation >= kb.Activation)
            {
                origins[count++] = ice.Origin;
            }
        }
        if (count > 0)
        {
            var fate = WorldState.Client.ActiveFate;
            hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOriginPlusAOECircles(new(fate.Center.XZ()), kb.Origin, kb.Distance, fate.Radius, origins, HypothermalCombustion.Radius, count), kb.Activation);
        }
    }
}

sealed class SurabhiStates : PagosStates
{
    public SurabhiStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<HypothermalCombustion>()
            .ActivateOnEnter<CrumblingCrust>()
            .ActivateOnEnter<Heave>()
            .ActivateOnEnter<Earthquake>()
            .ActivateOnEnter<EarthquakeKnockback>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1352, SortOrder = 9)]
public sealed class Surabhi(WorldState ws, Actor primary) : PagosNM(ws, primary);
