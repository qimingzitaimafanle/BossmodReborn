namespace BossMod.Shadowbringers.Foray.Skirmish.DeltaGabriel;

public enum OID : uint
{
    Boss = 0x33B5,
    MagitekBit = 0x33ED,
    BitHelldiver = 0x33E0,
    Sasquatch = 0x3291
}

public enum AID : uint
{
    MagitekCannon = 25100,
    DynamicSensoryJammer = 25102,
    EnhancedMobility = 25103,
    HelldiverCharge = 25105,
    BitLaser = 25184,
    MagitekLaser = 24417,
    GrandSword = 24425,
    RockThrow = 24560
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 3f);
sealed class EnhancedMobility(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EnhancedMobility, new AOEShapeRect(15f, 4f));
sealed class HelldiverCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HelldiverCharge, new AOEShapeRect(15f, 3f));
sealed class BitLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BitLaser, new AOEShapeRect(75f, 2f));
sealed class MagitekLaser(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekLaser, new AOEShapeRect(38f, 3f));
sealed class GrandSword(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandSword, new AOEShapeCone(12f, 60f.Degrees()));
sealed class Jammer(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DynamicSensoryJammer, 20f);
sealed class RockThrow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RockThrow, 5f);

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
            .ActivateOnEnter<HelldiverCharge>()
            .ActivateOnEnter<BitLaser>()
            .ActivateOnEnter<MagitekLaser>()
            .ActivateOnEnter<GrandSword>()
            .ActivateOnEnter<Jammer>()
            .ActivateOnEnter<AnotherPilotEpisode.DynamicSensoryJammer>()
            .ActivateOnEnter<Pursuit>()
            .ActivateOnEnter<RockThrow>()
            .ActivateOnEnter<Thuban.MagitekNapalm>()
            .Raw.Update = () => module.PrimaryActor.IsDestroyed || module.PrimaryActor.IsDead && !module.BitsActive;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1730u)]
public sealed class DeltaGabriel(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    // Bits finish their own casts after Gabriel dies.
    private static readonly uint[] _bits = [(uint)OID.MagitekBit, (uint)OID.BitHelldiver];

    internal bool BitsActive
    {
        get
        {
            foreach (var oid in _bits)
                foreach (var bit in Enemies(oid))
                    if (bit.FateID == 1730 && bit.InCombat && !bit.IsDeadOrDestroyed)
                        return true;
            return false;
        }
    }

    // Enhanced Mobility can take Gabriel over 60y from a player still inside the FATE.
    // Before the client enters the FATE, use the boss to detect an approaching player.
    private bool InRange(float radius)
    {
        var fate = WorldState.Client.ActiveFate;
        var center = fate.ID == 1730 ? new WPos(fate.Center) : PrimaryActor.Position;
        return Raid.Player()?.Position.InCircle(center, radius) == true;
    }

    protected override bool CheckPull() => PrimaryActor.FateID == 1730 && !PrimaryActor.IsDeadOrDestroyed && PrimaryActor.IsTargetable && PrimaryActor.InCombat
        && InRange(50f);

    public override bool CheckReset() => !PrimaryActor.IsDead && !PrimaryActor.InCombat || !InRange(60f);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _bits);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        foreach (var enemy in hints.PotentialTargets)
            if (enemy.Actor == PrimaryActor)
                enemy.Priority = 1;
    }
}
