namespace BossMod.Shadowbringers.Foray.Skirmish.HypertunedHavoc;

public enum OID : uint
{
    Boss = 0x331E, // R4.000, Delta Gabriel Kai
    MagitekBit = 0x331F, // R0.660, magitek bit
    MagitekBitGrenado = 0x3368 // R0.660, magitek bit
}

public enum AID : uint
{
    AutoAttack = 25095, // Boss->player, no cast, single-target

    MagitekCannon = 24792, // Boss->location, 3.0s cast, range 3 circle
    EnhancedMobility = 24793, // Boss->target, 5.0s cast, width 6 charge (ct=8, er=10, x=6)
    MagitekRay = 24794, // MagitekBit->self, 3.0s cast, range 75 width 4 rect
    DiffractiveLaser = 24795, // MagitekBit->self, 3.0s cast, range 20 60-degree cone
    AetherochemicalGrenado = 24796 // MagitekBitGrenado->location, 3.0s cast, range 8 circle
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 3f);
sealed class EnhancedMobility(BossModule module) : Components.ChargeAOEs(module, (uint)AID.EnhancedMobility, 3f);
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, new AOEShapeRect(75f, 2f));
sealed class DiffractiveLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiffractiveLaser, new AOEShapeCone(20f, 30f.Degrees()));
sealed class AetherochemicalGrenado(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AetherochemicalGrenado, 8f);

sealed class HypertunedHavocStates : StateMachineBuilder
{
    public HypertunedHavocStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<EnhancedMobility>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<AetherochemicalGrenado>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1739u)]
public sealed class HypertunedHavoc(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.MagitekBit, (uint)OID.MagitekBitGrenado];

    // Check against live PrimaryActor position because OpenWorldFate's Arena.Center stays at spawn position until after CheckPull succeeds.
    protected override bool CheckPull() => PrimaryActor.IsTargetable && PrimaryActor.InCombat && (Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) ?? false);
    public override bool CheckReset() => !PrimaryActor.InCombat || !(Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) ?? false);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}
