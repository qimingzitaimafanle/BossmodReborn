namespace BossMod.Shadowbringers.Foray.Skirmish.ForAbsentFriends;

public enum OID : uint
{
    Boss = 0x2FAA, // R0.500, Dyunbu the Blessed
    Beastmaster = 0x2FAB, // R0.500, 4th Legion beastmaster
    TamedBandersnatch = 0x2FAC // R2.500, tamed bandersnatch
}

public enum AID : uint
{
    FastBlade = 20155, // Beastmaster->player, no cast, single-target
    FieldMedicine = 21279, // Boss->ally, 3.0s cast, single-target
    TacticalStone = 21282, // Boss->player, no cast, single-target
    MarchingBreath = 21281, // Boss->self, 10.0s cast, range 10 circle, interruptible heal

    TacticalTornado = 21283, // Boss->location, 3.0s cast, range 6 circle
    TacticalAero = 21284, // Boss->self, 2.5s cast, range 40 width 8 rect
    TacticalWater = 21285, // Boss->location, 3.5s cast, range 8 circle
    CatchingClaws = 21197, // TamedBandersnatch->self, 3.0s cast, range 9 90-degree cone
    FireII = 21198 // TamedBandersnatch->location, 3.0s cast, range 5 circle
}

sealed class MarchingBreath(BossModule module) : Components.CastInterruptHint(module, (uint)AID.MarchingBreath, showNameInHint: true)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster is { OID: (uint)OID.Boss, FateID: 1625, IsAlly: false } && spell.Interruptible)
            base.OnCastStarted(caster, spell);
    }
}

sealed class TacticalTornado(BossModule module) : SkirmishAOE(module, (uint)AID.TacticalTornado, new AOEShapeCircle(6f));
sealed class TacticalAero(BossModule module) : SkirmishAOE(module, (uint)AID.TacticalAero, new AOEShapeRect(40f, 4f));
sealed class TacticalWater(BossModule module) : SkirmishAOE(module, (uint)AID.TacticalWater, new AOEShapeCircle(8f));
sealed class CatchingClaws(BossModule module) : SkirmishAOE(module, (uint)AID.CatchingClaws, new AOEShapeCone(9f, 45f.Degrees()));
sealed class FireII(BossModule module) : SkirmishAOE(module, (uint)AID.FireII, new AOEShapeCircle(5f));

sealed class ForAbsentFriendsStates : BozjaSkirmishStates
{
    public ForAbsentFriendsStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<MarchingBreath>()
            .ActivateOnEnter<TacticalTornado>()
            .ActivateOnEnter<TacticalAero>()
            .ActivateOnEnter<TacticalWater>()
            .ActivateOnEnter<CatchingClaws>()
            .ActivateOnEnter<FireII>();
    }
}

// Dyunbu can leave the fight over 25s before her remaining beasts stop attacking.
public abstract class ForAbsentFriendsSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1625, new(-234.1f, 260.1f), [(uint)OID.Boss, (uint)OID.TamedBandersnatch, (uint)OID.Beastmaster], (uint)OID.Boss);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1625u)]
public sealed class ForAbsentFriends(WorldState ws, Actor primary) : ForAbsentFriendsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1625u,
    PrimaryActorOID = (uint)OID.TamedBandersnatch, StatesType = typeof(ForAbsentFriendsStates))]
public sealed class TamedBandersnatch(WorldState ws, Actor primary) : ForAbsentFriendsSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1625u,
    PrimaryActorOID = (uint)OID.Beastmaster, StatesType = typeof(ForAbsentFriendsStates))]
public sealed class Beastmaster(WorldState ws, Actor primary) : ForAbsentFriendsSkirmish(ws, primary);
