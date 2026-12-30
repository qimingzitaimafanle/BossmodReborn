namespace BossMod.Shadowbringers.Foray.Skirmish.MagitekScouts;

public enum OID : uint
{
    Boss = 0x33C5,
    Signifer = 0x3398,
    Medicus = 0x33C4,
    Hoplomachus = 0x33C3,
    AirSupport = 0x33C6
}

public enum AID : uint
{
    Alarm = 24993,
    Airstrike = 24990
}

sealed class Alarm(BossModule module) : SkirmishAOE(module, (uint)AID.Alarm, new AOEShapeCircle(4f))
{
    protected override bool Accept(Actor caster, ActorCastInfo spell) => base.Accept(caster, spell)
        && caster is { OID: (uint)OID.Boss, NameID: 9595 };
}
sealed class Airstrike(BossModule module) : SkirmishAOE(module, (uint)AID.Airstrike, new AOEShapeCircle(6f))
{
    protected override bool Accept(Actor caster, ActorCastInfo spell) => base.Accept(caster, spell) && caster.OID == (uint)OID.AirSupport;
}

sealed class PatrolShriek(BossModule module) : PatrolAOE(module, 0x3273, 24407, new AOEShapeCircle(7f), 7f);
sealed class PatrolDeathSpin(BossModule module) : PatrolAOE(module, 0x327A, 24413, new AOEShapeCircle(8f), 8f);

sealed class MagitekScoutsStates : BozjaSkirmishStates
{
    public MagitekScoutsStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<Alarm>()
            .ActivateOnEnter<Airstrike>()
            .ActivateOnEnter<PatrolShriek>()
            .ActivateOnEnter<PatrolDeathSpin>();
    }
}

public abstract class MagitekScoutsSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1721, new(396.6f, 698.5f), [(uint)OID.Boss, (uint)OID.Signifer, (uint)OID.Medicus, (uint)OID.Hoplomachus, (uint)OID.AirSupport])
{
    // Both Scouts and Signifers share their OIDs with allied actors that
    // can arrive first. Do not reserve the manager's only slot for an ally.
    public override bool ShouldLoad(WPos playerPos) => !PrimaryActor.IsAlly && PrimaryActor.FateID == 1721
        && (PrimaryActor.OID != (uint)OID.Boss || PrimaryActor.NameID == 9595);

    // An airstrike in flight can outlive the last engaged soldier.
    protected override bool CanAnchor(Actor actor) => actor.OID == (uint)OID.AirSupport
        ? actor is { IsAlly: false, FateID: 1721, IsDeadOrDestroyed: false,
            CastInfo: { Action.ID: (uint)AID.Airstrike, EventHappened: false } cast } && cast.LocXZ.InCircle(Center, 56f)
        : (actor.OID != (uint)OID.Boss || actor.NameID == 9595) && base.CanAnchor(actor);
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u)]
public sealed class MagitekScouts(WorldState ws, Actor primary) : MagitekScoutsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u,
    PrimaryActorOID = (uint)OID.Signifer, StatesType = typeof(MagitekScoutsStates))]
public sealed class Signifer(WorldState ws, Actor primary) : MagitekScoutsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u,
    PrimaryActorOID = (uint)OID.Medicus, StatesType = typeof(MagitekScoutsStates))]
public sealed class Medicus(WorldState ws, Actor primary) : MagitekScoutsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u,
    PrimaryActorOID = (uint)OID.Hoplomachus, StatesType = typeof(MagitekScoutsStates))]
public sealed class Hoplomachus(WorldState ws, Actor primary) : MagitekScoutsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1721u,
    PrimaryActorOID = (uint)OID.AirSupport, StatesType = typeof(MagitekScoutsStates))]
public sealed class AirSupport(WorldState ws, Actor primary) : MagitekScoutsSkirmish(ws, primary);
