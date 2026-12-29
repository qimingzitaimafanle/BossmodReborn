namespace BossMod.Shadowbringers.Foray.Skirmish.AnotherPilotEpisode;

public enum OID : uint
{
    Boss = 0x33B3, // R4.000, Gabriel Plus
    HelldiverBit = 0x33B4 // R3.080, helldiver bit
}

public enum AID : uint
{
    AutoAttackBoss = 24988, // Boss->player, no cast, single-target
    AutoAttackBit = 24989, // HelldiverBit->player, no cast, single-target

    MagitekCannon = 24947, // Boss->location, 4.0s cast, range 3 circle
    EnhancedMobility = 24948, // Boss->self, 5.0s cast, range 18 width 8 rect
    DynamicSensoryJammer = 24949, // Boss->self, 3.0s cast, range 20 circle, applies Extreme Caution
    LinearDive = 24951 // HelldiverBit->self, 5.0s cast, range 15 width 6 rect
}

public enum SID : uint
{
    ExtremeCaution = 1269 // Boss->player, extra=0x0
}

sealed class MagitekCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekCannon, 3f);
sealed class EnhancedMobility(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EnhancedMobility, new AOEShapeRect(18f, 4f));
sealed class LinearDive(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LinearDive, new AOEShapeRect(15f, 3f));

sealed class JammerRadius(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DynamicSensoryJammer, 20f);

sealed class DynamicSensoryJammer(BossModule module) : Components.StayMove(module, 3f)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ExtremeCaution && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Stay, status.ExpireAt);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ExtremeCaution && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}

sealed class AnotherPilotEpisodeStates : StateMachineBuilder
{
    public AnotherPilotEpisodeStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MagitekCannon>()
            .ActivateOnEnter<EnhancedMobility>()
            .ActivateOnEnter<LinearDive>()
            .ActivateOnEnter<JammerRadius>()
            .ActivateOnEnter<DynamicSensoryJammer>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1722u)]
public sealed class AnotherPilotEpisode(WorldState ws, Actor primary) : OpenWorldFate(ws, primary)
{
    private static readonly uint[] adds = [(uint)OID.HelldiverBit];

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
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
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
