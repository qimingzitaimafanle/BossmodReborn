namespace BossMod.Stormblood.Foray.Pyros.Dux;

public enum OID : uint
{
    Boss = 0x2490, // R6
    Helper = 0x256C,
    Thundercloud = 0x256D,
    Thunderball = 0x256E,
    MatangaCastaway = 0x2500 // R2.47, non-FATE
}

public enum AID : uint
{
    SpindlyFinger = 13429, // Thundercloud->self, 3.0s, repeated at the same spot
    Howl = 13430, // Boss->self, 3.0s, 12+R, knockback 10
    Spark = 13431, // Boss->self, 2.5s, gl_sircle_3014bf despite cast type 5
    PlasmaDrop = 13432, // Helper->location, 5.0s, 30y falloff
    Shock = 13433, // Thunderball->self, 3.0s
    LightningBolt = 13434, // Helper->location, 3.0s
    Rake = 13435, // Boss->player, 3.5s, 6+R, untelegraphed cleave
    BarbarousScream = 13983 // MatangaCastaway->self, 3.0s
}

sealed class SpindlyFinger(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpindlyFinger, 8f);
sealed class Spark(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Spark, new AOEShapeDonut(14f, 30f));
// Avoid the core of the two proximity markers. Damage still reaches players out to 30y.
sealed class PlasmaDrop(BossModule module) : Components.ProximityAOEs(module, (uint)AID.PlasmaDrop, 15f);
sealed class Shock(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shock, new AOEShapeRect(61f, 2.5f));
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 6f);
// Both observed cleaves stayed on the cast vector. Hits at 53 degrees, misses at 81 degrees.
sealed class Rake(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Rake, new AOEShapeCone(12f, 60f.Degrees()));

sealed class Howl(BossModule module) : KnockbackIntoCircles(module, (uint)AID.Howl, 10f, 18f, 8f)
{
    // The clouds spawn before Howl, but their first cast can start just before the knockback resolves.
    protected override void CollectHazards(List<WPos> centers)
    {
        foreach (var cloud in Module.Enemies((uint)OID.Thundercloud))
        {
            if (!cloud.IsDeadOrDestroyed)
            {
                centers.Add(cloud.Position);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Casters.Count != 0)
        {
            hints.Add("Knockback - return to the boss for Spark");
        }
    }
}

sealed class BarbarousScream(BossModule module) : TriggerAOE(module, (uint)OID.MatangaCastaway, (uint)AID.BarbarousScream, new AOEShapeCircle(7f));
sealed class Castaways(BossModule module) : AvoidPulls(module, (uint)OID.MatangaCastaway, "Matanga castaways");

sealed class DuxStates : PyrosAddStates
{
    public DuxStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SpindlyFinger>()
            .ActivateOnEnter<Spark>()
            .ActivateOnEnter<PlasmaDrop>()
            .ActivateOnEnter<Shock>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<Rake>()
            .ActivateOnEnter<Howl>()
            .ActivateOnEnter<BarbarousScream>()
            .ActivateOnEnter<Castaways>();

        LingeringCasts(3f)
            .ActivateOnEnter<BarbarousScream>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 598, NameID = 1399, SortOrder = 12)]
public sealed class Dux(WorldState ws, Actor primary) : PyrosNM(ws, primary);
