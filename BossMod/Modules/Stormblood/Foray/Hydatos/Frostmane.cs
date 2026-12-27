namespace BossMod.Stormblood.Foray.Hydatos.Frostmane;

public enum OID : uint
{
    Boss = 0x2761, // R4.6, grows to R6.6 during Pure Muscle
    NorthernTiger = 0x26B8 // R2.5
}

public enum AID : uint
{
    AutoAttack = 15495, // Boss->player, no cast, single-target
    RipperClaw = 15336, // Boss->self, 3.5s cast, range 10 90-degree cone
    TailSmash = 15337, // Boss->self, 3.5s cast, range 12 90-degree cone
    TailSwing = 15338, // Boss->self, 3.5s cast, range 8+R circle
    HeadDown = 15339, // Boss->location, 3.5s cast, width 9 rect charge
    StoolPelt = 15345, // Boss->location, 3.0s cast, range 4 circle
    BuildUp = 15347, // Boss->self, 4.0s cast, applies Pure Muscle
    Bloodboil = 15340, // Boss->self, no cast, applies Damage Up
    BigRipperClaw = 15341, // Boss->self, 3.5s cast, range 16 cone (90 degrees inferred from Ripper Claw and hits)
    BrutalBeastCharge = 15478, // Boss->location, 3.5s cast, width 14 rect charge
    HeavyTailSwing = 15343, // Boss->self, 3.5s cast, range 12+R circle
    HeavyTailSmash = 15342, // Boss->self, 3.5s cast, range 18 cone (90 degrees inferred from hits)

    AutoAttackTiger = 15221, // NorthernTiger->player, no cast, single-target
    CatchingClaws = 15310, // NorthernTiger->self, 3.0s cast, range 8 90-degree cone
    FrumiousJaws = 15311 // NorthernTiger->player, 4.0s cast, single-target
}

public enum SID : uint
{
    PureMuscle = 1786,
    DamageUp = 61
}

sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(10f, 45f.Degrees()));
sealed class BigRipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BigRipperClaw, new AOEShapeCone(16f, 45f.Degrees()));

// Both tail cones already face backwards in the cast data. Only the normal one has an omen.
sealed class TailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSmash, new AOEShapeCone(12f, 45f.Degrees()));
sealed class HeavyTailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeavyTailSmash, new AOEShapeCone(18f, 45f.Degrees()));

sealed class StoolPelt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.StoolPelt, 4f);

// ChargeAOEs quantizes the origin after measuring the length. Keep the ground target inside both rectangles.
sealed class HeadDown(BossModule module) : Components.ChargeAOEs(module, (uint)AID.HeadDown, 4.5f, extraLengthFront: 0.05f);
sealed class BrutalBeastCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.BrutalBeastCharge, 7f, extraLengthFront: 0.05f);

sealed class BuildUp(BossModule module) : Components.CastHint(module, (uint)AID.BuildUp, "Frostmane's attacks will hit harder and reach farther!")
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Active)
        {
            base.AddGlobalHints(actor, hints);
            return;
        }

        var boss = Module.PrimaryActor;
        var damageUp = boss.FindStatus(SID.DamageUp) != null;
        if (boss.FindStatus(SID.PureMuscle) != null)
        {
            hints.Add(damageUp ? "Frostmane has increased range and damage!" : "Frostmane has increased attack range!");
        }
        else if (damageUp)
        {
            hints.Add("Frostmane deals increased damage!");
        }
    }
}

sealed class TailSwing(BossModule module) : TailSwingBase(module, AID.TailSwing, 8f);
sealed class HeavyTailSwing(BossModule module) : TailSwingBase(module, AID.HeavyTailSwing, 12f);
abstract class TailSwingBase(BossModule module, AID aid, float range) : Components.GenericAOEs(module, (uint)aid)
{
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            // Build Up changes the hitbox after the module has already activated.
            var circle = new AOEShapeCircle(range + caster.HitboxRadius);
            _aoe = [new(circle, spell.LocXZ, default, Module.CastFinishAt(spell), actorID: caster.InstanceID, shapeDistance: circle.Distance(spell.LocXZ, default))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}

sealed class CatchingClaws(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CatchingClaws, new AOEShapeCone(8f, 45f.Degrees()));

sealed class FrumiousJaws(BossModule module) : NearbySingleTargetCast(module, (uint)OID.NorthernTiger, (uint)AID.FrumiousJaws, "Single-target damage (Northern Tiger)");

sealed class FrostmaneStates : StateMachineBuilder
{
    public FrostmaneStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<BigRipperClaw>()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<StoolPelt>()
            .ActivateOnEnter<BuildUp>()
            .ActivateOnEnter<BrutalBeastCharge>()
            .ActivateOnEnter<HeadDown>()
            .ActivateOnEnter<TailSwing>()
            .ActivateOnEnter<HeavyTailSwing>()
            .ActivateOnEnter<HeavyTailSmash>()
            .ActivateOnEnter<CatchingClaws>()
            .ActivateOnEnter<FrumiousJaws>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.EurekaNM, GroupID = 639, NameID = 1416, SortOrder = 6)]
public sealed class Frostmane(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    // Frostmane can be in combat and visible while the player fights other enemies outside the FATE.
    protected override bool CheckPull() => base.CheckPull() && WorldState.Client.ActiveFate.ID == Info?.NameID;
    public override bool CheckReset() => base.CheckReset() || WorldState.Client.ActiveFate.ID != Info?.NameID;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        foreach (var tiger in Enemies((uint)OID.NorthernTiger))
        {
            if (Arena.InBounds(tiger.Position))
            {
                Arena.Actor(tiger);
            }
        }
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.CalculateModuleAIHints(slot, actor, assignment, hints);
        if (hints.FindEnemy(PrimaryActor) is { Priority: >= 0 or AIHints.Enemy.PriorityUndesirable } boss)
        {
            boss.Priority = 1;
        }
    }
}
