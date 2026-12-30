namespace BossMod.Shadowbringers.Foray.Skirmish.RedChocoboAlert;

public enum OID : uint
{
    Boss = 0x2F55, // Daguza the Shrewd
    RedComet = 0x2F98, // Red Comet
    Henchman1 = 0x2F95, // Daguza's henchman
    Henchman2 = 0x2F96, // Daguza's henchman
    RedChocobo = 0x2F97 // red chocobo
}

public enum AID : uint
{
    ChocoKick = 21404, // RedChocobo->player, no cast, single-target
    Heave = 21477, // DaguzaTheShrewd->player, no cast, single-target

    ChocoMeteor = 21390, // Red Comet->location, 13s cast after the skirmish, 60y falloff
    ChocoComet = 21389, // RedChocobo->location, 3.0s cast, range 5 circle
    Lunge = 21478, // Boss->self, 3.0s cast, range 4 width 3 rect
    Iai = 21288 // Henchman2->self, 3.0s cast, range 6 120-degree cone
}

sealed class ChocoComet(BossModule module) : SkirmishAOE(module, (uint)AID.ChocoComet, new AOEShapeCircle(5f));
sealed class Lunge(BossModule module) : SkirmishAOE(module, (uint)AID.Lunge, new AOEShapeRect(4f, 1.5f));
sealed class Iai(BossModule module) : SkirmishAOE(module, (uint)AID.Iai, new AOEShapeCone(6f, 60f.Degrees()));

sealed class RedChocoboAlertStates : BozjaSkirmishStates
{
    public RedChocoboAlertStates(BossModule module) : base(module)
    {
        SkirmishPhase()
            .ActivateOnEnter<ChocoComet>()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<Iai>();
    }
}

public abstract class RedChocoboAlertSkirmish(WorldState ws, Actor primary)
    : BozjaSkirmish(ws, primary, 735, 1608, new(399.4f, 274.4f), [(uint)OID.Boss, (uint)OID.RedChocobo, (uint)OID.Henchman1, (uint)OID.Henchman2], (uint)OID.Boss)
{
    private bool Meteor => Enemies((uint)OID.RedComet).Exists(RedComet.Casting);

    protected override bool CheckPull() => !Meteor && base.CheckPull();
    public override bool CheckReset() => Meteor || base.CheckReset();
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u)]
public sealed class RedChocoboAlert(WorldState ws, Actor primary) : RedChocoboAlertSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u,
    PrimaryActorOID = (uint)OID.RedChocobo, StatesType = typeof(RedChocoboAlertStates))]
public sealed class RedChocobo(WorldState ws, Actor primary) : RedChocoboAlertSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u,
    PrimaryActorOID = (uint)OID.Henchman1, StatesType = typeof(RedChocoboAlertStates))]
public sealed class Henchman1(WorldState ws, Actor primary) : RedChocoboAlertSkirmish(ws, primary);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u,
    PrimaryActorOID = (uint)OID.Henchman2, StatesType = typeof(RedChocoboAlertStates))]
public sealed class Henchman2(WorldState ws, Actor primary) : RedChocoboAlertSkirmish(ws, primary);

// The untargetable bird starts this cast about 8s after the FATE disappears.
// The damage still reaches beyond the old 50y boundary. Allow a full escape.
sealed class ChocoMeteor(BossModule module) : SkirmishAOE(module, (uint)AID.ChocoMeteor, new AOEShapeCircle(60f))
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var meteor in Casters)
            hints.AddPredictedDamage(Raid.WithSlot().MaskInRadius(meteor.Origin, 60f), meteor.Activation);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Casters.Count != 0)
            hints.Add("Move as far from Choco Meteor as possible!");
    }
}

sealed class RedCometStates : StateMachineBuilder
{
    public RedCometStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .WithSouthernPatrols()
            .ActivateOnEnter<ChocoMeteor>()
            .ActivateOnEnter<ChocoComet>()
            .ActivateOnEnter<Lunge>()
            .ActivateOnEnter<Iai>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Local replay evidence", GroupType = BossModuleInfo.GroupType.ForayFATE, GroupID = 735u, NameID = 1608u,
    PrimaryActorOID = (uint)OID.RedComet)]
public sealed class RedComet(WorldState ws, Actor primary)
    : BossModule(ws, primary, new(399.4f, 274.4f), new ArenaBoundsCircle(66f, AllowObstacleMap: true, AllowDrawing3DArenaBounds: false))
{
    internal static bool Casting(Actor actor) => actor is { FateID: 1608, IsAlly: false, IsDeadOrDestroyed: false,
        CastInfo: { Action.ID: (uint)AID.ChocoMeteor, EventHappened: false } };

    protected override bool CheckPull() => WorldState.CurrentCFCID == 735 && WorldState.Client.ActiveFate.ID is 0 or 1608
        && Casting(PrimaryActor) && Raid.Player()?.Position.InCircle(Center, 66f) == true;
    public override bool CheckReset() => !CheckPull();
}
