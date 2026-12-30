namespace BossMod.Shadowbringers.Foray.Skirmish.DaguzaReturns;

public enum OID : uint
{
    Boss = 0x3339,
    Daguza = 0x3338,
    RedChocobo = 0x33DD,
    ZadnorGolem = 0x32AA
}

public enum AID : uint
{
    ChocoMeteorStorm = 24763,
    Lunge = 24765,
    ChocoKick = 24767,
    ChocoComet = 24768,
    ChocoMeteor = 24769,
    ChocoCometBoss = 24770,
    GolemGroundBlast = 24444, // Golem->location, 3.0s cast, range 6 circle
    GolemSmash = 24565 // Golem->self, 3.0s cast, range 7 circle
}

sealed class GolemGroundBlast(BossModule module) : PatrolAOE(module, (uint)OID.ZadnorGolem, (uint)AID.GolemGroundBlast, new AOEShapeCircle(6f), 6f);
sealed class GolemSmash(BossModule module) : PatrolAOE(module, (uint)OID.ZadnorGolem, (uint)AID.GolemSmash, new AOEShapeCircle(7f), 7f);
sealed class Lunge(BossModule module) : SkirmishAOE(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class ChocoComet(BossModule module) : SkirmishAOE(module, (uint)AID.ChocoComet, new AOEShapeCircle(5f));
sealed class ChocoCometBoss(BossModule module) : SkirmishAOE(module, (uint)AID.ChocoCometBoss, new AOEShapeCircle(5f));
sealed class ChocoKick(BossModule module) : Components.SingleTargetCast(module, (uint)AID.ChocoKick, "Choco Kick");
sealed class ChocoMeteorStorm(BossModule module) : Components.CastHint(module, (uint)AID.ChocoMeteorStorm, "Prepare for successive proximity meteors!");

// Damage falls off with distance. 22y is a conservative avoidance distance,
// not the outer damage radius. Each cast has its own fixed ground target.
sealed class ChocoMeteor(BossModule module) : SkirmishAOE(module, (uint)AID.ChocoMeteor, new AOEShapeCircle(22f))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var meteor in Casters)
            hints.AddPredictedDamage(Raid.WithSlot().MaskInRadius(meteor.Origin, 60f), meteor.Activation);
    }
}

sealed class DaguzaReturnsStates : BozjaSkirmishStates
{
    public DaguzaReturnsStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<GolemGroundBlast>()
            .ActivateOnEnter<GolemSmash>()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<ChocoComet>()
            .ActivateOnEnter<ChocoCometBoss>()
            .ActivateOnEnter<ChocoMeteorStorm>()
            .ActivateOnEnter<ChocoMeteor>()
            .ActivateOnEnter<ChocoKick>()
            .ActivateOnEnter<AirRaidLarge>()
            .ActivateOnEnter<AirRaidSmall>()
            .ActivateOnEnter<AirRaidMedium>();
    }
}

public abstract class DaguzaSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1735, new(-56.2f, -245.4f), [(uint)OID.Boss, (uint)OID.Daguza, (uint)OID.RedChocobo])
{
    public override bool CheckReset()
    {
        if (!base.CheckReset())
            return false;

        // The final two golem casts in the replay resolve 0.76s and 2.03s
        // after the last engaged chocobo dies. Never hold back a live handoff.
        if (!PrimaryActor.IsDeadOrDestroyed || WorldState.CurrentCFCID != 778 || WorldState.Client.ActiveFate.ID != 1735
            || Raid.Player() is not { IsDeadOrDestroyed: false } player || !player.Position.InCircle(Center, 60f)
            || HasAnchor(OID.Boss) || HasAnchor(OID.Daguza) || HasAnchor(OID.RedChocobo))
            return true;
        return FindComponent<GolemGroundBlast>() is not { Casters.Count: > 0 }
            && FindComponent<GolemSmash>() is not { Casters.Count: > 0 };
    }

    private bool HasAnchor(OID oid)
    {
        foreach (var actor in Enemies((uint)oid))
            if (CanAnchor(actor))
                return true;
        return false;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1735u)]
public sealed class DaguzaReturns(WorldState ws, Actor primary) : DaguzaSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1735u,
    PrimaryActorOID = (uint)OID.Daguza, StatesType = typeof(DaguzaReturnsStates))]
public sealed class Daguza(WorldState ws, Actor primary) : DaguzaSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1735u,
    PrimaryActorOID = (uint)OID.RedChocobo, StatesType = typeof(DaguzaReturnsStates))]
public sealed class RedChocobo(WorldState ws, Actor primary) : DaguzaSkirmish(ws, primary);
