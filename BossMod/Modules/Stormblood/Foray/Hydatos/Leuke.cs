namespace BossMod.Stormblood.Foray.Hydatos.Leuke;
public enum OID : uint
{
    Boss = 0x273C // R6.000
}
public enum AID : uint
{
    AutoAttack = 14915, // Boss->player, no cast, single-target
    MainTrap = 14908, // Boss->player, 3.0s cast, single-target
    SweetNectarFront = 14909, // Boss->self, 3.0s cast, range 30+R 120-degree cone
    SweetNectarSide1 = 14910, // Boss->self, 3.0s cast, range 30+R 180-degree cone
    SweetNectarSide2 = 14911, // Boss->self, 3.0s cast, range 30+R 180-degree cone
    MeanThrash = 14944 // Boss->self, 3.0s cast, range 6+R 120-degree cone
}
public enum SID : uint
{
    VulnerabilityUp = 202 // Sweet Nectar
}
sealed class MainTrap(BossModule module) : NearbySingleTargetCast(module, (uint)OID.Boss, (uint)AID.MainTrap, "Single-target damage (Main Trap)");
// The cast rotation already accounts for the rear and side attacks. Leuke can keep facing her target throughout.
sealed class MeanThrash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MeanThrash,
    new AOEShapeCone(6f + module.PrimaryActor.HitboxRadius, 60f.Degrees()));
sealed class SweetNectarFront(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SweetNectarFront,
    new AOEShapeCone(30f + module.PrimaryActor.HitboxRadius, 60f.Degrees()));
sealed class SweetNectarSides(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SweetNectarSide1, (uint)AID.SweetNectarSide2],
    new AOEShapeCone(30f + module.PrimaryActor.HitboxRadius, 90f.Degrees()));
sealed class LeukeStates : StateMachineBuilder
{
    public LeukeStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MeanThrash>()
            .ActivateOnEnter<SweetNectarFront>()
            .ActivateOnEnter<SweetNectarSides>()
            .ActivateOnEnter<MainTrap>();
    }
}
[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1419, SortOrder = 8)]
public sealed class Leuke(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override bool CheckPull() => base.CheckPull() && !PrimaryActor.IsDeadOrDestroyed && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
            boss.Priority = 1;
    }
}
