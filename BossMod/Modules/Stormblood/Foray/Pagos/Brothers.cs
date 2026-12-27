namespace BossMod.Stormblood.Foray.Pagos.Brothers;

public enum OID : uint
{
    Eldertaur = 0x23A0, // R2.52
    Mindertaur = 0x23A1 // R3.64
}

public enum AID : uint
{
    BloodBrotherElder = 11601, // interruptible, targets the other brother's position
    TriclipElder = 11603,
    MowElder = 11604,
    FrightfulRoarElder = 11605,
    BloodBrotherMinder = 11607,
    TriclipMinder = 11609,
    MowMinder = 11610,
    FrightfulRoarMinder = 11611
}

sealed class BloodBrotherElder(BossModule module) : Components.CastInterruptHint(module, (uint)AID.BloodBrotherElder, showNameInHint: true);
sealed class BloodBrotherMinder(BossModule module) : Components.CastInterruptHint(module, (uint)AID.BloodBrotherMinder, showNameInHint: true);
sealed class Triclip(BossModule module) : Components.SingleTargetCasts(module, [(uint)AID.TriclipElder, (uint)AID.TriclipMinder]);
sealed class MowElder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MowElder, new AOEShapeCone(12.52f, 60f.Degrees()));
sealed class MowMinder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MowMinder, new AOEShapeCone(13.64f, 60f.Degrees()));
sealed class FrightfulRoarElder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FrightfulRoarElder, 8.52f);
sealed class FrightfulRoarMinder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FrightfulRoarMinder, 9.64f);

sealed class BrothersStates : PagosStates
{
    public BrothersStates(BossModule module) : base(module)
    {
        NMPhase()
            .ActivateOnEnter<BloodBrotherElder>()
            .ActivateOnEnter<BloodBrotherMinder>()
            .ActivateOnEnter<Triclip>()
            .ActivateOnEnter<MowElder>()
            .ActivateOnEnter<MowMinder>()
            .ActivateOnEnter<FrightfulRoarElder>()
            .ActivateOnEnter<FrightfulRoarMinder>();
    }
}

// Both OIDs can be the only actor in range. Let Eldertaur own the shared phase while
// both are fighting, then Mindertaur can pick up any active casts on entry.
[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1358, SortOrder = 11, PrimaryActorOID = (uint)OID.Eldertaur, StatesType = typeof(BrothersStates))]
public sealed class Eldertaur(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Mindertaur);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 581, NameID = 1358, SortOrder = 11, PrimaryActorOID = (uint)OID.Mindertaur, StatesType = typeof(BrothersStates))]
public sealed class Mindertaur(WorldState ws, Actor primary) : PagosNM(ws, primary, (uint)OID.Eldertaur)
{
    private bool ElderActive() => Enemies((uint)OID.Eldertaur).Exists(static a => a.IsTargetable && a.InCombat && !a.IsDeadOrDestroyed && a.HPMP.CurHP > 0);

    protected override bool CheckPull() => base.CheckPull() && !ElderActive();
    public override bool CheckReset() => base.CheckReset() || ElderActive();
}
