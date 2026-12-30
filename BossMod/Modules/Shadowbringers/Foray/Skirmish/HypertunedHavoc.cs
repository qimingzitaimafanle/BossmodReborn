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
    public HypertunedHavocStates(HypertunedHavoc module) : base(module)
    {
        TrivialPhase()
            .WithNorthernPatrols()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<EnhancedMobility>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<DiffractiveLaser>()
            .ActivateOnEnter<AetherochemicalGrenado>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed && !module.BitsActive;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1739u)]
public sealed class HypertunedHavoc(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.MagitekBit, (uint)OID.MagitekBitGrenado];

    // The first pair of rays can land after Gabriel withdraws. A second pair
    // can still be casting until the bits leave combat and cancel together.
    internal bool BitsActive
    {
        get
        {
            foreach (var oid in adds)
                foreach (var bit in Enemies(oid))
                    if (bit.FateID == 1739 && bit.InCombat && !bit.IsDeadOrDestroyed)
                        return true;
            return false;
        }
    }

    protected override bool CheckPull() => WorldState.CurrentCFCID == 778 && PrimaryActor.FateID == 1739 && PrimaryActor.IsTargetable && !PrimaryActor.IsDeadOrDestroyed
        && PrimaryActor.InCombat && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;
    public override bool CheckReset() => !PrimaryActor.InCombat && !BitsActive
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, adds);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss when e.Actor.FateID == 1739 && e.Actor.InCombat && e.Actor.IsTargetable && !e.Actor.IsDeadOrDestroyed => 1,
                _ when e.Actor.InCombat => 0,
                _ => AIHints.Enemy.PriorityUndesirable
            };
        }
    }
}
