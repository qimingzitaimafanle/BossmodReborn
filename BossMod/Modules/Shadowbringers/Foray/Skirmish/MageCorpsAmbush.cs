namespace BossMod.Shadowbringers.Foray.Skirmish.MageCorpsAmbush;

public enum OID : uint
{
    Boss = 0x2E98,
    Signifer = 0x2E99,
    SigniferSecond = 0x2E9A,
    SigniferThird = 0x2E9B,
    Medicus = 0x2E9C,
    MedicusSecond = 0x2E9D,
    Hoplomachus = 0x2E9E,
    HoplomachusSecond = 0x2E9F,
    FireFamiliar = 0x2F70,
    Sartauvoir = 0x2EA0,
    Helper = 0x2EA1
}

public enum AID : uint
{
    TridirectionalFlame = 20927,
    Pyroscatter = 20930,
    Pyroburst = 20931,
    Firewheel = 21328
}

// Sartauvoir's visual casts have separate helpers for each ground target and lane.
sealed class TridirectionalFlame(BossModule module) : SkirmishAOE(module, (uint)AID.TridirectionalFlame, new AOEShapeRect(60f, 4f));
sealed class Pyroscatter(BossModule module) : SkirmishAOE(module, (uint)AID.Pyroscatter, new AOEShapeCircle(8f));
sealed class Pyroburst(BossModule module) : SkirmishAOE(module, (uint)AID.Pyroburst, new AOEShapeCircle(10f));
sealed class Firewheel(BossModule module) : SkirmishAOE(module, (uint)AID.Firewheel, new AOEShapeCircle(5f));

sealed class MageCorpsAmbushStates : BozjaSkirmishStates
{
    public MageCorpsAmbushStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<TridirectionalFlame>()
            .ActivateOnEnter<Pyroscatter>()
            .ActivateOnEnter<Pyroburst>()
            .ActivateOnEnter<Firewheel>();
    }
}

public abstract class MageCorpsAmbushSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1600, new(273.6f, 729.9f), [(uint)OID.Boss, (uint)OID.Signifer, (uint)OID.SigniferSecond, (uint)OID.SigniferThird, (uint)OID.Medicus, (uint)OID.MedicusSecond, (uint)OID.Hoplomachus, (uint)OID.HoplomachusSecond, (uint)OID.FireFamiliar, (uint)OID.Sartauvoir])
{
    // A Signifer in Brought to Heal shares 0x2E99.
    public override bool ShouldLoad(WPos playerPos) => PrimaryActor.FateID == 1600 && !PrimaryActor.IsAlly;

    // The last soldiers can die before the three flame lanes resolve. Keep
    // the untargetable caster as a fallback, never as an attack target.
    protected override bool CanAnchor(Actor actor) => base.CanAnchor(actor)
        || actor is { OID: (uint)OID.Sartauvoir, FateID: 1600, InCombat: true, IsAlly: false, IsDeadOrDestroyed: false }
            && WorldState.Client.ActiveFate.ID == 1600;
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u)]
public sealed class MageCorpsAmbush(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.Signifer, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class Signifer(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.SigniferSecond, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class SigniferSecond(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.SigniferThird, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class SigniferThird(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.Medicus, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class Medicus(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.MedicusSecond, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class MedicusSecond(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.Hoplomachus, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class Hoplomachus(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.HoplomachusSecond, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class HoplomachusSecond(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.FireFamiliar, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class FireFamiliar(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1600u,
    PrimaryActorOID = (uint)OID.Sartauvoir, StatesType = typeof(MageCorpsAmbushStates))]
public sealed class Sartauvoir(WorldState ws, Actor primary) : MageCorpsAmbushSkirmish(ws, primary);
