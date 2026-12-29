namespace BossMod.Shadowbringers.Foray.Skirmish.DeltaGabriel;

public enum OID : uint
{
    Boss = 0x33B5,
    MagitekBit = 0x33ED,
    Sasquatch = 0x3291
}

public enum AID : uint
{
    MagitekCannon = 25100,
    DynamicSensoryJammer = 25102,
    EnhancedMobility = 25103,
    BitLaser = 25184,
    MagitekLaser = 24417,
    GrandSword = 24425
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 3f);
sealed class EnhancedMobility(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EnhancedMobility, new AOEShapeRect(15f, 4f));
sealed class BitLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BitLaser, new AOEShapeRect(75f, 2f));
sealed class MagitekLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekLaser, new AOEShapeRect(38f, 3f));
sealed class GrandSword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandSword, new AOEShapeCone(12f, 60f.Degrees()));
sealed class Jammer(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DynamicSensoryJammer, 20f);

// On approach, two Sasquatches can hit the same player with simultaneous
// instant single-target attacks. Do not treat these as avoidable ground AOEs.
sealed class Pursuit(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = 0;
        foreach (var enemy in Module.Enemies((uint)OID.Sasquatch))
            if (enemy.InCombat && !enemy.IsDeadOrDestroyed && enemy.TargetID == actor.InstanceID && ++count == 2)
            {
                hints.Add("Multiple sasquatches targeting you!");
                return;
            }
    }
}

sealed class DeltaGabrielStates : StateMachineBuilder
{
    public DeltaGabrielStates(DeltaGabriel module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<EnhancedMobility>()
            .ActivateOnEnter<BitLaser>()
            .ActivateOnEnter<MagitekLaser>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<Jammer>()
            .ActivateOnEnter<AnotherPilotEpisode.DynamicSensoryJammer>()
            .ActivateOnEnter<Pursuit>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed || module.PrimaryActor.IsDead && !module.BitsActive;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1730u)]
public sealed class DeltaGabriel(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    // Bits finish their own casts after Gabriel dies.
    internal bool BitsActive => IsAnyActorInCombat((uint)OID.MagitekBit);

    protected override bool CheckPull() => PrimaryActor.FateID == 1730 && !PrimaryActor.IsDeadOrDestroyed && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && Raid.Player()?.Position.InCircle(PrimaryActor.Position, 50f) == true;

    public override bool CheckReset() => (!PrimaryActor.IsDead && !PrimaryActor.InCombat)
        || Raid.Player()?.Position.InCircle(PrimaryActor.Position, 60f) != true;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.MagitekBit));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor)
                enemy.Priority = 1;
    }
}
