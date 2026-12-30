namespace BossMod.Shadowbringers.Foray.Skirmish.MoreMachineNowThanMan;

public enum OID : uint
{
    Boss = 0x2F73, // R5.400, Gamma R-1
    ArmoredWeaponEscort = 0x2F72 // R5.400, armored weapon escort
}

public enum AID : uint
{
    AutoAttack = 21250, // Boss/ArmoredWeaponEscort->player, no cast, single-target
    MagitekCannon = 21337, // Boss->player, no cast, single-target

    DiffractiveLaserEscort = 21251, // ArmoredWeaponEscort->location, 3.0s cast, range 5 circle
    DiffractiveLaserBoss = 21336 // Boss->location, 2.5s cast, range 5 circle
}

sealed class DiffractiveLaserEscort(BossModule module) : SkirmishAOE(module, (uint)AID.DiffractiveLaserEscort, new AOEShapeCircle(5f));
sealed class DiffractiveLaserBoss(BossModule module) : SkirmishAOE(module, (uint)AID.DiffractiveLaserBoss, new AOEShapeCircle(5f));

sealed class MoreMachineNowThanManStates : BozjaSkirmishStates
{
    public MoreMachineNowThanManStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<DiffractiveLaserEscort>()
            .ActivateOnEnter<DiffractiveLaserBoss>();
    }
}

public abstract class MoreMachineNowThanManSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1601, new(443.6f, 814.9f), [(uint)OID.Boss, (uint)OID.ArmoredWeaponEscort], (uint)OID.Boss);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1601u)]
public sealed class MoreMachineNowThanMan(WorldState ws, Actor primary) : MoreMachineNowThanManSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1601u,
    PrimaryActorOID = (uint)OID.ArmoredWeaponEscort, StatesType = typeof(MoreMachineNowThanManStates))]
public sealed class ArmoredWeaponEscort(WorldState ws, Actor primary) : MoreMachineNowThanManSkirmish(ws, primary);
