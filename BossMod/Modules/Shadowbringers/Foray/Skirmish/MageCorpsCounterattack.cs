namespace BossMod.Shadowbringers.Foray.Skirmish.MageCorpsCounterattack;

public enum OID : uint
{
    Boss = 0x3334,
    Aquilifer = 0x3336,
    StoneFamiliar = 0x33E3
}

public enum AID : uint
{
    DoubleSmash = 24764,
    Rockfall = 21169,
    DeepEarth = 21171,
    Mark = 21173
}

sealed class DoubleSmash(BossModule module) : SkirmishAOE(module, (uint)AID.DoubleSmash, new AOEShapeCone(7f, 60f.Degrees()));
sealed class Rockfall(BossModule module) : SkirmishAOE(module, (uint)AID.Rockfall, new AOEShapeCircle(10f));
sealed class DeepEarth(BossModule module) : SkirmishAOE(module, (uint)AID.DeepEarth, new AOEShapeCircle(6f));

// The familiar marks one player, then snapshots successive ground targets.
// Never move a locked hit to the player's new position.
sealed class BaitEarth(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus(2645) is { } prey && WorldState.Actors.Find(prey.SourceID) is
            { OID: (uint)OID.Boss, FateID: 1738, IsDeadOrDestroyed: false })
        {
            hints.Add("Bait the ground attacks away from others!");
            return;
        }
        foreach (var familiar in Module.Enemies((uint)OID.Boss))
            if (familiar is { FateID: 1738, IsDeadOrDestroyed: false, CastInfo: { Action.ID: (uint)AID.Mark, EventHappened: false } cast }
                && cast.TargetID == actor.InstanceID)
            {
                hints.Add("Ground attacks on you soon!");
                return;
            }
    }
}

sealed class MageCorpsCounterattackStates : BozjaSkirmishStates
{
    public MageCorpsCounterattackStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<DoubleSmash>()
            .ActivateOnEnter<Rockfall>()
            .ActivateOnEnter<DeepEarth>()
            .ActivateOnEnter<BaitEarth>();
    }
}

public abstract class MageCorpsCounterattackSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 778, 1738, new(-56.2f, -245.4f), [(uint)OID.Boss, (uint)OID.Aquilifer, (uint)OID.StoneFamiliar]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1738u)]
public sealed class MageCorpsCounterattack(WorldState ws, Actor primary) : MageCorpsCounterattackSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1738u,
    PrimaryActorOID = (uint)OID.Aquilifer, StatesType = typeof(MageCorpsCounterattackStates))]
public sealed class Aquilifer(WorldState ws, Actor primary) : MageCorpsCounterattackSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 778u, NameID = 1738u,
    PrimaryActorOID = (uint)OID.StoneFamiliar, StatesType = typeof(MageCorpsCounterattackStates))]
public sealed class StoneFamiliar(WorldState ws, Actor primary) : MageCorpsCounterattackSkirmish(ws, primary);
